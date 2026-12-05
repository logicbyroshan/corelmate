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
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        LoadPrintFlowEndpointSetting();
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

            var dynCount = snapshot.Plan.DynamicFields.Count;
            SetStatus(
                snapshot.Plan.IsIdCardDetected ? "success" : "warning",
                snapshot.Plan.IsIdCardDetected
                    ? $"Page #{snapshot.Plan.PageIndex}: {dynCount} dynamic field(s)" +
                      (snapshot.Plan.PhotoSlot.Found ? " + Photo ready." : ".")
                    : $"Low ID Card confidence ({snapshot.Plan.DetectionConfidence}%). Use + Add Field or Update if needed.");
        }
        else
        {
            DetectionBannerText.Text = "No active CorelDRAW document";
            DetectionBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            PhotoSummaryText.Text = "Photo Slot: —";
            FieldsHeaderText.Text = "Fields (0)";
            FieldsListBox.ItemsSource = null;
            ClearSelectionEditor();
            SetStatus("warning", snapshot.StatusMessage);
        }
    }

    private void ApplyManualEditsToPlan(IdCardTemplatePlan plan)
    {
        if (_manualAddedOrUpdated.Count == 0) return;

        var byShapeKey = new Dictionary<string, IdCardFieldPlanItem>(StringComparer.Ordinal);
        foreach (var item in plan.AllItems)
        {
            byShapeKey[$"{plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}"] = item;
        }

        foreach (var kvp in _manualAddedOrUpdated)
        {
            if (byShapeKey.TryGetValue(kvp.Key, out var existing))
            {
                existing.Role = kvp.Value.Role;
                existing.Placeholder = kvp.Value.Placeholder;
                existing.Key = kvp.Value.Key;
                existing.Label = kvp.Value.Label;
            }
            else if (kvp.Value.PageIndex == plan.PageIndex)
            {
                plan.AllItems.Add(CloneItem(kvp.Value));
            }
        }

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(plan);
    }

    private void UpdateDetectionSummary(IdCardTemplatePlan plan)
    {
        var successBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var warningBrush = (Brush)FindResource("CorelDockerWarningFg");

        if (plan.IsIdCardDetected)
        {
            DetectionBannerText.Text = $"✓ ID Card Page #{plan.PageIndex} ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm)";
            DetectionBannerText.Foreground = successBrush;
        }
        else
        {
            DetectionBannerText.Text = $"⚠ Page #{plan.PageIndex} ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.DetectionConfidence}%)";
            DetectionBannerText.Foreground = warningBrush;
        }

        var photoText = plan.PhotoSlot.Found
            ? $"Photo: {plan.PhotoSlot.ShapeType} ({plan.PhotoSlot.WidthMm:0.#}×{plan.PhotoSlot.HeightMm:0.#}mm)"
            : "Photo: Not detected";
        PhotoSummaryText.Text = $"{photoText} • {plan.FontsUsed.Count} font(s)";
        PhotoSummaryText.ToolTip = plan.DetectionReasons.Count > 0
            ? string.Join("\n", plan.DetectionReasons)
            : PhotoSummaryText.Text;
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

        var rows = new List<IdCardMappingRowViewModel>();
        foreach (var item in _currentSnapshot.Plan.AllItems)
        {
            if (!showStatic && item.Role == IdCardItemRole.StaticKept)
            {
                continue;
            }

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
        if (!IsLoaded) return;
        BindMappingRows();
    }

    private void ExportOptionsCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || StripDynamicPdfCheckBox == null || PutTagsPdfCheckBox == null) return;
        var pdfEnabled = ExportPdfCheckBox.IsChecked == true;
        StripDynamicPdfCheckBox.IsEnabled = pdfEnabled;
        PutTagsPdfCheckBox.IsEnabled = pdfEnabled;
    }

    private void AddSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        }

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
                // Avoid duplicate canonical keys on manual add unless custom
                EnsureUniqueManualKey(_currentSnapshot.Plan, sel);
                _currentSnapshot.Plan.AllItems.Add(sel);
                _manualAddedOrUpdated[overrideKey] = CloneItem(sel);
                addedCount++;
            }
        }

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();

        // Focus newly added item cleanly in list and highlight Tag box so user can immediately type field name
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

        SetStatus("success", $"Added {addedCount}, promoted {updatedCount} selected shape(s). Type Tag (e.g. @Name) and press Update if needed.");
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
        => TryRunTemplateGeneration(out _);

    private bool TryRunTemplateGeneration(out IdCardExportResult? exportResult)
    {
        exportResult = null;

        // Always inspect the current live page first (drops overrides automatically if document/page changed)
        RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open an ID Card document on the active page before generating.");
            return false;
        }

        var exportPdf = ExportPdfCheckBox.IsChecked == true;
        var exportJson = ExportJsonCheckBox.IsChecked == true;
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
                SetStatus("normal", "Template generation cancelled.");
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
        AiDecideButton.IsEnabled = false;
        ExportButton.IsEnabled = false;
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
            AiDecideButton.IsEnabled = true;
            ExportButton.IsEnabled = true;
        }
    }

    private async void SendPrintFlowButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isSendingApi) return;

        var endpointUrl = (PrintFlowEndpointTextBox.Text ?? string.Empty).Trim();
        SavePrintFlowEndpointSetting(endpointUrl);

        if (!PrintFlowEndpointHelper.TryValidateEndpointUrl(endpointUrl, out _, out var urlError))
        {
            SetStatus("warning", urlError);
            return;
        }

        if (_currentSnapshot == null ||
            _lastExportResult == null ||
            !_lastExportResult.Success ||
            string.IsNullOrWhiteSpace(_lastExportResult.PdfPath) ||
            !File.Exists(_lastExportResult.PdfPath))
        {
            if (!TryRunTemplateGeneration(out var freshExport) || freshExport == null)
            {
                return;
            }
            _lastExportResult = freshExport;
        }

        if (_currentSnapshot == null || _lastExportResult == null) return;

        var jsonContent = !string.IsNullOrWhiteSpace(_lastExportResult.JsonPath) && File.Exists(_lastExportResult.JsonPath)
            ? File.ReadAllText(_lastExportResult.JsonPath, Encoding.UTF8)
            : IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(_currentSnapshot.Plan);

        var req = new PrintFlowUploadRequest
        {
            EndpointUrl = endpointUrl,
            DocumentName = _currentSnapshot.BaseName,
            TemplatePdfPath = _lastExportResult.PdfPath,
            FieldsJsonPath = _lastExportResult.JsonPath,
            TemplateJsonContent = jsonContent,
            AutoStartPrint = AutoStartPrintCheckBox.IsChecked == true
        };

        _isSendingApi = true;
        SendPrintFlowButton.IsEnabled = false;
        ExportButton.IsEnabled = false;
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
            SendPrintFlowButton.IsEnabled = true;
            ExportButton.IsEnabled = true;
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

        try
        {
            var path = GetSystemOneSettingPath();
            if (!File.Exists(path)) return;
            foreach (var rawLine in File.ReadAllLines(path, Encoding.UTF8))
            {
                var sep = rawLine.IndexOf('=');
                if (sep <= 0) continue;
                var k = rawLine.Substring(0, sep).Trim();
                var v = rawLine.Substring(sep + 1).Trim();
                if (k == "url" && !string.IsNullOrEmpty(v)) SystemOneEndpointTextBox.Text = v;
                else if (k == "model" && !string.IsNullOrEmpty(v)) SystemOneModelComboBox.Text = v;
                else if (k == "key" && !string.IsNullOrEmpty(v)) SystemOneApiKeyBox.Password = v;
            }
        }
        catch { }
    }

    private static void SaveSystemOneConfigSetting(SystemOneConfig cfg)
    {
        try
        {
            var path = GetSystemOneSettingPath();
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir!);
            File.WriteAllText(path, $"url={cfg.EndpointUrl}\nmodel={cfg.ModelName}\nkey={cfg.ApiKey}\n", new UTF8Encoding(false));
        }
        catch { }
    }

    private static string GetSystemOneSettingPath()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorelMate", "systemone_config.txt");

    private void PrintFlowEndpointTextBox_LostFocus(object sender, RoutedEventArgs e)
        => SavePrintFlowEndpointSetting(PrintFlowEndpointTextBox.Text ?? string.Empty);

    private void LoadPrintFlowEndpointSetting()
    {
        try
        {
            var path = GetEndpointSettingPath();
            if (File.Exists(path))
            {
                var saved = File.ReadAllText(path, Encoding.UTF8).Trim();
                if (!string.IsNullOrEmpty(saved))
                {
                    PrintFlowEndpointTextBox.Text = saved;
                    return;
                }
            }
        }
        catch { }

        PrintFlowEndpointTextBox.Text = PrintFlowUploadRequest.DefaultEndpointUrl;
    }

    private static void SavePrintFlowEndpointSetting(string url)
    {
        try
        {
            var path = GetEndpointSettingPath();
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir!);
            File.WriteAllText(path, (url ?? string.Empty).Trim(), new UTF8Encoding(false));
        }
        catch { }
    }

    private static string GetEndpointSettingPath()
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
