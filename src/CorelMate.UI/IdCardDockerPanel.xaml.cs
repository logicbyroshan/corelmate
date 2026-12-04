using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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
    private readonly Dictionary<string, (IdCardItemRole Role, string Placeholder, string Key, string Label)> _userOverrides =
        new(StringComparer.Ordinal);
    private bool _isSendingApi;

    public string Title => "IDCard";
    public string Caption => "IDCard";

    public IdCardDockerPanel()
    {
        InitializeComponent();
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        LoadPrintFlowEndpointSetting();
        LoadSystemOneConfigSetting();
        Loaded += (_, _) => RefreshDocumentState(preserveCustomFolder: false, clearOverrides: false);
    }

    private void RefreshDocumentState(bool preserveCustomFolder, bool clearOverrides)
    {
        if (clearOverrides)
        {
            _userOverrides.Clear();
        }

        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard();
        _currentSnapshot = snapshot;

        DocSummaryText.Text = snapshot.StatusMessage;
        DocSummaryText.ToolTip = snapshot.StatusMessage;

        if (snapshot.HasActiveDocument)
        {
            ApplySavedOverridesToPlan(snapshot.Plan);

            if (!preserveCustomFolder || string.IsNullOrWhiteSpace(OutputFolderTextBox.Text))
            {
                OutputFolderTextBox.Text = snapshot.DefaultOutputDir;
            }

            OutputFilePreviewText.Text = $"{snapshot.BaseName}_Template.pdf • {snapshot.BaseName}_Fields.json";
            OutputFilePreviewText.ToolTip = OutputFilePreviewText.Text;

            UpdateDetectionSummary(snapshot.Plan);
            BindMappingRows();

            var dynCount = snapshot.Plan.DynamicFields.Count;
            if (snapshot.Plan.IsIdCardDetected)
            {
                SetStatus("success", $"Current page: {dynCount} dynamic field(s)" +
                                     (snapshot.Plan.PhotoSlot.Found ? " + Photo slot ready." : "."));
            }
            else
            {
                SetStatus("warning", $"Low ID Card match ({snapshot.Plan.DetectionConfidence}%). Verify items before generating.");
            }
        }
        else
        {
            DetectionBannerText.Text = "No active CorelDRAW document";
            DetectionBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            PhotoSummaryText.Text = "Photo Slot: — • Fonts: 0";
            FieldsHeaderText.Text = "Mapping (0)";
            FieldsListBox.ItemsSource = null;
            ClearSelectionEditor();
            OutputFilePreviewText.Text = "Untitled_IDCard_Template.pdf • Untitled_IDCard_Fields.json";
            SetStatus("warning", snapshot.StatusMessage);
        }
    }

    private void ApplySavedOverridesToPlan(IdCardTemplatePlan plan)
    {
        if (_userOverrides.Count == 0) return;

        var changed = false;
        foreach (var item in plan.AllItems)
        {
            var overrideKey = $"{plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}";
            if (_userOverrides.TryGetValue(overrideKey, out var ov))
            {
                item.Role = ov.Role;
                item.Placeholder = ov.Placeholder;
                item.Key = ov.Key;
                item.Label = ov.Label;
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
        var successBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var warningBrush = (Brush)FindResource("CorelDockerWarningFg");

        if (plan.IsIdCardDetected)
        {
            DetectionBannerText.Text = $"✓ ID Card Page #{plan.PageIndex} ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.Orientation})";
            DetectionBannerText.Foreground = successBrush;
        }
        else
        {
            DetectionBannerText.Text = $"⚠ Page #{plan.PageIndex}: Low ID Card match ({plan.DetectionConfidence}%)";
            DetectionBannerText.Foreground = warningBrush;
        }

        var photoText = plan.PhotoSlot.Found
            ? $"Photo: {plan.PhotoSlot.ShapeType} ({plan.PhotoSlot.WidthMm:0.#}×{plan.PhotoSlot.HeightMm:0.#}mm)"
            : "Photo: Not detected";
        PhotoSummaryText.Text = $"{photoText} • Fonts: {plan.FontsUsed.Count}";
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
        FieldsHeaderText.Text = $"Mapping ({_currentSnapshot.Plan.DynamicFields.Count} dynamic, {_currentSnapshot.Plan.StaticElements.Count} static)";
        ClearSelectionEditor();
    }

    private void ClearSelectionEditor()
    {
        ItemRoleComboBox.SelectedIndex = -1;
        ItemRoleComboBox.IsEnabled = false;
        PlaceholderTagTextBox.Text = string.Empty;
        PlaceholderTagTextBox.IsEnabled = false;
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
        => RefreshDocumentState(preserveCustomFolder: true, clearOverrides: true);

    private void ShowStaticCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        BindMappingRows();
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

            PlaceholderTagTextBox.Text = string.IsNullOrWhiteSpace(item.Placeholder)
                ? IdCardTemplateAnalyzer.NormalizePlaceholderFromLabel(item.OriginalText, out _, out _)
                : item.Placeholder;
            PlaceholderTagTextBox.IsEnabled = true;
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

        var rawTag = (PlaceholderTagTextBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(rawTag))
        {
            var cleanedTagInner = rawTag.Trim('<', '>', '{', '}', '[', ']').Trim();
            var normalizedTag = rawTag.StartsWith("<<", StringComparison.Ordinal) && rawTag.EndsWith(">>", StringComparison.Ordinal)
                ? rawTag
                : $"<<{cleanedTagInner}>>";
            item.Placeholder = normalizedTag;
            var stripped = normalizedTag.Trim('<', '>', ' ');
            item.Key = Regex.Replace(stripped, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(item.Label)) item.Label = stripped;
        }

        var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}";
        _userOverrides[overrideKey] = (item.Role, item.Placeholder, item.Key, item.Label);

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();
        SetStatus("success", $"Updated '{item.Placeholder}' ({item.RoleBadge}).");
    }

    private async void AiDecideButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isSendingApi) return;

        RefreshDocumentState(preserveCustomFolder: true, clearOverrides: false);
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
        SetStatus("normal", $"Asking {cfg.ModelName} (/v1/systemone) to classify page #{_currentSnapshot.Plan.PageIndex}...");

        try
        {
            var aiResult = await SystemOneHttpClient.DecideAndApplyAsync(
                cfg,
                _currentSnapshot.AnalysisInput,
                _currentSnapshot.Plan,
                CancellationToken.None);

            if (aiResult.Success)
            {
                // Persist refined decisions as active overrides so Confirm & Generate uses them cleanly.
                foreach (var item in _currentSnapshot.Plan.AllItems)
                {
                    var key = $"{_currentSnapshot.Plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}";
                    _userOverrides[key] = (item.Role, item.Placeholder, item.Key, item.Label);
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
        catch
        {
        }
    }

    private static void SaveSystemOneConfigSetting(SystemOneConfig cfg)
    {
        try
        {
            var path = GetSystemOneSettingPath();
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir!);
            var content = $"url={cfg.EndpointUrl}\nmodel={cfg.ModelName}\nkey={cfg.ApiKey}\n";
            File.WriteAllText(path, content, new UTF8Encoding(false));
        }
        catch
        {
        }
    }

    private static string GetSystemOneSettingPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "CorelMate", "systemone_config.txt");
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
        => TryRunConfirmedTemplateGeneration(out _);

    private bool TryRunConfirmedTemplateGeneration(out IdCardExportResult? exportResult)
    {
        exportResult = null;

        // Always re-scan active current page while preserving user overrides
        RefreshDocumentState(preserveCustomFolder: true, clearOverrides: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open an ID Card document on the active page before generating.");
            return false;
        }

        var exportPdf = ExportPdfCheckBox.IsChecked == true;
        var exportJson = ExportJsonCheckBox.IsChecked == true;
        if (!exportPdf && !exportJson)
        {
            SetStatus("warning", "Select at least one output (PDF or JSON).");
            return false;
        }

        var useMappingTags = (PdfModeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "tags";

        var confirmDialog = new IdCardConfirmWindow(
            _currentSnapshot.Plan,
            exportPdf,
            exportJson,
            useMappingTags);

        var owner = Window.GetWindow(this);
        if (owner != null)
        {
            confirmDialog.Owner = owner;
        }
        else
        {
            confirmDialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        if (confirmDialog.ShowDialog() != true)
        {
            SetStatus("normal", "Template generation cancelled.");
            return false;
        }

        var result = CorelDrawDockerBridge.GenerateIdCardTemplate(
            _currentSnapshot,
            OutputFolderTextBox.Text ?? string.Empty,
            exportPdf,
            exportJson,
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

        // If user has not generated the current page's template files yet, ask for confirmation & generate first.
        if (_currentSnapshot == null ||
            _lastExportResult == null ||
            !_lastExportResult.Success ||
            string.IsNullOrWhiteSpace(_lastExportResult.PdfPath) ||
            !File.Exists(_lastExportResult.PdfPath))
        {
            if (!TryRunConfirmedTemplateGeneration(out var freshExport) || freshExport == null)
            {
                return;
            }
            _lastExportResult = freshExport;
        }

        if (_currentSnapshot == null || _lastExportResult == null)
        {
            return;
        }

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
        catch
        {
        }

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
        catch
        {
        }
    }

    private static string GetEndpointSettingPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "CorelMate", "printflow_endpoint.txt");
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var dir = (OutputFolderTextBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(dir)) return;

        try
        {
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SetStatus("error", $"Cannot open folder: {ex.Message}");
        }
    }
}
