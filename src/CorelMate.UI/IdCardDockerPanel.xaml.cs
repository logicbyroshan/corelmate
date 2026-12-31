using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CorelMate.Core;

namespace CorelMate.UI;

internal sealed class IdCardMappingRowViewModel
{
    public IdCardFieldPlanItem Item { get; set; } = null!;
    public string Title => Item.DisplayTitle;
    public string RoleBadge => Item.RoleBadge;
    public string SubLine => Item.Role == IdCardItemRole.DynamicValue && !string.IsNullOrWhiteSpace(Item.Alignment)
        ? $"{Item.MetaLine} • {Item.Alignment} • {Item.PreviewLine}"
        : $"{Item.MetaLine} • {Item.PreviewLine}";
    public Brush BadgeBrush { get; set; } = Brushes.Gray;
}

public partial class IdCardDockerPanel : UserControl
{
    private enum IdCardDockTab
    {
        Template,
        Split,
        Merge
    }

    private IdCardDocumentSnapshot? _currentSnapshot;
    private CardSheetSnapshot? _currentSheetSnapshot;
    private string _activePageContextKey = string.Empty;
    private readonly Dictionary<string, IdCardFieldPlanItem> _manualAddedOrUpdated =
        new(StringComparer.Ordinal);
    private bool _isSendingApi;
    private bool _userPinnedTab;
    private bool _suppressSelectionSelect;
    private string _lastMergedCdrPath = string.Empty;
    private IdCardDockTab _activeTab = IdCardDockTab.Template;

    public string Title => "Template";
    public string Caption => "Template";

    public IdCardDockerPanel()
    {
        InitializeComponent();
        PlaceholderTagComboBox.ItemsSource = IdCardTemplateAnalyzer.StandardTagOptions;
        InsertFieldComboBox.ItemsSource = IdCardTemplateAnalyzer.StandardTagOptions
            .Where(t => !string.Equals(t, "@Photo", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        InsertFieldComboBox.Text = "@Name";
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        MergeOutputFolderTextBox.Text = OutputFolderTextBox.Text;
        LoadSystemOneConfigSetting();
        Loaded += async (_, _) =>
        {
            RefreshDocumentState(preserveCustomFolder: false, forceResetOverrides: false);
            var ensured = await CorelMeetClient.EnsureRunningAsync();
            if (ensured.Ok) RefreshCorelMeetBadge();
        };
    }

    private void RefreshDocumentState(bool preserveCustomFolder, bool forceResetOverrides)
    {
        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard();
        var newContextKey = snapshot.HasActiveDocument
            ? $"{snapshot.DocumentName}|{snapshot.ActivePageIndex}|{snapshot.PageWidthMm:0.##}x{snapshot.PageHeightMm:0.##}"
            : string.Empty;

        // Always work cleanly on latest page/doc: clear any stale overrides when document or page changed or forced
        var contextChanged = !string.Equals(_activePageContextKey, newContextKey, StringComparison.Ordinal);
        if (forceResetOverrides || contextChanged)
        {
            _manualAddedOrUpdated.Clear();
            _activePageContextKey = newContextKey;
            if (contextChanged) _userPinnedTab = false;
        }

        _currentSnapshot = snapshot;
        DocSummaryText.Text = snapshot.StatusMessage;
        DocSummaryText.ToolTip = snapshot.StatusMessage;

        if (snapshot.HasActiveDocument)
        {
            ApplyManualEditsToPlan(snapshot.Plan);

            if (!preserveCustomFolder || string.IsNullOrWhiteSpace(OutputFolderTextBox.Text))
            {
                OutputFolderTextBox.Text = snapshot.DefaultOutputDir;
                if (string.IsNullOrWhiteSpace(MergeOutputFolderTextBox.Text) || !preserveCustomFolder)
                {
                    MergeOutputFolderTextBox.Text = snapshot.DefaultOutputDir;
                }
            }

            UpdateDetectionSummary(snapshot.Plan);
            BindMappingRows();
            UpdateActionButtonsState();
            UpdateMergeTemplateSummary(snapshot.Plan);

            var dynCount = snapshot.Plan.DynamicFields.Count;
            SetStatus(
                snapshot.Plan.IsIdCardDetected ? "success" : "warning",
                snapshot.Plan.IsIdCardDetected
                    ? $"Page #{snapshot.Plan.PageIndex}: {dynCount} dynamic field(s)" +
                      (snapshot.Plan.PhotoSlot.Found ? " + Photo ready to export." : " ready to export.")
                    : $"Page #{snapshot.Plan.PageIndex} ({snapshot.Plan.DetectionConfidence}%): add/insert @Tag fields or click Export Template.");
        }
        else
        {
            DetectionBannerText.Text = "No active CorelDRAW document";
            DetectionBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            PhotoSummaryText.Text = "Photo Slot: —";
            FieldsHeaderText.Text = "Fields (0)";
            FieldsListBox.ItemsSource = null;
            UpdateActionButtonsState();
            ClearSelectionEditor();
            UpdateMergeTemplateSummary(null);
            SetStatus("warning", snapshot.StatusMessage);
        }

        RefreshCardSheetState(autoSwitchIfMultiCard: !_userPinnedTab);
        RefreshCorelMeetBadge();
    }

    private void UpdateActionButtonsState()
    {
        var hasDoc = _currentSnapshot?.HasActiveDocument == true;
        var canAct = hasDoc && !_isSendingApi;
        ExportButton.IsEnabled = canAct;
        AiDecideButton.IsEnabled = canAct;
        InsertTagButton.IsEnabled = canAct;
        InsertPhotoBoxButton.IsEnabled = canAct;
        AddSelectedButton.IsEnabled = canAct;
        DetectCardsButton.IsEnabled = canAct;
        SplitUndoButton.IsEnabled = canAct;
        RunPrintMergeButton.IsEnabled = canAct;
        CorelMeetConnectButton.IsEnabled = !_isSendingApi;
        var splittable = _currentSheetSnapshot?.Plan.SplitCandidateCards ?? 0;
        SplitToPagesButton.IsEnabled = canAct && splittable > 0;
    }

    private void ApplyManualEditsToPlan(IdCardTemplatePlan plan)
    {
        if (_manualAddedOrUpdated.Count == 0) return;

        var prefix = $"{plan.PageIndex}:";
        var changed = false;
        foreach (var kv in _manualAddedOrUpdated)
        {
            if (!kv.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var ov = kv.Value;

            var existing = plan.AllItems.FirstOrDefault(i =>
                i.ShapeStaticId == ov.ShapeStaticId &&
                i.InlineLineStart == ov.InlineLineStart);

            if (existing != null)
            {
                existing.Role = ov.Role;
                existing.Key = ov.Key;
                existing.Placeholder = ov.Placeholder;
                existing.Label = ov.Label;
                existing.ValueType = ov.ValueType;
                existing.PairingMode = ov.PairingMode;
                if (!string.IsNullOrWhiteSpace(ov.Alignment))
                {
                    existing.Alignment = ov.Alignment;
                }
                changed = true;
            }
            else
            {
                plan.AllItems.Add(CloneItem(ov));
                changed = true;
            }
        }

        if (changed)
        {
            IdCardTemplateAnalyzer.RebalanceAfterOverrides(plan);
        }
    }

    private void UpdateDetectionSummary(IdCardTemplatePlan plan)
    {
        if (plan.IsIdCardDetected)
        {
            DetectionBannerText.Text = $"✓ ID Card Page #{plan.PageIndex} ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.Orientation})";
            DetectionBannerText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");
        }
        else
        {
            DetectionBannerText.Text = $"Card Page #{plan.PageIndex} ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.DetectionConfidence}%)";
            DetectionBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
        }

        var fontsPreview = plan.FontsUsed.Count > 0
            ? $"Fonts: {plan.FontsUsed.Count} ({string.Join(", ", plan.FontsUsed.Take(2))}{(plan.FontsUsed.Count > 2 ? ", …" : string.Empty)})"
            : "Fonts: 0";
        var photoInfo = plan.PhotoSlot.Found
            ? $"Photo: {plan.PhotoSlot.ShapeType} ({plan.PhotoSlot.WidthMm:0.#}×{plan.PhotoSlot.HeightMm:0.#}mm)"
            : "Photo: None";
        PhotoSummaryText.Text = $"{photoInfo} • {fontsPreview}";
    }

    private void BindMappingRows()
    {
        if (_currentSnapshot == null)
        {
            FieldsListBox.ItemsSource = null;
            return;
        }

        var showStatic = ShowStaticCheckBox.IsChecked == true;
        var accentBrush = (Brush)FindResource("CorelDockerAccentBg");
        var successBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var mutedBrush = (Brush)FindResource("CorelDockerTextMuted");

        var itemsToShow = showStatic
            ? _currentSnapshot.Plan.AllItems
            : _currentSnapshot.Plan.AllItems.Where(i => i.Role != IdCardItemRole.StaticKept).ToList();

        var rows = new List<IdCardMappingRowViewModel>(itemsToShow.Count);
        foreach (var item in itemsToShow)
        {
            rows.Add(new IdCardMappingRowViewModel
            {
                Item = item,
                BadgeBrush = item.Role switch
                {
                    IdCardItemRole.DynamicValue => accentBrush,
                    IdCardItemRole.PhotoFrame => successBrush,
                    _ => mutedBrush
                }
            });
        }

        FieldsListBox.ItemsSource = rows;
        FieldsHeaderText.Text = $"Fields ({_currentSnapshot.Plan.DynamicFields.Count} dyn, {_currentSnapshot.Plan.StaticElements.Count} stat)";
        ClearSelectionEditor();
    }

    private void ClearSelectionEditor()
    {
        ItemRoleComboBox.SelectedIndex = -1;
        ItemRoleComboBox.IsEnabled = false;
        PlaceholderTagComboBox.SelectedIndex = -1;
        PlaceholderTagComboBox.Text = string.Empty;
        PlaceholderTagComboBox.IsEnabled = false;
        ItemAlignComboBox.SelectedIndex = -1;
        ItemAlignComboBox.IsEnabled = false;
        UpdateMappingButton.IsEnabled = false;
    }

    private void SetStatus(string level, string text, string? tooltip = null)
    {
        StatusLineText.Text = text;
        StatusLineText.ToolTip = tooltip ?? text;

        StatusLineText.Foreground = level switch
        {
            "error" => (Brush)FindResource("CorelDockerErrorFg"),
            "warning" => (Brush)FindResource("CorelDockerWarningFg"),
            "success" => (Brush)FindResource("CorelDockerSuccessFg"),
            _ => (Brush)FindResource("CorelDockerTextSecondary")
        };
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
        => RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: true);

    private void ShowStaticCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded && _currentSnapshot != null)
        {
            BindMappingRows();
        }
    }

    private void ExportOptionsCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        var pdfOn = ExportPdfCheckBox.IsChecked == true;
        StripDynamicPdfCheckBox.IsEnabled = pdfOn;
        PutTagsPdfCheckBox.IsEnabled = pdfOn;
    }

    private void AddSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a CorelDRAW page first.");
            return;
        }

        var selectedItems = CorelDrawDockerBridge.ReadSelectedShapesForIdCard(out var msg);
        if (selectedItems.Count == 0)
        {
            SetStatus("warning", msg);
            return;
        }

        var addedCount = 0;
        var updatedCount = 0;
        foreach (var sel in selectedItems)
        {
            var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{sel.ShapeStaticId}:0";
            var existing = _currentSnapshot.Plan.AllItems.FirstOrDefault(i => i.ShapeStaticId == sel.ShapeStaticId && !i.IsInlineKeyValuePart);

            if (existing != null)
            {
                if (existing.Role == IdCardItemRole.StaticKept && sel.Role != IdCardItemRole.StaticKept)
                {
                    existing.Role = sel.Role;
                    if (string.IsNullOrWhiteSpace(existing.Placeholder) ||
                        string.Equals(existing.Placeholder, "@Field", StringComparison.OrdinalIgnoreCase))
                    {
                        existing.Placeholder = sel.Placeholder;
                        existing.Key = sel.Key;
                        EnsureUniqueManualKey(_currentSnapshot.Plan, existing);
                    }
                    updatedCount++;
                }
                _manualAddedOrUpdated[overrideKey] = CloneItem(existing);
            }
            else
            {
                EnsureUniqueManualKey(_currentSnapshot.Plan, sel);
                _currentSnapshot.Plan.AllItems.Add(sel);
                _manualAddedOrUpdated[overrideKey] = CloneItem(sel);
                addedCount++;
            }
        }

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();

        var focusId = selectedItems[0].ShapeStaticId;
        if (FieldsListBox.ItemsSource is List<IdCardMappingRowViewModel> rows)
        {
            var matchRow = rows.FirstOrDefault(r => r.Item.ShapeStaticId == focusId);
            if (matchRow != null)
            {
                FieldsListBox.SelectedItem = matchRow;
                PlaceholderTagComboBox.Focus();
                if (PlaceholderTagComboBox.Template?.FindName("PART_EditableTextBox", PlaceholderTagComboBox) is TextBox editableTb)
                {
                    editableTb.SelectAll();
                }
            }
        }

        SetStatus("success", $"Added {addedCount}, promoted {updatedCount} selected shape(s). Confirm Tag and click Update if needed.");
    }

    private void InsertTagButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a CorelDRAW page first.");
            return;
        }

        var raw = (InsertFieldComboBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(raw)) raw = "@Name";

        if (!CorelDrawDockerBridge.InsertFieldOnActivePage(
                raw,
                isPhotoBox: false,
                _currentSnapshot.Plan,
                out var createdItem,
                out var insertMsg) ||
            createdItem == null)
        {
            SetStatus("error", insertMsg);
            return;
        }

        RegisterInsertedItem(createdItem, insertMsg);
    }

    private void InsertPhotoBoxButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a CorelDRAW page first.");
            return;
        }

        if (!CorelDrawDockerBridge.InsertFieldOnActivePage(
                "@Photo",
                isPhotoBox: true,
                _currentSnapshot.Plan,
                out var createdItem,
                out var insertMsg) ||
            createdItem == null)
        {
            SetStatus("error", insertMsg);
            return;
        }

        RegisterInsertedItem(createdItem, insertMsg);
    }

    private void RegisterInsertedItem(IdCardFieldPlanItem createdItem, string statusMsg)
    {
        if (_currentSnapshot == null) return;

        EnsureUniqueManualKey(_currentSnapshot.Plan, createdItem);
        var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{createdItem.ShapeStaticId}:{createdItem.InlineLineStart}";
        _currentSnapshot.Plan.AllItems.Add(createdItem);
        _manualAddedOrUpdated[overrideKey] = CloneItem(createdItem);

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();

        if (FieldsListBox.ItemsSource is List<IdCardMappingRowViewModel> rows)
        {
            var match = rows.FirstOrDefault(r => r.Item.ShapeStaticId == createdItem.ShapeStaticId);
            if (match != null) FieldsListBox.SelectedItem = match;
        }

        SetStatus("success", statusMsg);
    }

    private void InsertFieldComboBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter && InsertTagButton.IsEnabled)
        {
            InsertTagButton_Click(sender, e);
            e.Handled = true;
        }
    }

    private void FieldsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FieldsListBox.SelectedItem is IdCardMappingRowViewModel vm)
        {
            var item = vm.Item;
            ItemRoleComboBox.IsEnabled = !item.IsInlineKeyValuePart;
            for (var i = 0; i < ItemRoleComboBox.Items.Count; i++)
            {
                if (ItemRoleComboBox.Items[i] is ComboBoxItem cbi &&
                    string.Equals(cbi.Tag?.ToString(), item.Role.ToString(), StringComparison.Ordinal))
                {
                    ItemRoleComboBox.SelectedIndex = i;
                    break;
                }
            }

            PlaceholderTagComboBox.Text = string.IsNullOrWhiteSpace(item.Placeholder)
                ? IdCardTemplateAnalyzer.NormalizePlaceholderFromLabel(item.OriginalText, out _, out _)
                : item.Placeholder;
            PlaceholderTagComboBox.IsEnabled = true;

            var curAlign = string.IsNullOrWhiteSpace(item.Alignment) ? "left" : item.Alignment.Trim().ToLowerInvariant();
            ItemAlignComboBox.IsEnabled = item.Role != IdCardItemRole.PhotoFrame;
            ItemAlignComboBox.SelectedIndex = 0;
            for (var i = 0; i < ItemAlignComboBox.Items.Count; i++)
            {
                if (ItemAlignComboBox.Items[i] is ComboBoxItem cbi &&
                    string.Equals(cbi.Tag?.ToString(), curAlign, StringComparison.OrdinalIgnoreCase))
                {
                    ItemAlignComboBox.SelectedIndex = i;
                    break;
                }
            }

            UpdateMappingButton.IsEnabled = true;

            CorelDrawDockerBridge.SelectShapeOnActivePage(item.ShapeStaticId);
        }
        else
        {
            ClearSelectionEditor();
        }
    }

    private void UpdateMappingButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || FieldsListBox.SelectedItem is not IdCardMappingRowViewModel vm) return;

        var item = vm.Item;
        if (ItemRoleComboBox.SelectedItem is ComboBoxItem cbi &&
            Enum.TryParse<IdCardItemRole>(cbi.Tag?.ToString(), out var chosenRole))
        {
            item.Role = chosenRole;
        }

        if (ItemAlignComboBox.SelectedItem is ComboBoxItem alignItem &&
            !string.IsNullOrWhiteSpace(alignItem.Tag?.ToString()))
        {
            item.Alignment = alignItem.Tag!.ToString()!;
            if (!item.IsInlineKeyValuePart && item.Role == IdCardItemRole.DynamicValue)
            {
                CorelDrawDockerBridge.UpdateShapeAlignment(_currentSnapshot.Plan.PageIndex, item.ShapeStaticId, item.Alignment);
            }
        }

        var rawTag = (PlaceholderTagComboBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(rawTag))
        {
            var normalizedTag = IdCardTemplateAnalyzer.FormatTagToken(rawTag);
            item.Placeholder = normalizedTag;
            var stripped = normalizedTag.TrimStart('@');
            item.Key = Regex.Replace(stripped, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(item.Label)) item.Label = stripped;
            PlaceholderTagComboBox.Text = normalizedTag;
        }

        var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}";
        _manualAddedOrUpdated[overrideKey] = CloneItem(item);

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();
        UpdateMergeTemplateSummary(_currentSnapshot.Plan);
        SetStatus("success", $"Updated '{item.Placeholder}' ({item.RoleBadge}, {item.Alignment}).");
    }

    private void PlaceholderTagComboBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter && UpdateMappingButton.IsEnabled)
        {
            UpdateMappingButton_Click(sender, e);
            e.Handled = true;
        }
    }

    private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select ID Card template export folder",
            ShowNewFolderButton = true
        };

        var current = (OutputFolderTextBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
        {
            dialog.SelectedPath = current;
        }

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
            !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            OutputFolderTextBox.Text = dialog.SelectedPath;
        }
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open an ID Card document on the active page first.");
            return;
        }

        var exportPdf = ExportPdfCheckBox.IsChecked == true;
        var exportJson = ExportJsonCheckBox.IsChecked == true;
        if (!exportPdf && !exportJson)
        {
            SetStatus("warning", "Select at least one output checkbox (PDF or JSON).");
            return;
        }

        var stripInPdf = StripDynamicPdfCheckBox.IsChecked == true;
        var useMappingTags = PutTagsPdfCheckBox.IsChecked == true;

        if (ConfirmBeforeExportCheckBox.IsChecked == true)
        {
            var confirmDialog = new IdCardConfirmWindow(
                _currentSnapshot.Plan,
                exportPdf,
                exportJson,
                useMappingTags);

            var owner = Window.GetWindow(this);
            if (owner != null) confirmDialog.Owner = owner;
            else confirmDialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            if (confirmDialog.ShowDialog() != true)
            {
                SetStatus("normal", "Template export cancelled.");
                return;
            }
        }

        var result = CorelDrawDockerBridge.GenerateIdCardTemplate(
            _currentSnapshot,
            OutputFolderTextBox.Text ?? string.Empty,
            exportPdf,
            exportJson,
            stripInPdf,
            useMappingTags);

        if (result.Success)
        {
            var detail = $"PDF: {result.PdfPath}\nJSON: {result.JsonPath}";
            SetStatus("success", result.Message, detail);
            return;
        }

        SetStatus("error", result.Message);
    }

    private async void AiDecideButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isSendingApi) return;

        RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a CorelDRAW page first before running AI Decide.");
            return;
        }

        var cfg = ReadCurrentSystemOneConfig();
        SaveSystemOneConfigSetting(cfg);

        _isSendingApi = true;
        UpdateActionButtonsState();
        SetStatus("normal", $"Asking {cfg.ModelName} (/v1/systemone)...");

        try
        {
            var aiResult = await SystemOneHttpClient.DecideAndApplyAsync(
                cfg,
                _currentSnapshot.AnalysisInput,
                _currentSnapshot.Plan,
                CancellationToken.None);

            if (aiResult.Success)
            {
                foreach (var item in _currentSnapshot.Plan.AllItems)
                {
                    var key = $"{_currentSnapshot.Plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}";
                    _manualAddedOrUpdated[key] = CloneItem(item);
                }

                UpdateDetectionSummary(_currentSnapshot.Plan);
                BindMappingRows();
                SetStatus("success", aiResult.Message);
            }
            else
            {
                SetStatus("warning", aiResult.Message);
            }
        }
        catch (Exception ex)
        {
            SetStatus("error", $"AI Decide failed: {ex.Message}");
        }
        finally
        {
            _isSendingApi = false;
            UpdateActionButtonsState();
        }
    }

    private static void EnsureUniqueManualKey(IdCardTemplatePlan plan, IdCardFieldPlanItem item)
    {
        if (item.Role != IdCardItemRole.DynamicValue) return;
        var usedKeys = new HashSet<string>(plan.DynamicFields.Select(f => f.Key), StringComparer.OrdinalIgnoreCase);
        if (!usedKeys.Contains(item.Key)) return;

        var n = 2;
        var baseKey = item.Key;
        var baseTag = IdCardTemplateAnalyzer.FormatTagToken(item.Placeholder).TrimStart('@');
        while (usedKeys.Contains($"{baseKey}_{n}")) n++;
        item.Key = $"{baseKey}_{n}";
        item.Placeholder = $"@{baseTag}{n}";
    }

    private static IdCardFieldPlanItem CloneItem(IdCardFieldPlanItem src) => new()
    {
        Id = src.Id,
        PageIndex = src.PageIndex,
        ShapeStaticId = src.ShapeStaticId,
        ShapeName = src.ShapeName,
        Role = src.Role,
        Key = src.Key,
        Placeholder = src.Placeholder,
        Label = src.Label,
        ValueType = src.ValueType,
        PairingMode = src.PairingMode,
        OriginalText = src.OriginalText,
        SampleValue = src.SampleValue,
        MultiLine = src.MultiLine,
        IsInlineKeyValuePart = src.IsInlineKeyValuePart,
        InlineLineStart = src.InlineLineStart,
        InlineLineCount = src.InlineLineCount,
        XMm = src.XMm,
        YMm = src.YMm,
        WidthMm = src.WidthMm,
        HeightMm = src.HeightMm,
        Alignment = src.Alignment,
        Font = src.Font,
        SizePt = src.SizePt,
        Bold = src.Bold,
        Italic = src.Italic,
        ColorHex = src.ColorHex
    };

    private void SystemOneConfigChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        SaveSystemOneConfigSetting(ReadCurrentSystemOneConfig());
    }

    private SystemOneConfig ReadCurrentSystemOneConfig() => new()
    {
        EndpointUrl = string.IsNullOrWhiteSpace(SystemOneEndpointTextBox.Text)
            ? SystemOneConfig.DefaultEndpointUrl
            : SystemOneEndpointTextBox.Text.Trim(),
        ModelName = string.IsNullOrWhiteSpace(SystemOneModelComboBox.Text)
            ? SystemOneConfig.DefaultModel
            : SystemOneModelComboBox.Text.Trim(),
        ApiKey = (SystemOneApiKeyBox.Password ?? string.Empty).Trim()
    };

    private void LoadSystemOneConfigSetting()
    {
        SystemOneEndpointTextBox.Text = SystemOneConfig.DefaultEndpointUrl;
        SystemOneModelComboBox.Text = SystemOneConfig.DefaultModel;

        var map = ApiSecretStore.LoadConfigMap(GetSystemOneSettingPath(), "systemone", out var key, out var migrated);
        if (map.TryGetValue("url", out var url) && !string.IsNullOrWhiteSpace(url))
        {
            SystemOneEndpointTextBox.Text = url;
        }
        if (map.TryGetValue("model", out var model) && !string.IsNullOrWhiteSpace(model))
        {
            SystemOneModelComboBox.Text = model;
        }
        if (!string.IsNullOrEmpty(key))
        {
            SystemOneApiKeyBox.Password = key;
        }
        if (migrated)
        {
            SaveSystemOneConfigSetting(ReadCurrentSystemOneConfig());
        }
    }

    private static void SaveSystemOneConfigSetting(SystemOneConfig cfg)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["url"] = cfg.EndpointUrl,
            ["model"] = cfg.ModelName
        };
        ApiSecretStore.SaveConfigMap(GetSystemOneSettingPath(), "systemone", values, cfg.ApiKey);
    }

    private static string GetSystemOneSettingPath()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorelMate", "systemone_config.txt");

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var dir = (OutputFolderTextBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(dir)) return;

        try
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SetStatus("error", $"Cannot open folder: {ex.Message}");
        }
    }

    private void TabButton_Click(object sender, RoutedEventArgs e)
    {
        _userPinnedTab = true;
        var nextTab = ReferenceEquals(sender, SplitTabButton)
            ? IdCardDockTab.Split
            : ReferenceEquals(sender, MergeTabButton)
                ? IdCardDockTab.Merge
                : IdCardDockTab.Template;
        ApplyActiveTabVisual(nextTab);
        if (nextTab == IdCardDockTab.Split && _currentSheetSnapshot == null)
        {
            RefreshCardSheetState(autoSwitchIfMultiCard: false);
        }
        else if (nextTab == IdCardDockTab.Merge)
        {
            RefreshCorelMeetBadge();
            UpdateMergeTemplateSummary(_currentSnapshot?.Plan);
        }
    }

    private void ApplyActiveTabVisual(IdCardDockTab tab)
    {
        _activeTab = tab;
        TemplateTabPanel.Visibility = tab == IdCardDockTab.Template ? Visibility.Visible : Visibility.Collapsed;
        SplitTabPanel.Visibility = tab == IdCardDockTab.Split ? Visibility.Visible : Visibility.Collapsed;
        MergeTabPanel.Visibility = tab == IdCardDockTab.Merge ? Visibility.Visible : Visibility.Collapsed;

        var activeStyle = (Style)FindResource("DockerTabActiveStyle");
        var inactiveStyle = (Style)FindResource("DockerTabInactiveStyle");
        TemplateTabButton.Style = tab == IdCardDockTab.Template ? activeStyle : inactiveStyle;
        SplitTabButton.Style = tab == IdCardDockTab.Split ? activeStyle : inactiveStyle;
        MergeTabButton.Style = tab == IdCardDockTab.Merge ? activeStyle : inactiveStyle;
    }

    private void RefreshCorelMeetBadge()
    {
        if (!IsLoaded) return;
        if (CorelMeetClient.TryGetRunningUrl(out _, out var pid))
        {
            CorelMeetStatusBannerText.Text = $"CorelMeet: Connected (PID {pid})";
            CorelMeetStatusBannerText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");
            CorelMeetConnectButton.Content = "Active";
        }
        else if (!string.IsNullOrWhiteSpace(CorelMeetClient.FindExecutablePath()))
        {
            CorelMeetStatusBannerText.Text = "CorelMeet: Ready (background)";
            CorelMeetStatusBannerText.Foreground = (Brush)FindResource("CorelDockerTextPrimary");
            CorelMeetConnectButton.Content = "Start";
        }
        else
        {
            CorelMeetStatusBannerText.Text = "CorelMeet: corelmeet.exe missing";
            CorelMeetStatusBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            CorelMeetConnectButton.Content = "Check";
        }
    }

    private void UpdateMergeTemplateSummary(IdCardTemplatePlan? plan)
    {
        if (!IsLoaded) return;
        if (plan == null)
        {
            MergeTemplateSummaryText.Text = "Template: No open document";
            return;
        }
        var photoNote = plan.PhotoSlot.Found ? " + Photo" : string.Empty;
        MergeTemplateSummaryText.Text = $"Template: {plan.DynamicFields.Count} field(s){photoNote}";
    }

    private async void CorelMeetConnectButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isSendingApi) return;
        _isSendingApi = true;
        UpdateActionButtonsState();
        SetMergeStatus("normal", "Connecting to CorelMeet background service...");
        try
        {
            var res = await CorelMeetClient.EnsureRunningAsync();
            RefreshCorelMeetBadge();
            SetMergeStatus(res.Ok ? "success" : "error", res.Message);
        }
        finally
        {
            _isSendingApi = false;
            UpdateActionButtonsState();
        }
    }

    private async void BrowseMergeDataButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.OpenFileDialog
        {
            Title = "Select CSV or Excel Data File",
            Filter = "Data files (*.csv;*.xlsx)|*.csv;*.xlsx|CSV files (*.csv)|*.csv|Excel files (*.xlsx)|*.xlsx|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK ||
            string.IsNullOrWhiteSpace(dialog.FileName))
        {
            return;
        }

        MergeDataPathTextBox.Text = dialog.FileName;
        if (string.IsNullOrWhiteSpace(MergePhotosDirTextBox.Text))
        {
            MergePhotosDirTextBox.Text = Path.GetDirectoryName(dialog.FileName) ?? string.Empty;
        }

        MergeDataSummaryText.Text = "Inspecting data...";
        MergeDataSummaryText.Foreground = (Brush)FindResource("CorelDockerTextSecondary");
        try
        {
            var inspect = await CorelMeetClient.InspectDataAsync(dialog.FileName);
            RefreshCorelMeetBadge();
            if (inspect.Ok)
            {
                MergeDataSummaryText.Text = $"{inspect.RowCount} record(s) • {string.Join(", ", inspect.Headers)}";
                MergeDataSummaryText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");
                SetMergeStatus("success", $"Loaded {inspect.RowCount} record(s) in CorelMeet.");
            }
            else
            {
                MergeDataSummaryText.Text = string.IsNullOrWhiteSpace(inspect.Error) ? "Failed to inspect file." : inspect.Error;
                MergeDataSummaryText.Foreground = (Brush)FindResource("CorelDockerErrorFg");
            }
        }
        catch (Exception ex)
        {
            MergeDataSummaryText.Text = ex.Message;
            MergeDataSummaryText.Foreground = (Brush)FindResource("CorelDockerErrorFg");
        }
    }

    private void BrowseMergePhotosButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select folder containing ID Card photos",
            ShowNewFolderButton = false
        };
        var current = (MergePhotosDirTextBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
        {
            dialog.SelectedPath = current;
        }
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
            !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            MergePhotosDirTextBox.Text = dialog.SelectedPath;
        }
    }

    private void BrowseMergeOutputButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select merged CDR output folder",
            ShowNewFolderButton = true
        };
        var current = (MergeOutputFolderTextBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
        {
            dialog.SelectedPath = current;
        }
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
            !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            MergeOutputFolderTextBox.Text = dialog.SelectedPath;
        }
    }

    private async void RunPrintMergeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isSendingApi) return;

        RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetMergeStatus("warning", "Open a template page in CorelDRAW first.");
            return;
        }

        var dataPath = (MergeDataPathTextBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(dataPath) || !File.Exists(dataPath))
        {
            SetMergeStatus("warning", "Select a valid CSV or XLSX data file first.");
            return;
        }

        var outDir = (MergeOutputFolderTextBox.Text ?? string.Empty).Trim();
        var photosDir = (MergePhotosDirTextBox.Text ?? string.Empty).Trim();
        var scale = MergePhotoScaleComboBox.SelectedItem is ComboBoxItem sbi && sbi.Tag != null
            ? sbi.Tag.ToString()!
            : "fill";
        var targetVersion = CorelDrawDockerBridge.DetectHostCdrMajorVersion();
        if (MergeCdrVersionComboBox.SelectedItem is ComboBoxItem vbi &&
            int.TryParse(vbi.Tag?.ToString(), out var chosenVer) &&
            chosenVer >= 19)
        {
            targetVersion = chosenVer;
        }

        _isSendingApi = true;
        UpdateActionButtonsState();
        string backgroundCdrPath = string.Empty;

        try
        {
            SetMergeStatus("normal", "Preparing template & clean background...");
            if (!CorelDrawDockerBridge.PrepareTemplateForCorelMeet(
                    _currentSnapshot,
                    outDir,
                    out var templateJsonPath,
                    out backgroundCdrPath,
                    out var outputCdrPath,
                    out var pageIndex,
                    out var prepErr))
            {
                SetMergeStatus("error", prepErr);
                return;
            }

            SetMergeStatus("normal", "Running Print Merge in CorelMeet...");
            var mergeReq = new CorelMeetMergeRequest
            {
                TemplateJsonPath = templateJsonPath,
                BackgroundCdrPath = backgroundCdrPath,
                SourcePageIndex = pageIndex,
                DataPath = dataPath,
                PhotosDir = photosDir,
                PhotoScale = scale,
                PhotoAnchor = 4,
                TargetCdrVersion = targetVersion,
                OutputCdrPath = outputCdrPath
            };

            if (AutoHindiFontMapCheckBox.IsChecked == true)
            {
                var mapped = await CorelMeetClient.TryPrepareHindiMappedInlineDataAsync(_currentSnapshot.Plan, dataPath);
                if (mapped.HasOverrides)
                {
                    mergeReq.InlineHeaders = mapped.Headers;
                    mergeReq.InlineRows = mapped.Rows;
                }
            }

            var mergeResult = await CorelMeetClient.RunMergeAsync(mergeReq);

            RefreshCorelMeetBadge();
            if (!mergeResult.Ok)
            {
                SetMergeStatus("error", mergeResult.Message);
                return;
            }

            _lastMergedCdrPath = mergeResult.OutputCdrPath;
            SetMergeStatus("normal", "Opening merged CDR in CorelDRAW...");
            if (CorelDrawDockerBridge.OpenMergedDocumentSafely(mergeResult.OutputCdrPath, out var openMsg))
            {
                var warnSuffix = mergeResult.Warnings.Count > 0 ? $" ({mergeResult.Warnings.Count} warning(s))" : string.Empty;
                SetMergeStatus("success", $"{openMsg}{warnSuffix}", mergeResult.OutputCdrPath);
            }
            else
            {
                SetMergeStatus("warning", $"{mergeResult.Message} ({openMsg})", mergeResult.OutputCdrPath);
            }
        }
        catch (Exception ex)
        {
            SetMergeStatus("error", $"Print Merge failed: {ex.Message}");
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(backgroundCdrPath))
            {
                try { File.Delete(backgroundCdrPath); } catch { }
            }
            _isSendingApi = false;
            UpdateActionButtonsState();
        }
    }

    private void OpenMergeFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var dir = (MergeOutputFolderTextBox.Text ?? string.Empty).Trim();
        try
        {
            if (!string.IsNullOrWhiteSpace(_lastMergedCdrPath) && File.Exists(_lastMergedCdrPath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_lastMergedCdrPath}\"")
                {
                    UseShellExecute = true
                });
                return;
            }
            if (string.IsNullOrWhiteSpace(dir)) return;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SetMergeStatus("error", $"Cannot open folder: {ex.Message}");
        }
    }

    private void SetMergeStatus(string level, string text, string? tooltip = null)
    {
        MergeStatusLineText.Text = text;
        MergeStatusLineText.ToolTip = tooltip ?? text;
        MergeStatusLineText.Foreground = level switch
        {
            "error" => (Brush)FindResource("CorelDockerErrorFg"),
            "warning" => (Brush)FindResource("CorelDockerWarningFg"),
            "success" => (Brush)FindResource("CorelDockerSuccessFg"),
            _ => (Brush)FindResource("CorelDockerTextSecondary")
        };
    }

    private SheetScopeMode GetSelectedSheetScope()
    {
        if (SheetScopeComboBox.SelectedItem is ComboBoxItem cbi &&
            Enum.TryParse<SheetScopeMode>(cbi.Tag?.ToString(), out var mode))
        {
            return mode;
        }
        return SheetScopeMode.AllPages;
    }

    private void SheetScopeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        RefreshCardSheetState(autoSwitchIfMultiCard: false);
    }

    private void DetectCardsButton_Click(object sender, RoutedEventArgs e)
        => RefreshCardSheetState(autoSwitchIfMultiCard: false);

    private void RefreshCardSheetState(bool autoSwitchIfMultiCard)
    {
        var scope = GetSelectedSheetScope();
        var sheetSnapshot = CorelDrawDockerBridge.InspectDocumentForCardSheet(scope);
        _currentSheetSnapshot = sheetSnapshot;

        var plan = sheetSnapshot.Plan;
        var splittable = plan.SplitCandidateCards;
        SplitTabButton.Content = splittable > 0 ? $"Split ({splittable})" : "Split";

        if (!sheetSnapshot.HasActiveDocument)
        {
            SheetBannerText.Text = "No active CorelDRAW document";
            SheetBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            SheetCardSizeText.Text = "Card Size: —";
            SheetBreakdownText.Visibility = Visibility.Collapsed;
            DetectedCardsHeaderText.Text = "Detected Cards (0)";
            DetectedCardsListBox.ItemsSource = null;
            SplitToPagesButton.Content = "Move to Separate Pages";
            SetSplitStatus("warning", sheetSnapshot.StatusMessage);
            UpdateActionButtonsState();
            return;
        }

        if (splittable > 0)
        {
            var gridNote = plan.PageSummaries.Count == 1 &&
                           plan.PageSummaries[0].ColumnCount > 0 &&
                           plan.PageSummaries[0].RowCount > 0
                ? $" • {plan.PageSummaries[0].ColumnCount}×{plan.PageSummaries[0].RowCount}"
                : string.Empty;
            var pgWord = plan.NeedsSplitPageCount == 1 ? "page" : "pages";
            SheetBannerText.Text = $"✓ {splittable} Card(s) Detected ({plan.NeedsSplitPageCount} {pgWord}{gridNote})";
            SheetBannerText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");

            var sizeLabel = plan.HasMixedSizes
                ? $"{plan.CanonicalCardWidthMm:0.#} × {plan.CanonicalCardHeightMm:0.#} mm (mixed sizes)"
                : $"{plan.CanonicalCardWidthMm:0.#} × {plan.CanonicalCardHeightMm:0.#} mm ({plan.CardOrientation})";
            SheetCardSizeText.Text = $"Card Size: {sizeLabel}";

            if (plan.PageSummaries.Count > 1)
            {
                var breakdownParts = plan.PageSummaries
                    .Where(ps => ps.Cards.Count > 0)
                    .Select(ps => $"P{ps.PageIndex}:{ps.Cards.Count}");
                SheetBreakdownText.Text = "Pages: " + string.Join("  ", breakdownParts);
                SheetBreakdownText.Visibility = Visibility.Visible;
            }
            else
            {
                SheetBreakdownText.Visibility = Visibility.Collapsed;
            }

            _suppressSelectionSelect = true;
            try
            {
                DetectedCardsListBox.ItemsSource = plan.Cards;
            }
            finally
            {
                _suppressSelectionSelect = false;
            }

            DetectedCardsHeaderText.Text = $"Detected Cards ({plan.Cards.Count})";
            SplitToPagesButton.Content = $"Move {splittable} Card(s) → Pages";
            SetSplitStatus("success", $"{plan.StatusSummary} Click to move each card onto its own page.");

            if (autoSwitchIfMultiCard && splittable >= 2 && _activeTab != IdCardDockTab.Merge)
            {
                ApplyActiveTabVisual(IdCardDockTab.Split);
            }
        }
        else
        {
            SheetBannerText.Text = plan.TotalCards > 0
                ? "✓ Already 1 card per card-sized page"
                : "No multi-card sheet detected";
            SheetBannerText.Foreground = plan.TotalCards > 0
                ? (Brush)FindResource("CorelDockerSuccessFg")
                : (Brush)FindResource("CorelDockerWarningFg");

            SheetCardSizeText.Text = plan.CanonicalCardWidthMm > 0
                ? $"Card Size: {plan.CanonicalCardWidthMm:0.#} × {plan.CanonicalCardHeightMm:0.#} mm"
                : "Tip: Group each card or use a border box if cards overlap.";
            SheetBreakdownText.Visibility = Visibility.Collapsed;
            DetectedCardsHeaderText.Text = "Detected Cards (0)";
            DetectedCardsListBox.ItemsSource = null;
            SplitToPagesButton.Content = "Move to Separate Pages";
            SetSplitStatus("normal", sheetSnapshot.StatusMessage);

            if (autoSwitchIfMultiCard && _activeTab != IdCardDockTab.Merge)
            {
                ApplyActiveTabVisual(IdCardDockTab.Template);
            }
        }

        UpdateActionButtonsState();
    }

    private void DetectedCardsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelectionSelect) return;
        if (DetectedCardsListBox.SelectedItem is DetectedSheetCard card)
        {
            CorelDrawDockerBridge.SelectCardShapesOnPage(card.SourcePageIndex, card.ShapeStaticIds);
        }
    }

    private void SplitToPagesButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshCardSheetState(autoSwitchIfMultiCard: false);
        if (_currentSheetSnapshot == null ||
            !_currentSheetSnapshot.HasActiveDocument ||
            _currentSheetSnapshot.Plan.SplitCandidateCards <= 0)
        {
            SetSplitStatus("warning", "No splittable cards found on the chosen scope.");
            return;
        }

        var options = new CardSheetSplitOptions
        {
            ResizePageToCardSize = ResizeCardPageCheckBox.IsChecked == true,
            CenterCardOnPage = CenterCardPageCheckBox.IsChecked == true,
            RemoveOrphanSheetChrome = CleanSheetChromeCheckBox.IsChecked == true,
            GroupEachCard = GroupCardShapesCheckBox.IsChecked == true
        };

        SetSplitStatus("normal", "Moving cards onto separate card-sized pages...");
        var res = CorelDrawDockerBridge.SplitCardsToSeparatePages(_currentSheetSnapshot, options);
        if (res.Success)
        {
            _userPinnedTab = true;
            RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: true);
            ApplyActiveTabVisual(IdCardDockTab.Split);
            SetSplitStatus("success", res.Message);
        }
        else
        {
            SetSplitStatus("error", res.Message);
        }
    }

    private void SplitUndoButton_Click(object sender, RoutedEventArgs e)
    {
        if (CorelDrawDockerBridge.UndoLastCorelAction(out var msg))
        {
            RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: true);
            ApplyActiveTabVisual(IdCardDockTab.Split);
            SetSplitStatus("success", msg);
        }
        else
        {
            SetSplitStatus("warning", msg);
        }
    }

    private void SetSplitStatus(string level, string text)
    {
        SplitStatusLineText.Text = text;
        SplitStatusLineText.ToolTip = text;
        SplitStatusLineText.Foreground = level switch
        {
            "error" => (Brush)FindResource("CorelDockerErrorFg"),
            "warning" => (Brush)FindResource("CorelDockerWarningFg"),
            "success" => (Brush)FindResource("CorelDockerSuccessFg"),
            _ => (Brush)FindResource("CorelDockerTextSecondary")
        };
    }
}
