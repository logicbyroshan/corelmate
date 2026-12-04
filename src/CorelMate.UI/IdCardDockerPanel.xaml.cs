using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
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

    public string Title => "IDCard";
    public string Caption => "IDCard";

    public IdCardDockerPanel()
    {
        InitializeComponent();
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Loaded += (_, _) => RefreshDocumentState(preserveCustomFolder: false);
    }

    private void RefreshDocumentState(bool preserveCustomFolder)
    {
        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard();
        _currentSnapshot = snapshot;

        DocSummaryText.Text = snapshot.StatusMessage;
        DocSummaryText.ToolTip = snapshot.StatusMessage;

        if (snapshot.HasActiveDocument)
        {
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
                SetStatus("success", $"ID Card detected: {dynCount} dynamic field(s)" +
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

    private void UpdateDetectionSummary(IdCardTemplatePlan plan)
    {
        var successBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var warningBrush = (Brush)FindResource("CorelDockerWarningFg");

        if (plan.IsIdCardDetected)
        {
            DetectionBannerText.Text = $"✓ ID Card ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.Orientation})";
            DetectionBannerText.Foreground = successBrush;
        }
        else
        {
            DetectionBannerText.Text = $"⚠ Low ID Card confidence ({plan.DetectionConfidence}%)";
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
        => RefreshDocumentState(preserveCustomFolder: true);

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

        IdCardTemplateAnalyzer.RebalanceAfterOverrides(_currentSnapshot.Plan);
        UpdateDetectionSummary(_currentSnapshot.Plan);
        BindMappingRows();
        SetStatus("success", $"Updated '{item.Placeholder}' ({item.RoleBadge}).");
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
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            RefreshDocumentState(preserveCustomFolder: true);
        }

        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open an ID Card document in CorelDRAW before generating.");
            return;
        }

        var useMappingTags = (PdfModeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "tags";
        var result = CorelDrawDockerBridge.GenerateIdCardTemplate(
            _currentSnapshot,
            OutputFolderTextBox.Text ?? string.Empty,
            ExportPdfCheckBox.IsChecked == true,
            ExportJsonCheckBox.IsChecked == true,
            useMappingTags);

        if (result.Success)
        {
            var detail = $"PDF: {result.PdfPath}\nJSON: {result.JsonPath}";
            SetStatus("success", result.Message, detail);
        }
        else
        {
            SetStatus("error", result.Message);
        }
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
