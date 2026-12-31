using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CorelMate.Core;

namespace CorelMate.UI;

internal sealed class IdCardMappingRowViewModel
{
    public IdCardFieldPlanItem Item { get; set; } = null!;
    public string Title => CleanFieldTitle(Item);
    public string RoleBadge => Item.Role == IdCardItemRole.PhotoFrame
        ? "Photo"
        : (string.IsNullOrWhiteSpace(Item.Alignment) ? "Text" : $"Text • {Capitalize(Item.Alignment)}");
    public string SubLine => Item.Role == IdCardItemRole.PhotoFrame
        ? $"{Item.WidthMm:0.#} × {Item.HeightMm:0.#} mm"
        : (!string.IsNullOrEmpty(Item.PrefixText) || !string.IsNullOrEmpty(Item.SuffixText)
            ? $"Keep \"{Item.PrefixText}\" + [{Item.PreviewLine}]" + (!string.IsNullOrEmpty(Item.SuffixText) ? $" + \"{Item.SuffixText}\"" : string.Empty) + $" • {(string.IsNullOrWhiteSpace(Item.Font) ? "Default" : Item.Font)} {Item.SizePt:0.#}pt"
            : $"{Item.PreviewLine} • {(string.IsNullOrWhiteSpace(Item.Font) ? "Default" : Item.Font)} {Item.SizePt:0.#}pt");
    public Brush BadgeBrush { get; set; } = Brushes.Gray;

    public static string CleanFieldTitle(IdCardFieldPlanItem item)
    {
        if (item.Role == IdCardItemRole.PhotoFrame) return "Photo";
        var name = !string.IsNullOrWhiteSpace(item.Placeholder)
            ? item.Placeholder.Trim().TrimStart('@', '#')
            : (!string.IsNullOrWhiteSpace(item.Label) ? item.Label.Trim() : item.ShapeName);
        return string.IsNullOrWhiteSpace(name) ? $"Field #{item.ShapeStaticId}" : name;
    }

    private static string Capitalize(string s)
    {
        var t = (s ?? string.Empty).Trim();
        return t.Length == 0 ? string.Empty : char.ToUpperInvariant(t[0]) + t.Substring(1).ToLowerInvariant();
    }
}

internal sealed class MergeFieldMappingRow : INotifyPropertyChanged
{
    private string _selectedColumn = IdCardDockerPanel.SkipColumnOption;

    public string StableKey { get; set; } = string.Empty;
    public string OverrideKey { get; set; } = string.Empty;
    public IdCardFieldPlanItem? Field { get; set; }
    public bool IsPhotoSlot { get; set; }
    public string FieldTitle { get; set; } = string.Empty;
    public string FieldSubHint { get; set; } = string.Empty;
    public bool HasColumns { get; set; }
    public IReadOnlyList<string> AvailableColumns { get; set; } = Array.Empty<string>();
    public Action<string, string>? SelectionChangedCallback { get; set; }

    public string SelectedColumn
    {
        get => _selectedColumn;
        set
        {
            // WPF TwoWay ComboBox bindings push null/empty when detaching/clearing rows; ignore so saved mappings stay intact.
            if (string.IsNullOrWhiteSpace(value)) return;
            if (string.Equals(_selectedColumn, value, StringComparison.Ordinal)) return;
            _selectedColumn = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedColumn)));
            var callbackKey = !string.IsNullOrWhiteSpace(StableKey) ? StableKey : OverrideKey;
            SelectionChangedCallback?.Invoke(callbackKey, _selectedColumn);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public partial class IdCardDockerPanel : UserControl
{
    internal const string SkipColumnOption = "(Skip)";
    private const string NoColumnsOption = "(Load Excel / CSV)";

    private enum TemplateDockTab
    {
        Fields,
        Merge
    }

    private IdCardDocumentSnapshot? _currentSnapshot;
    private string _activePageContextKey = string.Empty;
    private string _activeDesignKey = string.Empty;
    private readonly Dictionary<string, IdCardFieldPlanItem> _manualAddedOrUpdated =
        new(StringComparer.Ordinal);
    private readonly List<string> _loadedHeaders = new();
    private readonly List<string> _loadedKinds = new();
    private string _inspectedDataPath = string.Empty;
    private readonly Dictionary<string, string> _userColumnChoices =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly ObservableCollection<MergeFieldMappingRow> _mergeMappingRows = new();

    private bool _isSendingApi;
    private bool _suppressFieldEditorEvents;
    private bool _suppressShapeFocusOnBind;
    private bool _suppressConfigSave;
    private bool _suppressColumnChoiceEvents;
    private bool _isMergedDocumentActive;
    private string _lastMergedCdrPath = string.Empty;
    private TemplateDockTab _activeTab = TemplateDockTab.Fields;
    private CorelDrawDockerBridge.CapturedTextSubSelection? _lastTextSubSelection;

    public string Title => "Template";
    public string Caption => "Template";

    public IdCardDockerPanel(object? corelApp) : this()
    {
        CorelDrawDockerBridge.SetHostApplication(corelApp);
    }

    public IdCardDockerPanel()
    {
        InitializeComponent();
        MergeMappingsItemsControl.ItemsSource = _mergeMappingRows;
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        MergeOutputFolderTextBox.Text = OutputFolderTextBox.Text;

        MouseEnter += (_, _) =>
        {
            if (_isSendingApi || _activeTab != TemplateDockTab.Fields) return;
            var cap = CorelDrawDockerBridge.TryCaptureActiveTextSubSelection();
            if (cap != null)
            {
                _lastTextSubSelection = cap;
            }
        };

        Loaded += async (_, _) =>
        {
            RefreshDocumentState(preserveCustomFolder: false, forceResetOverrides: false);
            var ensured = await CorelMeetClient.EnsureRunningAsync();
            if (ensured.Ok) RefreshCorelMeetBadge();
        };
    }

    private void RefreshDocumentState(bool preserveCustomFolder, bool forceResetOverrides)
        => RefreshDocumentStateInternal(preserveCustomFolder, forceResetOverrides, triggerAsyncDataInspect: true);

    private void RefreshDocumentStateInternal(
        bool preserveCustomFolder,
        bool forceResetOverrides,
        bool triggerAsyncDataInspect)
    {
        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard();
        _isMergedDocumentActive = snapshot.HasActiveDocument && snapshot.IsMergedOutputDocument;

        if (_isMergedDocumentActive &&
            !forceResetOverrides &&
            _currentSnapshot != null &&
            _currentSnapshot.HasActiveDocument &&
            !_currentSnapshot.IsMergedOutputDocument)
        {
            // Keep existing template fields, Excel column mappings, and design config intact while user previews merged CDR output.
            DocSummaryText.Text = snapshot.StatusMessage;
            DocSummaryText.ToolTip = snapshot.StatusMessage;
            SetStatus("warning", "Merged output is open. Switch back to your template document to edit or run Print Merge.");
            SetMergeStatus("warning", "Merged output is open. Switch back to your template document before re-running Print Merge.");
            RefreshCorelMeetBadge();
            return;
        }

        var newDesignKey = snapshot.HasActiveDocument
            ? TemplateDesignConfigStore.BuildDesignKey(
                snapshot.DocumentFullPath,
                snapshot.DocumentName,
                snapshot.PageWidthMm,
                snapshot.PageHeightMm)
            : string.Empty;
        var newContextKey = snapshot.HasActiveDocument
            ? $"{newDesignKey}|{snapshot.ActivePageIndex}"
            : string.Empty;

        var contextChanged = !string.Equals(_activePageContextKey, newContextKey, StringComparison.Ordinal);
        string? savedDataPathToLoad = null;

        if (forceResetOverrides || contextChanged)
        {
            _manualAddedOrUpdated.Clear();
            _userColumnChoices.Clear();
            _activeDesignKey = newDesignKey;
            _activePageContextKey = newContextKey;

            if (snapshot.HasActiveDocument && !_isMergedDocumentActive)
            {
                savedDataPathToLoad = LoadDesignConfigIntoMemory(newDesignKey, snapshot.ActivePageIndex);
            }
        }

        _currentSnapshot = snapshot;
        DocSummaryText.Text = snapshot.StatusMessage;
        DocSummaryText.ToolTip = snapshot.StatusMessage;

        if (snapshot.HasActiveDocument)
        {
            ApplyManualEditsToPlan(snapshot.Plan, snapshot.AnalysisInput);

            if (!preserveCustomFolder || string.IsNullOrWhiteSpace(OutputFolderTextBox.Text))
            {
                if (string.IsNullOrWhiteSpace(OutputFolderTextBox.Text) || !preserveCustomFolder)
                {
                    OutputFolderTextBox.Text = snapshot.DefaultOutputDir;
                }
                if (string.IsNullOrWhiteSpace(MergeOutputFolderTextBox.Text) || !preserveCustomFolder)
                {
                    MergeOutputFolderTextBox.Text = snapshot.DefaultOutputDir;
                }
            }

            UpdateDetectionSummary(snapshot.Plan);
            BindMappingRows();
            SyncMergeMappingRows(preserveUserChoices: true);
            UpdateActionButtonsState();
            UpdateMergeTemplateSummary(snapshot.Plan);

            if (triggerAsyncDataInspect &&
                !string.IsNullOrWhiteSpace(savedDataPathToLoad) &&
                File.Exists(savedDataPathToLoad) &&
                !string.Equals(_inspectedDataPath, savedDataPathToLoad, StringComparison.OrdinalIgnoreCase))
            {
                _ = InspectAndLoadDataHeadersAsync(savedDataPathToLoad!, preserveUserChoices: true);
            }

            if (_isMergedDocumentActive)
            {
                SetStatus("warning", "Merged output is open. Switch to your template document to edit or merge.");
                SetMergeStatus("warning", "Merged output is open. Switch to your template document before running Print Merge.");
            }
            else
            {
                var fieldCount = snapshot.Plan.DynamicFields.Count + (snapshot.Plan.PhotoSlot.Found ? 1 : 0);
                SetStatus(
                    fieldCount > 0 ? "success" : "warning",
                    fieldCount > 0
                        ? $"{fieldCount} template field(s) ready on Page #{snapshot.Plan.PageIndex}."
                        : "No fields detected. Select shapes in CorelDRAW and click + Add.");
            }
        }
        else
        {
            DetectionBannerText.Text = "No active CorelDRAW document";
            DetectionBannerText.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            PhotoSummaryText.Text = "Photo: —";
            FieldsHeaderText.Text = "Fields (0)";
            FieldsListBox.ItemsSource = null;
            ClearMergeMappingRows();
            UpdateMergeMappingEmptyVisibility();
            UpdateActionButtonsState();
            ClearSelectionEditor();
            UpdateMergeTemplateSummary(null);
            SetStatus("warning", snapshot.StatusMessage);
        }

        RefreshCorelMeetBadge();
    }

    private void UpdateActionButtonsState()
    {
        var hasDoc = _currentSnapshot?.HasActiveDocument == true;
        var canAct = hasDoc && !_isSendingApi;
        ExportButton.IsEnabled = canAct;
        AddSelectedButton.IsEnabled = canAct;
        RemoveFieldButton.IsEnabled = canAct && FieldsListBox.SelectedItem is IdCardMappingRowViewModel;
        RunPrintMergeButton.IsEnabled = canAct;
        AutoMatchColumnsButton.IsEnabled = canAct && _loadedHeaders.Count > 0;
        CorelMeetConnectButton.IsEnabled = !_isSendingApi;
    }

    private void ApplyManualEditsToPlan(IdCardTemplatePlan plan, IdCardPageAnalysisInput? analysisInput = null)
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

            if (existing == null && !string.IsNullOrWhiteSpace(ov.OriginalText))
            {
                // Fallback if CorelDRAW reassigned StaticIDs when reopening/saving a file
                existing = plan.AllItems.FirstOrDefault(i =>
                    i.InlineLineStart == ov.InlineLineStart &&
                    string.Equals((i.OriginalText ?? string.Empty).Trim(), ov.OriginalText.Trim(), StringComparison.Ordinal));
            }

            if (existing != null)
            {
                existing.Role = ov.Role;
                existing.Key = ov.Key;
                existing.Placeholder = ov.Placeholder;
                existing.Label = ov.Label;
                existing.ValueType = ov.ValueType;
                existing.PairingMode = ov.PairingMode;
                existing.IsInlineKeyValuePart = ov.IsInlineKeyValuePart;
                existing.PrefixText = ov.PrefixText;
                existing.SuffixText = ov.SuffixText;
                if (!string.IsNullOrWhiteSpace(ov.PrefixFont)) existing.PrefixFont = ov.PrefixFont;
                if (ov.PrefixSizePt > 1.0) existing.PrefixSizePt = ov.PrefixSizePt;
                if (!string.IsNullOrWhiteSpace(ov.SuffixFont)) existing.SuffixFont = ov.SuffixFont;
                if (ov.SuffixSizePt > 1.0) existing.SuffixSizePt = ov.SuffixSizePt;
                if (!string.IsNullOrWhiteSpace(ov.SampleValue))
                {
                    existing.SampleValue = ov.SampleValue;
                }
                if (!string.IsNullOrWhiteSpace(ov.Alignment))
                {
                    existing.Alignment = ov.Alignment;
                }
                changed = true;
            }
            else if (ov.Role == IdCardItemRole.PhotoFrame &&
                     analysisInput?.GraphicShapes?.Any(g => g.StaticId == ov.ShapeStaticId) == true)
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
        DetectionBannerText.Text = plan.IsIdCardDetected
            ? $"✓ Page #{plan.PageIndex} ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.Orientation})"
            : $"Page #{plan.PageIndex} ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.Orientation})";
        DetectionBannerText.Foreground = plan.IsIdCardDetected
            ? (Brush)FindResource("CorelDockerSuccessFg")
            : (Brush)FindResource("CorelDockerTextPrimary");

        var fontsPreview = plan.FontsUsed.Count > 0
            ? $"Fonts: {string.Join(", ", plan.FontsUsed.Take(2))}{(plan.FontsUsed.Count > 2 ? ", …" : string.Empty)}"
            : "Fonts: 0";
        var photoInfo = plan.PhotoSlot.Found
            ? $"Photo: {plan.PhotoSlot.WidthMm:0.#}×{plan.PhotoSlot.HeightMm:0.#}mm"
            : "Photo: None";
        PhotoSummaryText.Text = $"{photoInfo} • {fontsPreview}";
    }

    private void BindMappingRows(int? reselectShapeId = null, int? reselectInlineLineStart = null)
    {
        if (_currentSnapshot == null)
        {
            FieldsListBox.ItemsSource = null;
            return;
        }

        var accentBrush = (Brush)FindResource("CorelDockerAccentBg");
        var successBrush = (Brush)FindResource("CorelDockerSuccessFg");

        var activeItems = _currentSnapshot.Plan.AllItems
            .Where(i => i.Role == IdCardItemRole.DynamicValue || i.Role == IdCardItemRole.PhotoFrame)
            .ToList();

        var rows = new List<IdCardMappingRowViewModel>(activeItems.Count);
        foreach (var item in activeItems)
        {
            rows.Add(new IdCardMappingRowViewModel
            {
                Item = item,
                BadgeBrush = item.Role == IdCardItemRole.PhotoFrame ? successBrush : accentBrush
            });
        }

        _suppressShapeFocusOnBind = true;
        try
        {
            FieldsListBox.ItemsSource = rows;
            FieldsHeaderText.Text = $"Fields ({rows.Count})";

            if (reselectShapeId.HasValue)
            {
                var match = rows.FirstOrDefault(r =>
                    r.Item.ShapeStaticId == reselectShapeId.Value &&
                    (!reselectInlineLineStart.HasValue || r.Item.InlineLineStart == reselectInlineLineStart.Value))
                    ?? rows.FirstOrDefault(r => r.Item.ShapeStaticId == reselectShapeId.Value);
                if (match != null)
                {
                    FieldsListBox.SelectedItem = match;
                }
            }
        }
        finally
        {
            _suppressShapeFocusOnBind = false;
        }

        if (FieldsListBox.SelectedItem == null)
        {
            ClearSelectionEditor();
        }
        UpdateActionButtonsState();
    }

    private void ClearSelectionEditor()
    {
        _suppressFieldEditorEvents = true;
        try
        {
            FieldNameTextBox.Text = string.Empty;
            FieldNameTextBox.IsEnabled = false;
            FieldPrefixTextBox.Text = string.Empty;
            FieldPrefixTextBox.IsEnabled = false;
            FieldSuffixTextBox.Text = string.Empty;
            FieldSuffixTextBox.IsEnabled = false;
            ItemTypeComboBox.SelectedIndex = -1;
            ItemTypeComboBox.IsEnabled = false;
            ItemAlignComboBox.SelectedIndex = -1;
            ItemAlignComboBox.IsEnabled = false;
            UpdateMappingButton.IsEnabled = false;
            RemoveFieldButton.IsEnabled = false;
        }
        finally
        {
            _suppressFieldEditorEvents = false;
        }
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
        => RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);

    private void AddSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a CorelDRAW page first.");
            return;
        }

        var selectedItems = CorelDrawDockerBridge.ReadSelectedShapesForIdCard(out var msg, _lastTextSubSelection);
        if (selectedItems.Count == 0)
        {
            SetStatus("warning", msg);
            return;
        }

        var addedCount = 0;
        var updatedCount = 0;
        foreach (var sel in selectedItems)
        {
            var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{sel.ShapeStaticId}:{sel.InlineLineStart}";
            var existing = _currentSnapshot.Plan.AllItems.FirstOrDefault(i =>
                i.ShapeStaticId == sel.ShapeStaticId &&
                i.InlineLineStart == sel.InlineLineStart);

            if (existing != null)
            {
                if (sel.IsInlineKeyValuePart)
                {
                    existing.Role = IdCardItemRole.DynamicValue;
                    existing.IsInlineKeyValuePart = true;
                    existing.PrefixText = sel.PrefixText;
                    existing.SuffixText = sel.SuffixText;
                    existing.SampleValue = sel.SampleValue;
                    existing.PairingMode = sel.PairingMode;
                    existing.Label = sel.Label;
                    existing.Placeholder = sel.Placeholder;
                    existing.Key = sel.Key;
                    existing.ValueType = sel.ValueType;
                    existing.XMm = sel.XMm;
                    existing.YMm = sel.YMm;
                    existing.WidthMm = sel.WidthMm;
                    existing.HeightMm = sel.HeightMm;
                    EnsureUniqueManualKey(_currentSnapshot.Plan, existing);
                    updatedCount++;
                }
                else if (existing.Role == IdCardItemRole.StaticKept)
                {
                    existing.Role = sel.Role != IdCardItemRole.StaticKept ? sel.Role : IdCardItemRole.DynamicValue;
                    if (string.IsNullOrWhiteSpace(existing.Placeholder) ||
                        string.Equals(existing.Placeholder, "@Field", StringComparison.OrdinalIgnoreCase))
                    {
                        existing.Placeholder = sel.Placeholder;
                        existing.Key = sel.Key;
                        EnsureUniqueManualKey(_currentSnapshot.Plan, existing);
                    }
                    updatedCount++;
                }
                else if (string.IsNullOrWhiteSpace(existing.PrefixText) && string.IsNullOrWhiteSpace(existing.SuffixText) &&
                         (!string.IsNullOrEmpty(sel.PrefixText) || !string.IsNullOrEmpty(sel.SuffixText)))
                {
                    // Preserve user intent when narrowing an existing auto-detected field with partial selection
                    existing.IsInlineKeyValuePart = sel.IsInlineKeyValuePart;
                    existing.PrefixText = sel.PrefixText;
                    existing.SuffixText = sel.SuffixText;
                    existing.SampleValue = sel.SampleValue;
                    existing.XMm = sel.XMm;
                    existing.WidthMm = sel.WidthMm;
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
        BindMappingRows(reselectShapeId: selectedItems[0].ShapeStaticId, reselectInlineLineStart: selectedItems[0].InlineLineStart);
        SyncMergeMappingRows(preserveUserChoices: true);
        UpdateMergeTemplateSummary(_currentSnapshot.Plan);
        SaveDesignConfigForCurrentContext();

        FieldNameTextBox.Focus();
        FieldNameTextBox.SelectAll();

        var firstFixNote = (!string.IsNullOrEmpty(selectedItems[0].PrefixText) || !string.IsNullOrEmpty(selectedItems[0].SuffixText))
            ? $" (Kept '{selectedItems[0].PrefixText}' + [{selectedItems[0].SampleValue}] + '{selectedItems[0].SuffixText}')"
            : string.Empty;
        SetStatus("success", $"Added {addedCount + updatedCount} field(s){firstFixNote}.");
    }

    private void RemoveFieldButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSnapshot == null || FieldsListBox.SelectedItem is not IdCardMappingRowViewModel vm)
        {
            SetStatus("warning", "Select a field from the list to remove.");
            return;
        }

        var item = vm.Item;
        var cleanTitle = IdCardMappingRowViewModel.CleanFieldTitle(item);
        var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}";

        item.Role = IdCardItemRole.StaticKept;
        item.PairingMode = "manual_removed";
        _manualAddedOrUpdated[overrideKey] = CloneItem(item);

        var stableKey = IdCardTemplateAnalyzer.GetStableColumnKey(item);
        if (!string.IsNullOrWhiteSpace(stableKey)) _userColumnChoices.Remove(stableKey);
        if (!string.IsNullOrWhiteSpace(item.Id)) _userColumnChoices.Remove(item.Id);
        if (!string.IsNullOrWhiteSpace(item.Placeholder)) _userColumnChoices.Remove(item.Placeholder);

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();
        SyncMergeMappingRows(preserveUserChoices: true);
        UpdateMergeTemplateSummary(_currentSnapshot.Plan);
        SaveDesignConfigForCurrentContext();

        SetStatus("success", $"Removed '{cleanTitle}' from template fields.");
    }

    private void FieldsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FieldsListBox.SelectedItem is IdCardMappingRowViewModel vm)
        {
            var item = vm.Item;
            _suppressFieldEditorEvents = true;
            try
            {
                FieldNameTextBox.Text = IdCardMappingRowViewModel.CleanFieldTitle(item);
                FieldNameTextBox.IsEnabled = item.Role != IdCardItemRole.PhotoFrame;
                FieldPrefixTextBox.Text = item.PrefixText ?? string.Empty;
                FieldPrefixTextBox.IsEnabled = item.Role != IdCardItemRole.PhotoFrame;
                FieldSuffixTextBox.Text = item.SuffixText ?? string.Empty;
                FieldSuffixTextBox.IsEnabled = item.Role != IdCardItemRole.PhotoFrame;

                ItemTypeComboBox.IsEnabled = !item.IsInlineKeyValuePart;
                var typeTag = item.Role == IdCardItemRole.PhotoFrame ? "PhotoFrame" : "DynamicValue";
                for (var i = 0; i < ItemTypeComboBox.Items.Count; i++)
                {
                    if (ItemTypeComboBox.Items[i] is ComboBoxItem cbi &&
                        string.Equals(cbi.Tag?.ToString(), typeTag, StringComparison.Ordinal))
                    {
                        ItemTypeComboBox.SelectedIndex = i;
                        break;
                    }
                }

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
                RemoveFieldButton.IsEnabled = !_isSendingApi;
            }
            finally
            {
                _suppressFieldEditorEvents = false;
            }

            if (!_suppressShapeFocusOnBind)
            {
                CorelDrawDockerBridge.SelectShapeOnActivePage(item.ShapeStaticId, item.PrefixText, item.SampleValue);
            }
        }
        else
        {
            ClearSelectionEditor();
        }
    }

    private void ItemEditorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _suppressFieldEditorEvents) return;
        ApplySelectedFieldEdits(syncNameText: false);
    }

    private void UpdateMappingButton_Click(object sender, RoutedEventArgs e)
        => ApplySelectedFieldEdits(syncNameText: true);

    private void FieldNameTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && UpdateMappingButton.IsEnabled)
        {
            ApplySelectedFieldEdits(syncNameText: true);
            e.Handled = true;
        }
    }

    private void ApplySelectedFieldEdits(bool syncNameText)
    {
        if (_currentSnapshot == null || FieldsListBox.SelectedItem is not IdCardMappingRowViewModel vm) return;

        var item = vm.Item;
        if (ItemTypeComboBox.SelectedItem is ComboBoxItem tbi &&
            Enum.TryParse<IdCardItemRole>(tbi.Tag?.ToString(), out var chosenRole))
        {
            item.Role = chosenRole;
            if (chosenRole == IdCardItemRole.PhotoFrame)
            {
                item.Placeholder = "@Photo";
                item.Key = "photo";
                item.Label = "Photo";
            }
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

        if (syncNameText && item.Role == IdCardItemRole.DynamicValue)
        {
            var rawPrefix = FieldPrefixTextBox.Text ?? string.Empty;
            var rawSuffix = FieldSuffixTextBox.Text ?? string.Empty;
            var rawOrig = !string.IsNullOrEmpty(item.OriginalText) ? item.OriginalText : (item.PrefixText + item.SampleValue + item.SuffixText);
            if (!string.IsNullOrEmpty(rawPrefix) || !string.IsNullOrEmpty(rawSuffix))
            {
                item.PrefixText = rawPrefix;
                item.SuffixText = rawSuffix;
                item.IsInlineKeyValuePart = true;
                item.PairingMode = "inline_key_value";

                var working = (rawOrig ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
                var linesOrig = working.TrimEnd('\n').Split('\n');
                var lineStr = item.InlineLineStart >= 0 && item.InlineLineStart < linesOrig.Length
                    ? linesOrig[item.InlineLineStart]
                    : working;

                var trimmedPrefix = rawPrefix.TrimEnd();
                if (!string.IsNullOrEmpty(rawPrefix) && lineStr.StartsWith(rawPrefix, StringComparison.Ordinal))
                {
                    lineStr = lineStr.Substring(rawPrefix.Length);
                }
                else if (!string.IsNullOrEmpty(trimmedPrefix) && lineStr.StartsWith(trimmedPrefix, StringComparison.Ordinal))
                {
                    lineStr = lineStr.Substring(trimmedPrefix.Length);
                }

                var trimmedSuffix = rawSuffix.TrimStart();
                if (!string.IsNullOrEmpty(rawSuffix) && lineStr.EndsWith(rawSuffix, StringComparison.Ordinal))
                {
                    lineStr = lineStr.Substring(0, lineStr.Length - rawSuffix.Length);
                }
                else if (!string.IsNullOrEmpty(trimmedSuffix) && lineStr.EndsWith(trimmedSuffix, StringComparison.Ordinal))
                {
                    lineStr = lineStr.Substring(0, lineStr.Length - trimmedSuffix.Length);
                }

                if (!string.IsNullOrWhiteSpace(lineStr))
                {
                    item.SampleValue = lineStr.Trim();
                }
            }
            else if (!string.IsNullOrEmpty(item.PrefixText) || !string.IsNullOrEmpty(item.SuffixText))
            {
                item.PrefixText = string.Empty;
                item.SuffixText = string.Empty;
                item.IsInlineKeyValuePart = false;
                if (!string.IsNullOrEmpty(item.OriginalText))
                {
                    item.SampleValue = item.OriginalText.Trim();
                }
            }

            var rawName = (FieldNameTextBox.Text ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(rawName))
            {
                var normalizedTag = IdCardTemplateAnalyzer.FormatTagToken(rawName);
                var stripped = normalizedTag.TrimStart('@');
                item.Placeholder = normalizedTag;
                item.Key = Regex.Replace(stripped, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
                if (string.IsNullOrEmpty(item.PrefixText) && string.IsNullOrEmpty(item.SuffixText))
                {
                    item.Label = stripped;
                }
                FieldNameTextBox.Text = stripped;

                // Clear stale user column choice for this renamed field so Auto-Match picks the new name if available
                var stableKey = IdCardTemplateAnalyzer.GetStableColumnKey(item);
                if (!string.IsNullOrWhiteSpace(stableKey)) _userColumnChoices.Remove(stableKey);
                if (!string.IsNullOrWhiteSpace(item.Id)) _userColumnChoices.Remove(item.Id);
            }
        }

        var overrideKey = $"{_currentSnapshot.Plan.PageIndex}:{item.ShapeStaticId}:{item.InlineLineStart}";
        _manualAddedOrUpdated[overrideKey] = CloneItem(item);

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows(reselectShapeId: item.ShapeStaticId, reselectInlineLineStart: item.InlineLineStart);
        SyncMergeMappingRows(preserveUserChoices: true);
        UpdateMergeTemplateSummary(_currentSnapshot.Plan);
        SaveDesignConfigForCurrentContext();

        SetStatus("success", $"Updated '{IdCardMappingRowViewModel.CleanFieldTitle(item)}' ({item.Alignment}).");
    }

    private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select template export folder",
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
            SaveDesignConfigForCurrentContext();
        }
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentState(preserveCustomFolder: true, forceResetOverrides: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a CorelDRAW page first.");
            return;
        }

        var exportPdf = ExportPdfCheckBox.IsChecked == true;
        var exportJson = ExportJsonCheckBox.IsChecked == true;
        if (!exportPdf && !exportJson)
        {
            SetStatus("warning", "Select PDF and/or JSON.");
            return;
        }

        var stripInPdf = StripDynamicPdfCheckBox.IsChecked == true;
        var result = CorelDrawDockerBridge.GenerateIdCardTemplate(
            _currentSnapshot,
            OutputFolderTextBox.Text ?? string.Empty,
            exportPdf,
            exportJson,
            stripInPdf,
            useMappingTagsInPdf: false);

        if (result.Success)
        {
            var detail = $"PDF: {result.PdfPath}\nJSON: {result.JsonPath}";
            SetStatus("success", result.Message, detail);
            return;
        }

        SetStatus("error", result.Message);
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
        PrefixText = src.PrefixText,
        PrefixFont = src.PrefixFont,
        PrefixSizePt = src.PrefixSizePt,
        SuffixText = src.SuffixText,
        SuffixFont = src.SuffixFont,
        SuffixSizePt = src.SuffixSizePt,
        InlineLineStart = src.InlineLineStart,
        InlineLineCount = src.InlineLineCount,
        XMm = src.XMm,
        YMm = src.YMm,
        WidthMm = src.WidthMm,
        HeightMm = src.HeightMm,
        AnchorXMm = src.AnchorXMm,
        BaselineYMm = src.BaselineYMm,
        Alignment = src.Alignment,
        Font = src.Font,
        SizePt = src.SizePt,
        Bold = src.Bold,
        Italic = src.Italic,
        ColorHex = src.ColorHex,
        OutlineWidthMm = src.OutlineWidthMm,
        OutlineColorHex = src.OutlineColorHex,
        OutlineBehindFill = src.OutlineBehindFill,
        OutlineScaleWithObject = src.OutlineScaleWithObject
    };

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
        var nextTab = ReferenceEquals(sender, MergeTabButton)
            ? TemplateDockTab.Merge
            : TemplateDockTab.Fields;
        ApplyActiveTabVisual(nextTab);

        if (nextTab == TemplateDockTab.Merge)
        {
            RefreshCorelMeetBadge();
            UpdateMergeTemplateSummary(_currentSnapshot?.Plan);
            SyncMergeMappingRows(preserveUserChoices: true);
        }
    }

    private void ApplyActiveTabVisual(TemplateDockTab tab)
    {
        _activeTab = tab;
        FieldsTabPanel.Visibility = tab == TemplateDockTab.Fields ? Visibility.Visible : Visibility.Collapsed;
        MergeTabPanel.Visibility = tab == TemplateDockTab.Merge ? Visibility.Visible : Visibility.Collapsed;

        var activeStyle = (Style)FindResource("DockerTabActiveStyle");
        var inactiveStyle = (Style)FindResource("DockerTabInactiveStyle");
        FieldsTabButton.Style = tab == TemplateDockTab.Fields ? activeStyle : inactiveStyle;
        MergeTabButton.Style = tab == TemplateDockTab.Merge ? activeStyle : inactiveStyle;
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

    private void ClearMergeMappingRows()
    {
        foreach (var row in _mergeMappingRows)
        {
            row.SelectionChangedCallback = null;
        }
        _mergeMappingRows.Clear();
    }

    private void SyncMergeMappingRows(bool preserveUserChoices)
    {
        if (!IsLoaded) return;
        _suppressColumnChoiceEvents = true;
        try
        {
            var plan = _currentSnapshot?.Plan;
            if (plan == null || (plan.DynamicFields.Count == 0 && !plan.PhotoSlot.Found))
            {
                ClearMergeMappingRows();
                UpdateMergeMappingEmptyVisibility();
                UpdateActionButtonsState();
                return;
            }

            var hasHeaders = _loadedHeaders.Count > 0;
            var options = hasHeaders
                ? new List<string>(_loadedHeaders.Count + 1) { SkipColumnOption }
                : new List<string> { NoColumnsOption };
            if (hasHeaders) options.AddRange(_loadedHeaders);

            if (!preserveUserChoices) _userColumnChoices.Clear();

            ClearMergeMappingRows();

            foreach (var field in plan.DynamicFields)
            {
                var overrideKey = !string.IsNullOrWhiteSpace(field.Id) ? field.Id : field.Placeholder;
                var stableKey = IdCardTemplateAnalyzer.GetStableColumnKey(field);
                var chosen = NoColumnsOption;
                if (hasHeaders)
                {
                    if (preserveUserChoices &&
                        IdCardTemplateAnalyzer.TryResolveSavedColumnChoice(
                            field,
                            _userColumnChoices,
                            _loadedHeaders,
                            SkipColumnOption,
                            out var saved,
                            out var migratedFromLegacyKey))
                    {
                        chosen = saved;
                        if (migratedFromLegacyKey && !string.IsNullOrWhiteSpace(stableKey))
                        {
                            _userColumnChoices[stableKey] = chosen;
                        }
                    }
                    else
                    {
                        var matched = CorelMeetClient.ResolveBestMatchingColumn(field, _loadedHeaders);
                        chosen = string.IsNullOrWhiteSpace(matched) ? SkipColumnOption : matched;
                        if (!string.IsNullOrWhiteSpace(stableKey))
                        {
                            _userColumnChoices[stableKey] = chosen;
                        }
                    }
                }

                var previewSample = CompactPreview(!string.IsNullOrWhiteSpace(field.SampleValue) ? field.SampleValue : field.OriginalText, 20);
                var fontHint = string.IsNullOrWhiteSpace(field.Font) ? "Default" : field.Font;
                _mergeMappingRows.Add(new MergeFieldMappingRow
                {
                    StableKey = stableKey,
                    OverrideKey = overrideKey,
                    Field = field,
                    IsPhotoSlot = false,
                    FieldTitle = IdCardMappingRowViewModel.CleanFieldTitle(field),
                    FieldSubHint = string.IsNullOrWhiteSpace(previewSample) ? fontHint : $"{fontHint} • \"{previewSample}\"",
                    HasColumns = hasHeaders,
                    AvailableColumns = options,
                    SelectedColumn = chosen,
                    SelectionChangedCallback = OnRowColumnSelectionChanged
                });
            }

            if (plan.PhotoSlot.Found)
            {
                const string photoKey = "@Photo";
                var chosen = NoColumnsOption;
                if (hasHeaders)
                {
                    if (preserveUserChoices &&
                        _userColumnChoices.TryGetValue(photoKey, out var saved) &&
                        (string.Equals(saved, SkipColumnOption, StringComparison.Ordinal) ||
                         _loadedHeaders.Any(h => string.Equals(h, saved, StringComparison.Ordinal))))
                    {
                        chosen = saved;
                    }
                    else
                    {
                        var matched = CorelMeetClient.ResolveBestMatchingPhotoColumn(_loadedHeaders, _loadedKinds);
                        chosen = string.IsNullOrWhiteSpace(matched) ? SkipColumnOption : matched;
                        _userColumnChoices[photoKey] = chosen;
                    }
                }

                _mergeMappingRows.Add(new MergeFieldMappingRow
                {
                    StableKey = photoKey,
                    OverrideKey = photoKey,
                    IsPhotoSlot = true,
                    FieldTitle = "Photo",
                    FieldSubHint = $"{plan.PhotoSlot.WidthMm:0.#} × {plan.PhotoSlot.HeightMm:0.#} mm slot",
                    HasColumns = hasHeaders,
                    AvailableColumns = options,
                    SelectedColumn = chosen,
                    SelectionChangedCallback = OnRowColumnSelectionChanged
                });
            }

            UpdateMergeMappingEmptyVisibility();
            UpdateActionButtonsState();
        }
        finally
        {
            _suppressColumnChoiceEvents = false;
        }
    }

    private void OnRowColumnSelectionChanged(string storageKey, string selectedColumn)
    {
        if (_suppressColumnChoiceEvents || _suppressConfigSave) return;
        if (!string.IsNullOrWhiteSpace(storageKey) &&
            !string.Equals(selectedColumn, NoColumnsOption, StringComparison.Ordinal))
        {
            _userColumnChoices[storageKey] = selectedColumn;
            SaveDesignConfigForCurrentContext();
        }
    }

    private void UpdateMergeMappingEmptyVisibility()
    {
        if (!IsLoaded) return;
        if (_mergeMappingRows.Count == 0)
        {
            MergeMappingEmptyText.Text = "No template fields on this page. Add fields in the Fields tab first.";
            MergeMappingEmptyText.Visibility = Visibility.Visible;
        }
        else if (_loadedHeaders.Count == 0)
        {
            MergeMappingEmptyText.Text = "Select an Excel (.xlsx) or CSV file above to connect columns.";
            MergeMappingEmptyText.Visibility = Visibility.Visible;
        }
        else
        {
            MergeMappingEmptyText.Visibility = Visibility.Collapsed;
        }
    }

    private async System.Threading.Tasks.Task<bool> InspectAndLoadDataHeadersAsync(string dataPath, bool preserveUserChoices)
    {
        MergeDataSummaryText.Text = "Inspecting data...";
        MergeDataSummaryText.Foreground = (Brush)FindResource("CorelDockerTextSecondary");

        var inspect = await CorelMeetClient.InspectDataAsync(dataPath);
        RefreshCorelMeetBadge();

        if (!inspect.Ok)
        {
            _loadedHeaders.Clear();
            _loadedKinds.Clear();
            _inspectedDataPath = string.Empty;
            SyncMergeMappingRows(preserveUserChoices: true);
            MergeDataSummaryText.Text = string.IsNullOrWhiteSpace(inspect.Error) ? "Failed to inspect file." : inspect.Error;
            MergeDataSummaryText.Foreground = (Brush)FindResource("CorelDockerErrorFg");
            SetMergeStatus("error", MergeDataSummaryText.Text);
            return false;
        }

        _loadedHeaders.Clear();
        _loadedHeaders.AddRange(inspect.Headers);
        _loadedKinds.Clear();
        _loadedKinds.AddRange(inspect.Kinds);
        _inspectedDataPath = dataPath;

        SyncMergeMappingRows(preserveUserChoices: preserveUserChoices);

        MergeDataSummaryText.Text = $"✓ {inspect.RowCount} record(s) • {string.Join(", ", inspect.Headers)}";
        MergeDataSummaryText.Foreground = (Brush)FindResource("CorelDockerSuccessFg");

        var mappedCount = _mergeMappingRows.Count(r =>
            r.HasColumns &&
            !string.Equals(r.SelectedColumn, SkipColumnOption, StringComparison.Ordinal) &&
            !string.Equals(r.SelectedColumn, NoColumnsOption, StringComparison.Ordinal));
        SetMergeStatus("success", $"Loaded {inspect.RowCount} record(s). {mappedCount}/{_mergeMappingRows.Count} field(s) matched — adjust dropdowns below if needed.");
        return true;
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
            Title = "Select Excel or CSV Data File",
            Filter = "Data files (*.xlsx;*.csv)|*.xlsx;*.csv|Excel files (*.xlsx)|*.xlsx|CSV files (*.csv)|*.csv|All files (*.*)|*.*"
        };

        var current = (MergeDataPathTextBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(current))
        {
            var dir = Path.GetDirectoryName(current);
            if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir)) dialog.InitialDirectory = dir;
        }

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

        try
        {
            var sameFileSelected = string.Equals(_inspectedDataPath, dialog.FileName, StringComparison.OrdinalIgnoreCase);
            await InspectAndLoadDataHeadersAsync(dialog.FileName, preserveUserChoices: sameFileSelected);
            SaveDesignConfigForCurrentContext();
        }
        catch (Exception ex)
        {
            MergeDataSummaryText.Text = ex.Message;
            MergeDataSummaryText.Foreground = (Brush)FindResource("CorelDockerErrorFg");
        }
    }

    private async void AutoMatchColumnsButton_Click(object sender, RoutedEventArgs e)
    {
        var dataPath = (MergeDataPathTextBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(dataPath) && File.Exists(dataPath) &&
            !string.Equals(_inspectedDataPath, dataPath, StringComparison.OrdinalIgnoreCase))
        {
            await InspectAndLoadDataHeadersAsync(dataPath, preserveUserChoices: false);
            SaveDesignConfigForCurrentContext();
            return;
        }

        SyncMergeMappingRows(preserveUserChoices: false);
        SaveDesignConfigForCurrentContext();
        var mappedCount = _mergeMappingRows.Count(r =>
            r.HasColumns && !string.Equals(r.SelectedColumn, SkipColumnOption, StringComparison.Ordinal));
        SetMergeStatus("success", $"Auto-matched {mappedCount} of {_mergeMappingRows.Count} field(s).");
    }

    private void BrowseMergePhotosButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select folder containing photos",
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
            SaveDesignConfigForCurrentContext();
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
            SaveDesignConfigForCurrentContext();
        }
    }

    private void MergeOptionChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _suppressConfigSave) return;
        SaveDesignConfigForCurrentContext();
    }

    private async void RunPrintMergeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isSendingApi) return;

        RefreshDocumentStateInternal(preserveCustomFolder: true, forceResetOverrides: false, triggerAsyncDataInspect: false);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetMergeStatus("warning", "Open a template page in CorelDRAW first.");
            return;
        }
        if (_isMergedDocumentActive)
        {
            SetMergeStatus("warning", "Active document is a merged output file. Switch back to your template document first.");
            return;
        }

        var dataPath = (MergeDataPathTextBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(dataPath) || !File.Exists(dataPath))
        {
            SetMergeStatus("warning", "Select a valid Excel (.xlsx) or CSV data file first.");
            return;
        }

        if (!string.Equals(_inspectedDataPath, dataPath, StringComparison.OrdinalIgnoreCase) || _loadedHeaders.Count == 0)
        {
            if (!await InspectAndLoadDataHeadersAsync(dataPath, preserveUserChoices: true))
            {
                return;
            }
        }

        var outDir = (MergeOutputFolderTextBox.Text ?? string.Empty).Trim();
        var photosDir = (MergePhotosDirTextBox.Text ?? string.Empty).Trim();
        var scale = MergePhotoScaleComboBox.SelectedItem is ComboBoxItem sbi && sbi.Tag != null
            ? sbi.Tag.ToString()!
            : "fill";
        var textAlignOverride = MergeTextAlignComboBox.SelectedItem is ComboBoxItem abi && abi.Tag != null
            ? abi.Tag.ToString()!
            : string.Empty;
        var targetVersion = CorelDrawDockerBridge.DetectHostCdrMajorVersion();
        if (MergeCdrVersionComboBox.SelectedItem is ComboBoxItem vbi &&
            int.TryParse(vbi.Tag?.ToString(), out var chosenVer) &&
            chosenVer >= 19)
        {
            targetVersion = chosenVer;
        }

        _isSendingApi = true;
        UpdateActionButtonsState();
        var backgroundCdrPath = string.Empty;

        try
        {
            foreach (var row in _mergeMappingRows)
            {
                if (!string.IsNullOrWhiteSpace(row.StableKey) &&
                    row.HasColumns &&
                    !string.Equals(row.SelectedColumn, NoColumnsOption, StringComparison.Ordinal))
                {
                    _userColumnChoices[row.StableKey] = row.SelectedColumn;
                }
            }
            SaveDesignConfigForCurrentContext();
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
                EmptyBackground = true,
                TextAlignOverride = textAlignOverride,
                OutputCdrPath = outputCdrPath
            };

            foreach (var row in _mergeMappingRows)
            {
                if (string.IsNullOrWhiteSpace(row.OverrideKey) || !row.HasColumns) continue;
                var mappedCol = string.Equals(row.SelectedColumn, SkipColumnOption, StringComparison.Ordinal) ||
                                string.Equals(row.SelectedColumn, NoColumnsOption, StringComparison.Ordinal)
                    ? string.Empty
                    : row.SelectedColumn;
                mergeReq.FieldColumnOverrides[row.OverrideKey] = mappedCol;
            }

            if (AutoHindiFontMapCheckBox.IsChecked == true)
            {
                var mapped = await CorelMeetClient.TryPrepareHindiMappedInlineDataAsync(
                    _currentSnapshot.Plan,
                    dataPath,
                    mergeReq.FieldColumnOverrides);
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
            SetMergeStatus("normal", "Opening merged CDR & placing curved background...");
            if (CorelDrawDockerBridge.OpenMergedDocumentSafely(mergeResult.OutputCdrPath, backgroundCdrPath, pageIndex, out var openMsg))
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

    private static string CompactPreview(string? s, int maxLen)
    {
        var single = (s ?? string.Empty).Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Trim();
        return single.Length <= maxLen ? single : single.Substring(0, maxLen - 1) + "…";
    }

    private string? LoadDesignConfigIntoMemory(string designKey, int pageIndex)
    {
        if (string.IsNullOrWhiteSpace(designKey)) return null;
        var docCfg = TemplateDesignConfigStore.Load(designKey);
        if (docCfg == null) return null;

        var pageKey = Math.Max(1, pageIndex).ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (!docCfg.Pages.TryGetValue(pageKey, out var pageCfg) || pageCfg == null)
        {
            // Fallback to page 1 config if matching page isn't saved yet
            if (!docCfg.Pages.TryGetValue("1", out pageCfg) || pageCfg == null) return null;
        }

        _suppressConfigSave = true;
        try
        {
            foreach (var ov in pageCfg.FieldOverrides)
            {
                var k = $"{pageIndex}:{ov.ShapeStaticId}:{ov.InlineLineStart}";
                _manualAddedOrUpdated[k] = new IdCardFieldPlanItem
                {
                    PageIndex = pageIndex,
                    ShapeStaticId = ov.ShapeStaticId,
                    ShapeName = ov.ShapeNameHint ?? string.Empty,
                    Role = (IdCardItemRole)ov.Role,
                    Key = ov.Key ?? string.Empty,
                    Placeholder = ov.Placeholder ?? string.Empty,
                    Label = ov.Label ?? string.Empty,
                    ValueType = string.IsNullOrWhiteSpace(ov.ValueType) ? "text" : ov.ValueType,
                    PairingMode = string.IsNullOrWhiteSpace(ov.PairingMode) ? "manual_selection" : ov.PairingMode,
                    IsInlineKeyValuePart = ov.IsInlineKeyValuePart,
                    PrefixText = ov.PrefixText ?? string.Empty,
                    PrefixFont = ov.PrefixFont ?? string.Empty,
                    PrefixSizePt = ov.PrefixSizePt,
                    SuffixText = ov.SuffixText ?? string.Empty,
                    SuffixFont = ov.SuffixFont ?? string.Empty,
                    SuffixSizePt = ov.SuffixSizePt,
                    SampleValue = ov.SampleValue ?? string.Empty,
                    OriginalText = ov.OriginalTextHint ?? string.Empty,
                    InlineLineStart = ov.InlineLineStart,
                    InlineLineCount = 1,
                    Alignment = string.IsNullOrWhiteSpace(ov.Alignment) ? "left" : ov.Alignment,
                    Font = ov.Font ?? string.Empty,
                    SizePt = ov.SizePt,
                    ColorHex = string.IsNullOrWhiteSpace(ov.ColorHex) ? "#000000" : ov.ColorHex,
                    XMm = ov.XMm,
                    YMm = ov.YMm,
                    WidthMm = ov.WidthMm,
                    HeightMm = ov.HeightMm
                };
            }

            _userColumnChoices.Clear();
            if (pageCfg.ColumnMappings != null)
            {
                foreach (var kv in pageCfg.ColumnMappings)
                {
                    _userColumnChoices[kv.Key] = kv.Value;
                }
            }

            if (!string.IsNullOrWhiteSpace(pageCfg.DataPath))
            {
                MergeDataPathTextBox.Text = pageCfg.DataPath;
            }
            if (!string.IsNullOrWhiteSpace(pageCfg.PhotosDir))
            {
                MergePhotosDirTextBox.Text = pageCfg.PhotosDir;
            }
            if (!string.IsNullOrWhiteSpace(pageCfg.ExportOutputFolder))
            {
                OutputFolderTextBox.Text = pageCfg.ExportOutputFolder;
            }
            if (!string.IsNullOrWhiteSpace(pageCfg.MergeOutputFolder))
            {
                MergeOutputFolderTextBox.Text = pageCfg.MergeOutputFolder;
            }
            SelectComboTag(MergePhotoScaleComboBox, pageCfg.PhotoScale);
            SelectComboTag(MergeCdrVersionComboBox, pageCfg.CdrVersion);
            SelectComboTag(MergeTextAlignComboBox, pageCfg.TextAlignOverride);
            if (pageCfg.AutoHindiFontMap.HasValue)
            {
                AutoHindiFontMapCheckBox.IsChecked = pageCfg.AutoHindiFontMap.Value;
            }

            return pageCfg.DataPath;
        }
        finally
        {
            _suppressConfigSave = false;
        }
    }

    private void SaveDesignConfigForCurrentContext()
    {
        if (_suppressConfigSave || _currentSnapshot == null || !_currentSnapshot.HasActiveDocument || string.IsNullOrWhiteSpace(_activeDesignKey))
        {
            return;
        }

        var docCfg = TemplateDesignConfigStore.Load(_activeDesignKey) ?? new SavedDesignConfig
        {
            DesignKey = _activeDesignKey,
            DocumentName = _currentSnapshot.DocumentName
        };

        var pageIdx = Math.Max(1, _currentSnapshot.Plan.PageIndex);
        var pageKey = pageIdx.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var prefix = $"{pageIdx}:";

        var savedOverrides = new List<SavedFieldOverride>();
        foreach (var kv in _manualAddedOrUpdated)
        {
            if (!kv.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var item = kv.Value;
            savedOverrides.Add(new SavedFieldOverride
            {
                ShapeStaticId = item.ShapeStaticId,
                InlineLineStart = item.InlineLineStart,
                OriginalTextHint = item.OriginalText ?? string.Empty,
                ShapeNameHint = item.ShapeName ?? string.Empty,
                Role = (int)item.Role,
                Key = item.Key ?? string.Empty,
                Placeholder = item.Placeholder ?? string.Empty,
                Label = item.Label ?? string.Empty,
                ValueType = item.ValueType ?? "text",
                PairingMode = item.PairingMode ?? "manual_selection",
                IsInlineKeyValuePart = item.IsInlineKeyValuePart,
                PrefixText = item.PrefixText ?? string.Empty,
                PrefixFont = item.PrefixFont ?? string.Empty,
                PrefixSizePt = item.PrefixSizePt,
                SuffixText = item.SuffixText ?? string.Empty,
                SuffixFont = item.SuffixFont ?? string.Empty,
                SuffixSizePt = item.SuffixSizePt,
                SampleValue = item.SampleValue ?? string.Empty,
                Alignment = item.Alignment ?? "left",
                Font = item.Font ?? string.Empty,
                SizePt = item.SizePt,
                ColorHex = item.ColorHex ?? "#000000",
                XMm = item.XMm,
                YMm = item.YMm,
                WidthMm = item.WidthMm,
                HeightMm = item.HeightMm
            });
        }

        var pageCfg = new SavedPageTemplateConfig
        {
            PageIndex = pageIdx,
            FieldOverrides = savedOverrides,
            ColumnMappings = new Dictionary<string, string>(_userColumnChoices, StringComparer.OrdinalIgnoreCase),
            DataPath = (MergeDataPathTextBox.Text ?? string.Empty).Trim(),
            PhotosDir = (MergePhotosDirTextBox.Text ?? string.Empty).Trim(),
            PhotoScale = GetSelectedComboTag(MergePhotoScaleComboBox, "fill"),
            CdrVersion = GetSelectedComboTag(MergeCdrVersionComboBox, "0"),
            TextAlignOverride = GetSelectedComboTag(MergeTextAlignComboBox, string.Empty),
            ExportOutputFolder = (OutputFolderTextBox.Text ?? string.Empty).Trim(),
            MergeOutputFolder = (MergeOutputFolderTextBox.Text ?? string.Empty).Trim(),
            AutoHindiFontMap = AutoHindiFontMapCheckBox.IsChecked == true
        };

        docCfg.DocumentName = _currentSnapshot.DocumentName;
        docCfg.Pages[pageKey] = pageCfg;
        TemplateDesignConfigStore.Save(docCfg);
    }

    private static string GetSelectedComboTag(ComboBox combo, string fallback)
        => combo.SelectedItem is ComboBoxItem cbi && cbi.Tag != null ? cbi.Tag.ToString() ?? fallback : fallback;

    private static void SelectComboTag(ComboBox combo, string? tag)
    {
        if (tag == null) return;
        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is ComboBoxItem cbi &&
                string.Equals(cbi.Tag?.ToString() ?? string.Empty, tag, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedIndex = i;
                return;
            }
        }
    }
}
