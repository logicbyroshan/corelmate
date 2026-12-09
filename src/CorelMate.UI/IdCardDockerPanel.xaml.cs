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

internal sealed class ProPanelCrossCheckChipViewModel
{
    public ProPanelExpectedField ExpectedField { get; set; } = null!;
    public string ChipLabel { get; set; } = string.Empty;
    public Brush ChipForeground { get; set; } = Brushes.Gray;
    public Brush ChipBorder { get; set; } = Brushes.Gray;
    public string ChipTooltip { get; set; } = string.Empty;
}

public partial class IdCardDockerPanel : UserControl
{
    private IdCardDocumentSnapshot? _currentSnapshot;
    private IdCardExportResult? _lastExportResult;
    private string _activePageContextKey = string.Empty;
    private readonly Dictionary<string, IdCardFieldPlanItem> _manualAddedOrUpdated =
        new(StringComparer.Ordinal);
    private readonly List<ProPanelExpectedField> _proPanelFields = new();
    private ProPanelExpectedField? _activeMissingField;
    private bool _useProPanelTargetMode;
    private bool _isFetchingProPanel;
    private bool _isSendingApi;

    public string Title => "IDCard";
    public string Caption => "IDCard";

    public IdCardDockerPanel()
    {
        InitializeComponent();
        PlaceholderTagComboBox.ItemsSource = IdCardTemplateAnalyzer.StandardTagOptions;
        ProPanelAddFieldComboBox.ItemsSource = IdCardTemplateAnalyzer.StandardTagOptions;
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        LoadProPanelConfigSetting();
        LoadPrintFlowConfigSetting();
        LoadSystemOneConfigSetting();
        Loaded += (_, _) => OnDockerLoaded();
    }

    private void OnDockerLoaded()
    {
        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard(
            _useProPanelTargetMode ? _proPanelFields : null);
        _currentSnapshot = snapshot;
        DocSummaryText.Text = snapshot.StatusMessage;
        DocSummaryText.ToolTip = snapshot.StatusMessage;

        if (_useProPanelTargetMode || Step2MappingPanel.Visibility == Visibility.Visible)
        {
            RefreshDocumentState(preserveCustomFolder: false, forceResetOverrides: false);
        }
        else
        {
            UpdateProPanelCountText();
            Step1StatusText.Text = snapshot.HasActiveDocument
                ? "Fetch client fields from ProPanel or add items, then click Next."
                : snapshot.StatusMessage;
        }
    }

    private async void FetchProPanelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isFetchingProPanel) return;

        var urlTemplate = string.IsNullOrWhiteSpace(ProPanelEndpointTextBox.Text)
            ? ProPanelSchemaHelper.DefaultEndpointTemplate
            : ProPanelEndpointTextBox.Text.Trim();
        var clientId = (ProPanelClientIdTextBox.Text ?? string.Empty).Trim();
        var apiKey = (ProPanelApiKeyBox.Password ?? string.Empty).Trim();
        SaveProPanelConfigSetting(urlTemplate, clientId, apiKey);

        _isFetchingProPanel = true;
        FetchProPanelButton.IsEnabled = false;
        NextToAnalyzeButton.IsEnabled = false;
        Step1StatusText.Foreground = (Brush)FindResource("CorelDockerTextSecondary");
        Step1StatusText.Text = $"Fetching fields for Client '{clientId}' from ProPanel...";

        try
        {
            var res = await ProPanelApiClient.FetchClientFieldsAsync(
                urlTemplate,
                clientId,
                apiKey,
                CancellationToken.None);

            if (res.Success && res.Profile != null)
            {
                _proPanelFields.Clear();
                _proPanelFields.AddRange(res.Profile.Fields);
                BindProPanelChecklist();
                Step1StatusText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");
                Step1StatusText.Text = res.Message;
            }
            else
            {
                Step1StatusText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
                Step1StatusText.Text = res.Message;
            }
        }
        catch (Exception ex)
        {
            Step1StatusText.Foreground = (Brush)FindResource("CorelDockerErrorFg");
            Step1StatusText.Text = $"ProPanel fetch error: {ex.Message}";
        }
        finally
        {
            _isFetchingProPanel = false;
            FetchProPanelButton.IsEnabled = true;
            NextToAnalyzeButton.IsEnabled = true;
        }
    }

    private void ProPanelClientIdTextBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter && FetchProPanelButton.IsEnabled)
        {
            FetchProPanelButton_Click(sender, e);
            e.Handled = true;
        }
    }

    private void ProPanelAddFieldButton_Click(object sender, RoutedEventArgs e)
    {
        var raw = (ProPanelAddFieldComboBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            Step1StatusText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            Step1StatusText.Text = "Type or pick a field name (e.g. Father Name, Class, Phone) first.";
            return;
        }

        var field = ProPanelSchemaHelper.CreateExpectedField(raw, explicitTag: null, isChecked: true);
        var existing = _proPanelFields.FirstOrDefault(f =>
            string.Equals(f.CanonicalTag, field.CanonicalTag, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            existing.IsChecked = true;
            Step1StatusText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");
            Step1StatusText.Text = $"Enabled existing field '{existing.CanonicalTag}'.";
        }
        else
        {
            _proPanelFields.Add(field);
            Step1StatusText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");
            Step1StatusText.Text = $"Added '{field.DisplayLabel}' to checklist.";
        }

        ProPanelAddFieldComboBox.Text = string.Empty;
        BindProPanelChecklist();
    }

    private void ProPanelAddFieldComboBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter)
        {
            ProPanelAddFieldButton_Click(sender, e);
            e.Handled = true;
        }
    }

    private void LoadPresetsButton_Click(object sender, RoutedEventArgs e)
    {
        var presets = ProPanelSchemaHelper.CreateCommonPresets();
        var added = 0;
        foreach (var preset in presets)
        {
            var existing = _proPanelFields.FirstOrDefault(f =>
                string.Equals(f.CanonicalTag, preset.CanonicalTag, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                _proPanelFields.Add(preset);
                added++;
            }
            else
            {
                existing.IsChecked = true;
            }
        }

        BindProPanelChecklist();
        Step1StatusText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");
        Step1StatusText.Text = added > 0
            ? $"Loaded {added} preset ID card field(s). Check/uncheck what is needed, then click Next."
            : "Enabled all preset ID card fields.";
    }

    private void ProPanelSelectAllButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (var f in _proPanelFields) f.IsChecked = true;
        BindProPanelChecklist();
    }

    private void ProPanelSelectNoneButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (var f in _proPanelFields) f.IsChecked = false;
        BindProPanelChecklist();
    }

    private void ProPanelFieldCheckBox_Changed(object sender, RoutedEventArgs e)
        => UpdateProPanelCountText();

    private void BindProPanelChecklist()
    {
        ProPanelFieldsListBox.ItemsSource = null;
        ProPanelFieldsListBox.ItemsSource = _proPanelFields;
        UpdateProPanelCountText();
    }

    private void UpdateProPanelCountText()
    {
        var checkedCount = _proPanelFields.Count(f => f.IsChecked);
        ProPanelCountText.Text = $"Expected Fields ({checkedCount}/{_proPanelFields.Count})";
    }

    private void NextToAnalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_proPanelFields.Count(f => f.IsChecked) == 0)
        {
            Step1StatusText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            Step1StatusText.Text = "Fetch or check at least one field first, or click 'Skip (Auto-Detect All Fields)'.";
            return;
        }

        _useProPanelTargetMode = true;
        SwitchToStep(step2: true);
        RefreshDocumentState(preserveCustomFolder: false, forceResetOverrides: false);
    }

    private void SkipProPanelButton_Click(object sender, RoutedEventArgs e)
    {
        _useProPanelTargetMode = false;
        SwitchToStep(step2: true);
        RefreshDocumentState(preserveCustomFolder: false, forceResetOverrides: false);
    }

    private void BackToStep1Button_Click(object sender, RoutedEventArgs e)
        => SwitchToStep(step2: false);

    private void SwitchToStep(bool step2)
    {
        Step1ChecklistPanel.Visibility = step2 ? Visibility.Collapsed : Visibility.Visible;
        Step2MappingPanel.Visibility = step2 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshDocumentState(bool preserveCustomFolder, bool forceResetOverrides)
    {
        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard(
            _useProPanelTargetMode ? _proPanelFields : null);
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
            UpdateCrossCheckValidation();

            var dynCount = snapshot.Plan.DynamicFields.Count;
            if (!_useProPanelTargetMode)
            {
                SetStatus(
                    snapshot.Plan.IsIdCardDetected ? "success" : "warning",
                    snapshot.Plan.IsIdCardDetected
                        ? $"Page #{snapshot.Plan.PageIndex}: {dynCount} dynamic field(s)" +
                          (snapshot.Plan.PhotoSlot.Found ? " + Photo ready." : ".")
                        : $"Low ID Card confidence ({snapshot.Plan.DetectionConfidence}%). Use + Add Field or Update if needed.");
            }
        }
        else
        {
            DetectionBannerText.Text = "No active CorelDRAW document";
            DetectionBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            PhotoSummaryText.Text = "Photo Slot: —";
            FieldsHeaderText.Text = "Fields (0)";
            FieldsListBox.ItemsSource = null;
            CrossCheckBannerBorder.Visibility = Visibility.Collapsed;
            ExportButton.IsEnabled = false;
            ClearSelectionEditor();
            SetStatus("warning", snapshot.StatusMessage);
        }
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
            DetectionBannerText.Text = $"Unconfirmed Card Layout ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.DetectionConfidence}%)";
            DetectionBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
        }

        var fontsPreview = plan.FontsUsed.Count > 0
            ? $"Fonts: {plan.FontsUsed.Count} ({string.Join(", ", plan.FontsUsed.Take(2))}{(plan.FontsUsed.Count > 2 ? ", …" : string.Empty)})"
            : "Fonts: 0";
        var photoInfo = plan.PhotoSlot.Found
            ? $"Photo: {plan.PhotoSlot.ShapeType} ({plan.PhotoSlot.WidthMm:0.#}×{plan.PhotoSlot.HeightMm:0.#}mm)"
            : "Photo: Not detected";
        PhotoSummaryText.Text = $"{photoInfo} • {fontsPreview}";
    }

    private void UpdateCrossCheckValidation()
    {
        if (!_useProPanelTargetMode || _currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            _activeMissingField = null;
            CrossCheckBannerBorder.Visibility = Visibility.Collapsed;
            MissingFieldAskPanel.Visibility = Visibility.Collapsed;
            Step2ModeBadgeText.Text = "Auto-Detect Mode";
            Step2ModeBadgeText.Foreground = (Brush)FindResource("CorelDockerTextSecondary");
            ExportButton.IsEnabled = _currentSnapshot?.HasActiveDocument == true;
            ExportButton.ToolTip = "Validate and generate template files";
            return;
        }

        var cross = ProPanelSchemaHelper.EvaluateCrossCheck(_proPanelFields, _currentSnapshot.Plan);
        CrossCheckBannerBorder.Visibility = Visibility.Visible;

        var successBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var errorBrush = (Brush)FindResource("CorelDockerErrorFg");
        var warningBrush = (Brush)FindResource("CorelDockerWarningFg");

        var chips = new List<ProPanelCrossCheckChipViewModel>(_proPanelFields.Count);
        foreach (var field in _proPanelFields.Where(f => f.IsChecked))
        {
            chips.Add(new ProPanelCrossCheckChipViewModel
            {
                ExpectedField = field,
                ChipLabel = field.IsMatchedOnCard
                    ? $"✓ {field.CanonicalTag}"
                    : $"⚠ {field.CanonicalTag}",
                ChipForeground = field.IsMatchedOnCard ? successBrush : errorBrush,
                ChipBorder = field.IsMatchedOnCard ? successBrush : errorBrush,
                ChipTooltip = field.IsMatchedOnCard
                    ? $"Found on card (Shape #{field.MatchedShapeId}) — click to select on canvas"
                    : $"Missing '{field.FieldName}' ({field.CanonicalTag}) — click to resolve below"
            });
        }
        CrossCheckChipsItemsControl.ItemsSource = chips;

        Step2ModeBadgeText.Text = $"ProPanel ({cross.MatchedFields.Count}/{cross.TotalChecked})";
        ExportButton.IsEnabled = true;
        if (cross.IsAllMatched)
        {
            _activeMissingField = null;
            MissingFieldAskPanel.Visibility = Visibility.Collapsed;
            Step2ModeBadgeText.Foreground = successBrush;
            CrossCheckBannerBorder.BorderBrush = successBrush;
            CrossCheckSummaryText.Foreground = successBrush;
            CrossCheckSummaryText.Text = $"✓ All {cross.TotalChecked} ProPanel field(s) matched on card.";
            ExportButton.ToolTip = "All ProPanel fields verified — ready to generate template";
            SetStatus("success", $"Cross-check passed ({cross.MatchedFields.Count}/{cross.TotalChecked} matched).");
        }
        else
        {
            if (_activeMissingField == null ||
                !cross.MissingFields.Any(m => string.Equals(m.CanonicalTag, _activeMissingField.CanonicalTag, StringComparison.OrdinalIgnoreCase)))
            {
                _activeMissingField = cross.MissingFields[0];
            }

            MissingFieldAskPanel.Visibility = Visibility.Visible;
            MissingResolveTitleText.Text = $"Missing ({cross.MissingFields.Count} left): {_activeMissingField.FieldName} ({_activeMissingField.CanonicalTag})";
            Step2ModeBadgeText.Foreground = warningBrush;
            CrossCheckBannerBorder.BorderBrush = errorBrush;
            CrossCheckSummaryText.Foreground = errorBrush;
            var missingNames = string.Join(", ", cross.MissingFields.Select(m => m.CanonicalTag));
            CrossCheckSummaryText.Text = $"Blocked — Missing {cross.MissingFields.Count}/{cross.TotalChecked}: {missingNames}";
            ExportButton.ToolTip = $"Resolve missing fields first: {missingNames}";
            SetStatus("warning", $"Ask Designer: '{_activeMissingField.CanonicalTag}' not found — select object & click Link Selection, click + Add on Card, or click Not Needed.");
        }
    }

    private void CrossCheckChipButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not ProPanelCrossCheckChipViewModel chip) return;
        var field = chip.ExpectedField;

        if (field.IsMatchedOnCard && field.MatchedShapeId > 0)
        {
            CorelDrawDockerBridge.SelectShapeOnActivePage(field.MatchedShapeId);
            if (FieldsListBox.ItemsSource is List<IdCardMappingRowViewModel> rows)
            {
                var row = rows.FirstOrDefault(r => r.Item.ShapeStaticId == field.MatchedShapeId);
                if (row != null) FieldsListBox.SelectedItem = row;
            }
            SetStatus("normal", $"Selected matched '{field.CanonicalTag}' on card.");
        }
        else
        {
            _activeMissingField = field;
            MissingResolveTitleText.Text = $"Missing: {field.FieldName} ({field.CanonicalTag})";
            MissingFieldAskPanel.Visibility = Visibility.Visible;
            if (PlaceholderTagComboBox.IsEnabled)
            {
                PlaceholderTagComboBox.Text = field.CanonicalTag;
            }
            SetStatus("warning", $"Resolve '{field.CanonicalTag}': select object in CorelDRAW & click Link Selection, click + Add on Card, or click Not Needed.");
        }
    }

    private void LinkSelectedToMissingButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument || _activeMissingField == null) return;

        var selectedItems = CorelDrawDockerBridge.ReadSelectedShapesForIdCard(out var msg);
        if (selectedItems.Count == 0)
        {
            SetStatus("warning", $"Select the CorelDRAW object for {_activeMissingField.CanonicalTag} first, then click Link Selection. ({msg})");
            return;
        }

        var sel = selectedItems[0];
        var isPhotoTarget = string.Equals(_activeMissingField.CanonicalKey, "photo", StringComparison.OrdinalIgnoreCase);
        sel.Role = isPhotoTarget ? IdCardItemRole.PhotoFrame : IdCardItemRole.DynamicValue;
        sel.Key = _activeMissingField.CanonicalKey;
        sel.Placeholder = _activeMissingField.CanonicalTag;
        sel.Label = _activeMissingField.FieldName;
        sel.ValueType = _activeMissingField.ValueType;
        sel.PairingMode = "manual_selection";

        var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{sel.ShapeStaticId}:{sel.InlineLineStart}";
        var existing = _currentSnapshot.Plan.AllItems.FirstOrDefault(i => i.ShapeStaticId == sel.ShapeStaticId && !i.IsInlineKeyValuePart);
        if (existing != null)
        {
            existing.Role = sel.Role;
            existing.Key = sel.Key;
            existing.Placeholder = sel.Placeholder;
            existing.Label = sel.Label;
            existing.ValueType = sel.ValueType;
            existing.PairingMode = sel.PairingMode;
            _manualAddedOrUpdated[overrideKey] = CloneItem(existing);
        }
        else
        {
            _currentSnapshot.Plan.AllItems.Add(sel);
            _manualAddedOrUpdated[overrideKey] = CloneItem(sel);
        }

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();
        UpdateCrossCheckValidation();
        SetStatus("success", $"Linked selected shape to '{sel.Placeholder}'.");
    }

    private void InsertMissingOnCardButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument || _activeMissingField == null) return;

        if (!CorelDrawDockerBridge.CreateMissingFieldOnActivePage(
                _activeMissingField,
                _currentSnapshot.Plan,
                out var createdItem,
                out var insertMsg) ||
            createdItem == null)
        {
            SetStatus("error", insertMsg);
            return;
        }

        var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{createdItem.ShapeStaticId}:{createdItem.InlineLineStart}";
        _currentSnapshot.Plan.AllItems.Add(createdItem);
        _manualAddedOrUpdated[overrideKey] = CloneItem(createdItem);

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();
        UpdateCrossCheckValidation();
        SetStatus("success", insertMsg);
    }

    private void SkipMissingFieldButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || _activeMissingField == null) return;

        var skippedTag = _activeMissingField.CanonicalTag;
        _activeMissingField.IsChecked = false;
        _activeMissingField = null;
        BindProPanelChecklist();

        IdCardTemplateAnalyzer.ApplyTargetFieldGuidance(_currentSnapshot.Plan, _currentSnapshot.AnalysisInput, _proPanelFields);
        ApplyManualEditsToPlan(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();
        UpdateCrossCheckValidation();
        SetStatus("normal", $"Marked '{skippedTag}' as Not Needed for this card.");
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
    {
        if (Step2MappingPanel.Visibility == Visibility.Visible)
        {
            RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: true);
        }
        else
        {
            OnDockerLoaded();
        }
    }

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

        // If working in ProPanel target mode and only a generic custom placeholder was inferred, suggest the first missing tag
        if (_useProPanelTargetMode)
        {
            var currentCross = ProPanelSchemaHelper.EvaluateCrossCheck(_proPanelFields, _currentSnapshot.Plan);
            if (currentCross.MissingFields.Count > 0)
            {
                foreach (var sel in selectedItems)
                {
                    if (sel.Role == IdCardItemRole.DynamicValue &&
                        string.Equals(sel.Placeholder, "@CustomField", StringComparison.OrdinalIgnoreCase))
                    {
                        var firstTextMissing = currentCross.MissingFields.FirstOrDefault(m =>
                            !string.Equals(m.CanonicalKey, "photo", StringComparison.OrdinalIgnoreCase));
                        if (firstTextMissing != null)
                        {
                            sel.Key = firstTextMissing.CanonicalKey;
                            sel.Placeholder = firstTextMissing.CanonicalTag;
                            sel.Label = firstTextMissing.FieldName;
                            sel.ValueType = firstTextMissing.ValueType;
                        }
                    }
                }
            }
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
        UpdateCrossCheckValidation();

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
        UpdateCrossCheckValidation();
        if (!_useProPanelTargetMode)
        {
            SetStatus("success", $"Updated '{item.Placeholder}' ({item.RoleBadge}).");
        }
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

        RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open an ID Card document on the active page before generating.");
            return false;
        }

        if (_useProPanelTargetMode)
        {
            var cross = ProPanelSchemaHelper.EvaluateCrossCheck(_proPanelFields, _currentSnapshot.Plan);
            if (!cross.IsAllMatched)
            {
                _activeMissingField = cross.MissingFields[0];
                UpdateCrossCheckValidation();
                var missingTags = string.Join(", ", cross.MissingFields.Select(m => m.CanonicalTag));
                SetStatus("error", $"Cross-check blocked: resolve missing field(s) {missingTags} first.");
                MessageBox.Show(
                    $"All checked client fields must be present on the card before generating:\n\nMissing: {missingTags}\n\nUse the Cross-Check panel to:\n• Select object in CorelDRAW -> click 'Link Selection'\n• Click '+ Add on Card' to insert it manually\n• Or click 'Not Needed' to remove it.",
                    "CorelMate IDCard Cross-Check",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }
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
                CancellationToken.None,
                _useProPanelTargetMode ? _proPanelFields : null);

            if (aiResult.Success)
            {
                foreach (var item in _currentSnapshot.Plan.AllItems)
                {
                    var key = $"{_currentSnapshot.Plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}";
                    _manualAddedOrUpdated[key] = CloneItem(item);
                }

                UpdateDetectionSummary(_currentSnapshot.Plan);
                BindMappingRows();
                UpdateCrossCheckValidation();
                if (!_useProPanelTargetMode)
                {
                    SetStatus("success", aiResult.Message);
                }
            }
            else
            {
                UpdateCrossCheckValidation();
                SetStatus("warning", aiResult.Message);
            }
        }
        catch (Exception ex)
        {
            UpdateCrossCheckValidation();
            SetStatus("error", $"AI Decide failed: {ex.Message}");
        }
        finally
        {
            _isSendingApi = false;
            AiDecideButton.IsEnabled = true;
            UpdateCrossCheckValidation();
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

        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        }

        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open an ID Card design before sending to PrintFlow.");
            return;
        }

        var needsExport = _lastExportResult == null ||
                          !_lastExportResult.Success ||
                          string.IsNullOrEmpty(_lastExportResult.PdfPath) ||
                          !File.Exists(_lastExportResult.PdfPath) ||
                          (!string.IsNullOrEmpty(_lastExportResult.JsonPath) && !File.Exists(_lastExportResult.JsonPath));

        if (needsExport)
        {
            if (ExportPdfCheckBox.IsChecked != true)
            {
                SetStatus("warning", "Check 'PDF' under Outputs before sending to PrintFlow.");
                return;
            }
            if (!TryRunTemplateGeneration(out _)) return;
        }

        var export = _lastExportResult!;
        var jsonContent = !string.IsNullOrEmpty(export.JsonPath) && File.Exists(export.JsonPath)
            ? File.ReadAllText(export.JsonPath, Encoding.UTF8)
            : IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(_currentSnapshot.Plan);

        var req = new PrintFlowUploadRequest
        {
            EndpointUrl = endpointUrl,
            ApiKey = printFlowKey,
            AutoStartPrint = AutoStartPrintCheckBox.IsChecked == true,
            DocumentName = _currentSnapshot.BaseName,
            TemplatePdfPath = export.PdfPath,
            FieldsJsonPath = export.JsonPath,
            TemplateJsonContent = jsonContent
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
            UpdateCrossCheckValidation();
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

    private void ProPanelConfigChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        SaveProPanelConfigSetting(
            ProPanelEndpointTextBox.Text ?? string.Empty,
            ProPanelClientIdTextBox.Text ?? string.Empty,
            ProPanelApiKeyBox.Password ?? string.Empty);
    }

    private void LoadProPanelConfigSetting()
    {
        ProPanelEndpointTextBox.Text = ProPanelSchemaHelper.DefaultEndpointTemplate;
        var path = GetProPanelSettingPath();
        var map = ApiSecretStore.LoadConfigMap(path, "propanel", out var key, out var migrated);
        if (map.TryGetValue("url", out var url) && !string.IsNullOrWhiteSpace(url))
        {
            ProPanelEndpointTextBox.Text = url;
        }
        if (map.TryGetValue("client", out var client) && !string.IsNullOrWhiteSpace(client))
        {
            ProPanelClientIdTextBox.Text = client;
        }
        if (!string.IsNullOrEmpty(key))
        {
            ProPanelApiKeyBox.Password = key;
        }
        if (migrated)
        {
            SaveProPanelConfigSetting(ProPanelEndpointTextBox.Text, ProPanelClientIdTextBox.Text, key);
        }
    }

    private static void SaveProPanelConfigSetting(string url, string clientId, string key)
    {
        var cleanUrl = string.IsNullOrWhiteSpace(url) ? ProPanelSchemaHelper.DefaultEndpointTemplate : url.Trim();
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["url"] = cleanUrl,
            ["client"] = (clientId ?? string.Empty).Trim()
        };
        ApiSecretStore.SaveConfigMap(GetProPanelSettingPath(), "propanel", values, key);
    }

    private static string GetProPanelSettingPath()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorelMate", "propanel_config.txt");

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
