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
    public string SubLine => $"{Item.MetaLine} • {Item.PreviewLine}";
    public Brush BadgeBrush { get; set; } = Brushes.Gray;
}

public partial class IdCardDockerPanel : UserControl
{
    private IdCardDocumentSnapshot? _currentSnapshot;
    private IdCardExportResult? _lastExportResult;
    private string _activePageContextKey = string.Empty;
    private readonly Dictionary<string, IdCardFieldPlanItem> _manualAddedOrUpdated =
        new(StringComparer.Ordinal);
    private bool _isSendingApi;

    public string Title => "IDCard";
    public string Caption => "IDCard";

    public IdCardDockerPanel()
    {
        InitializeComponent();
        PlaceholderTagComboBox.ItemsSource = IdCardTemplateAnalyzer.StandardTagOptions;
        InsertFieldComboBox.ItemsSource = IdCardTemplateAnalyzer.StandardTagOptions
            .Where(t => !string.Equals(t, "@Photo", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        InsertFieldComboBox.Text = "@Name";
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        LoadPrintFlowConfigSetting();
        LoadSystemOneConfigSetting();
        Loaded += (_, _) => RefreshDocumentState(preserveCustomFolder: false, forceResetOverrides: false);
    }

    private void RefreshDocumentState(bool preserveCustomFolder, bool forceResetOverrides)
    {
        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard();
        var newContextKey = snapshot.HasActiveDocument
            ? $"{snapshot.DocumentName}|{snapshot.ActivePageIndex}|{snapshot.PageWidthMm:0.##}x{snapshot.PageHeightMm:0.##}"
            : string.Empty;

        // Always work cleanly on latest page/doc: clear any stale overrides when document or page changed or forced
        if (forceResetOverrides || !string.Equals(_activePageContextKey, newContextKey, StringComparison.Ordinal))
        {
            _manualAddedOrUpdated.Clear();
            _lastExportResult = null;
            _activePageContextKey = newContextKey;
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
            }

            UpdateDetectionSummary(snapshot.Plan);
            BindMappingRows();
            UpdateActionButtonsState();

            var dynCount = snapshot.Plan.DynamicFields.Count;
            SetStatus(
                snapshot.Plan.IsIdCardDetected ? "success" : "warning",
                snapshot.Plan.IsIdCardDetected
                    ? $"Page #{snapshot.Plan.PageIndex}: {dynCount} dynamic field(s)" +
                      (snapshot.Plan.PhotoSlot.Found ? " + Photo ready for PrintFlow." : " ready for PrintFlow.")
                    : $"Page #{snapshot.Plan.PageIndex} ({snapshot.Plan.DetectionConfidence}%): add/insert @Tag fields or click Send to PrintFlow.");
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
            SetStatus("warning", snapshot.StatusMessage);
        }
    }

    private void UpdateActionButtonsState()
    {
        var hasDoc = _currentSnapshot?.HasActiveDocument == true;
        var canAct = hasDoc && !_isSendingApi;
        SendPrintFlowButton.IsEnabled = canAct;
        ExportButton.IsEnabled = canAct;
        AiDecideButton.IsEnabled = canAct;
        InsertTagButton.IsEnabled = canAct;
        InsertPhotoBoxButton.IsEnabled = canAct;
        AddSelectedButton.IsEnabled = canAct;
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
        _lastExportResult = null;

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
        _lastExportResult = null;

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();
        SetStatus("success", $"Updated '{item.Placeholder}' ({item.RoleBadge}).");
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
        => TryRunTemplateGeneration(requirePdf: false, out _);

    private bool TryRunTemplateGeneration(bool requirePdf, out IdCardExportResult? exportResult)
    {
        exportResult = null;

        RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open an ID Card document on the active page first.");
            return false;
        }

        var exportPdf = ExportPdfCheckBox.IsChecked == true;
        var exportJson = ExportJsonCheckBox.IsChecked == true;
        if (requirePdf && !exportPdf)
        {
            SetStatus("warning", "Check 'Export Editable PDF' before sending to PrintFlow.");
            return false;
        }
        if (!exportPdf && !exportJson)
        {
            SetStatus("warning", "Select at least one output checkbox (PDF or JSON).");
            return false;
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
                return false;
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
            _lastExportResult = result;
            exportResult = result;
            var detail = $"PDF: {result.PdfPath}\nJSON: {result.JsonPath}";
            SetStatus("success", result.Message, detail);
            return true;
        }

        SetStatus("error", result.Message);
        return false;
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
                _lastExportResult = null;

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

    private async void SendPrintFlowButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isSendingApi) return;

        var endpointUrl = (PrintFlowEndpointTextBox.Text ?? string.Empty).Trim();
        var printFlowKey = (PrintFlowApiKeyBox.Password ?? string.Empty).Trim();
        SavePrintFlowConfigSetting(endpointUrl, printFlowKey);

        if (!PrintFlowEndpointHelper.TryValidateEndpointUrl(endpointUrl, hasApiKey: printFlowKey.Length > 0, out _, out var urlError))
        {
            SetStatus("warning", urlError);
            return;
        }

        // Always export fresh PDF + PrintFlow JSON from the current active page & mapping edits before sending
        if (!TryRunTemplateGeneration(requirePdf: true, out var export) || export == null)
        {
            return;
        }

        var jsonContent = !string.IsNullOrEmpty(export.JsonPath) && File.Exists(export.JsonPath)
            ? File.ReadAllText(export.JsonPath, Encoding.UTF8)
            : IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(_currentSnapshot!.Plan);

        var req = new PrintFlowUploadRequest
        {
            EndpointUrl = endpointUrl,
            ApiKey = printFlowKey,
            AutoStartPrint = AutoStartPrintCheckBox.IsChecked == true,
            DocumentName = _currentSnapshot!.BaseName,
            TemplatePdfPath = export.PdfPath,
            FieldsJsonPath = export.JsonPath,
            TemplateJsonContent = jsonContent
        };

        _isSendingApi = true;
        UpdateActionButtonsState();
        SetStatus("normal", $"Sending template to PrintFlow ({endpointUrl})...");

        try
        {
            var apiResult = await PrintFlowApiClient.SendTemplateAsync(
                req,
                _currentSnapshot.Plan,
                CancellationToken.None);

            SetStatus(apiResult.Success ? "success" : "warning", apiResult.Message, apiResult.ResponseBody);
        }
        catch (Exception ex)
        {
            SetStatus("error", $"PrintFlow send error: {ex.Message}");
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

    private void PrintFlowConfigChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        SavePrintFlowConfigSetting(
            PrintFlowEndpointTextBox.Text ?? string.Empty,
            PrintFlowApiKeyBox.Password ?? string.Empty);
    }

    private void LoadPrintFlowConfigSetting()
    {
        PrintFlowEndpointTextBox.Text = PrintFlowUploadRequest.DefaultEndpointUrl;

        var configPath = GetPrintFlowConfigPath();
        if (File.Exists(configPath))
        {
            var map = ApiSecretStore.LoadConfigMap(configPath, "printflow", out var key, out var migrated);
            if (map.TryGetValue("url", out var url) && !string.IsNullOrWhiteSpace(url))
            {
                PrintFlowEndpointTextBox.Text = url;
            }
            if (!string.IsNullOrEmpty(key))
            {
                PrintFlowApiKeyBox.Password = key;
            }
            if (migrated)
            {
                SavePrintFlowConfigSetting(PrintFlowEndpointTextBox.Text, key);
            }
            return;
        }

        // Migrate legacy printflow_endpoint.txt into printflow_config.txt
        try
        {
            var legacyPath = GetLegacyEndpointSettingPath();
            if (File.Exists(legacyPath))
            {
                var saved = File.ReadAllText(legacyPath, Encoding.UTF8).Trim();
                if (!string.IsNullOrEmpty(saved))
                {
                    PrintFlowEndpointTextBox.Text = saved;
                    SavePrintFlowConfigSetting(saved, string.Empty);
                }
            }
        }
        catch { }
    }

    private static void SavePrintFlowConfigSetting(string url, string apiKey)
    {
        var cleanUrl = string.IsNullOrWhiteSpace(url) ? PrintFlowUploadRequest.DefaultEndpointUrl : url.Trim();
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["url"] = cleanUrl
        };
        ApiSecretStore.SaveConfigMap(GetPrintFlowConfigPath(), "printflow", values, apiKey);
    }

    private static string GetPrintFlowConfigPath()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorelMate", "printflow_config.txt");

    private static string GetLegacyEndpointSettingPath()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorelMate", "printflow_endpoint.txt");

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
}
