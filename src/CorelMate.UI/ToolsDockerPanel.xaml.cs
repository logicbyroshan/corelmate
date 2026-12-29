using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CorelMate.Core;

namespace CorelMate.UI;

public partial class ToolsDockerPanel : UserControl
{
    private enum ToolsTab
    {
        Curves,
        Export,
        Color,
        Copy
    }

    private ToolsDocumentSnapshot? _snapshot;
    private ToolsTab _activeTab = ToolsTab.Curves;
    private string _activePageContextKey = string.Empty;
    private string _lastExportedFilePath = string.Empty;

    public string Title => "Tools";
    public string Caption => "Tools";

    public ToolsDockerPanel()
    {
        InitializeComponent();
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Loaded += (_, _) =>
        {
            ConsumeRequestedTabIfAny();
            RefreshDocumentState(preserveCustomFolder: false);
        };
        IsVisibleChanged += (_, e) =>
        {
            if (e.NewValue is true && IsLoaded)
            {
                ConsumeRequestedTabIfAny();
                RefreshDocumentState(preserveCustomFolder: true);
            }
        };
    }

    private void ConsumeRequestedTabIfAny()
    {
        try
        {
            var reqPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CorelMate",
                "tools_requested_tab.txt");
            if (!File.Exists(reqPath)) return;

            var key = File.ReadAllText(reqPath).Trim().ToLowerInvariant();
            try { File.Delete(reqPath); } catch { }

            var requested = key switch
            {
                "export" => ToolsTab.Export,
                "color" => ToolsTab.Color,
                "copy" => ToolsTab.Copy,
                "curves" => ToolsTab.Curves,
                _ => _activeTab
            };
            ApplyActiveTab(requested);
        }
        catch
        {
        }
    }

    private void ApplyActiveTab(ToolsTab tab)
    {
        _activeTab = tab;
        CurvesTabPanel.Visibility = tab == ToolsTab.Curves ? Visibility.Visible : Visibility.Collapsed;
        ExportTabPanel.Visibility = tab == ToolsTab.Export ? Visibility.Visible : Visibility.Collapsed;
        ColorTabPanel.Visibility = tab == ToolsTab.Color ? Visibility.Visible : Visibility.Collapsed;
        CopyTabPanel.Visibility = tab == ToolsTab.Copy ? Visibility.Visible : Visibility.Collapsed;

        var primary = (Style)FindResource("DockerPrimaryButtonStyle");
        var secondary = (Style)FindResource("DockerSecondaryButtonStyle");
        CurvesTabButton.Style = tab == ToolsTab.Curves ? primary : secondary;
        ExportTabButton.Style = tab == ToolsTab.Export ? primary : secondary;
        ColorTabButton.Style = tab == ToolsTab.Color ? primary : secondary;
        CopyTabButton.Style = tab == ToolsTab.Copy ? primary : secondary;
    }

    private void TabButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(sender, ExportTabButton))
        {
            ApplyActiveTab(ToolsTab.Export);
        }
        else if (ReferenceEquals(sender, ColorTabButton))
        {
            ApplyActiveTab(ToolsTab.Color);
        }
        else if (ReferenceEquals(sender, CopyTabButton))
        {
            ApplyActiveTab(ToolsTab.Copy);
        }
        else
        {
            ApplyActiveTab(ToolsTab.Curves);
        }

        RefreshDocumentState(preserveCustomFolder: true);
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
        => RefreshDocumentState(preserveCustomFolder: true);

    private void RefreshDocumentState(bool preserveCustomFolder)
    {
        var snap = CorelDrawDockerBridge.InspectActiveDocumentForTools();
        _snapshot = snap;

        var contextKey = snap.HasActiveDocument
            ? $"{snap.DocumentName}|{snap.ActivePageIndex}|{snap.PageCount}"
            : string.Empty;
        var contextChanged = !string.Equals(_activePageContextKey, contextKey, StringComparison.Ordinal);
        if (contextChanged)
        {
            _activePageContextKey = contextKey;
            _lastExportedFilePath = string.Empty;
        }

        DocSummaryText.Text = snap.StatusMessage;
        DocSummaryText.ToolTip = snap.StatusMessage;

        if (snap.HasActiveDocument)
        {
            if (!preserveCustomFolder || contextChanged || string.IsNullOrWhiteSpace(OutputFolderTextBox.Text))
            {
                OutputFolderTextBox.Text = snap.DefaultOutputDir;
            }

            UpdateCurvesUi(snap);
            UpdateExportUi(snap);
            UpdateColorUi(snap);
            UpdateCopyUi(snap);
        }
        else
        {
            var warnBrush = (Brush)FindResource("CorelDockerWarningFg");

            CurvesBannerText.Text = "No active CorelDRAW document";
            CurvesBannerText.Foreground = warnBrush;
            CurvesSubText.Text = snap.StatusMessage;
            CurveSelectionRadio.IsEnabled = false;
            if (CurveSelectionRadio.IsChecked == true) CurveCurrentPageRadio.IsChecked = true;

            ExportBannerText.Text = "No active CorelDRAW document";
            ExportBannerText.Foreground = warnBrush;
            ExportSubText.Text = snap.StatusMessage;

            ColorBannerText.Text = "No active CorelDRAW document";
            ColorBannerText.Foreground = warnBrush;
            ColorSubText.Text = snap.StatusMessage;
            ColorScopeSelectionRadio.IsEnabled = false;
            if (ColorScopeSelectionRadio.IsChecked == true) ColorScopePageRadio.IsChecked = true;

            CopyBannerText.Text = "No active CorelDRAW document";
            CopyBannerText.Foreground = warnBrush;
            CopySubText.Text = snap.StatusMessage;
            CopyToPagesButton.Content = "Copy to Pages";

            SetTabStatus(CurvesStatusText, "warning", snap.StatusMessage);
            SetTabStatus(ExportStatusText, "warning", snap.StatusMessage);
            SetTabStatus(ColorStatusText, "warning", snap.StatusMessage);
            SetTabStatus(CopyStatusText, "warning", snap.StatusMessage);
        }

        UpdateActionButtonsState();
    }

    private void UpdateCurvesUi(ToolsDocumentSnapshot snap)
    {
        var hasSel = snap.SelectionCount > 0;
        var okBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var warnBrush = (Brush)FindResource("CorelDockerWarningFg");

        CurvesBannerText.Text = snap.CurrentPageTextCount > 0
            ? $"Page {snap.ActivePageIndex}: {snap.CurrentPageTextCount} text object(s)"
            : $"Page {snap.ActivePageIndex}: No text objects";
        CurvesBannerText.Foreground = snap.CurrentPageTextCount > 0 ? okBrush : warnBrush;

        CurvesSubText.Text = hasSel
            ? $"Selection: {snap.SelectionTextCount} text of {snap.SelectionCount} object(s) • {snap.PageCount} page(s)"
            : $"Document: {snap.PageCount} page(s) • Select objects to curve selection only";

        CurveCurrentPageTitle.Text = $"Current Page (Page {snap.ActivePageIndex})";
        CurveCurrentPageDesc.Text = snap.CurrentPageTextCount > 0
            ? $"Convert {snap.CurrentPageTextCount} text object(s) on Page {snap.ActivePageIndex} (groups & PowerClips)"
            : $"No editable text detected on Page {snap.ActivePageIndex}";

        CurveAllPagesTitle.Text = snap.PageCount > 1
            ? $"All Pages ({snap.PageCount} pages)"
            : "All Pages";

        CurveSelectionRadio.IsEnabled = hasSel;
        CurveSelectionTitle.Text = hasSel
            ? $"Selected Objects ({snap.SelectionCount} selected)"
            : "Selected Objects";
        CurveSelectionDesc.Text = hasSel
            ? $"{snap.SelectionTextCount} text object(s) inside current selection"
            : "Select objects in CorelDRAW to enable selection curving";

        if (hasSel && snap.SelectionTextCount > 0)
        {
            CurveSelectionRadio.IsChecked = true;
        }
        else if (!hasSel && CurveSelectionRadio.IsChecked == true)
        {
            CurveCurrentPageRadio.IsChecked = true;
        }

        SetTabStatus(CurvesStatusText, "normal", "Ready to convert text to curves.");
    }

    private void UpdateExportUi(ToolsDocumentSnapshot snap)
    {
        var accentBrush = (Brush)FindResource("CorelDockerTextPrimary");
        ExportBannerText.Text = $"{snap.DocumentName} (Page {snap.ActivePageIndex} of {snap.PageCount})";
        ExportBannerText.Foreground = accentBrush;

        PrintCurrentPageRadio.Content = $"Current Page ({snap.ActivePageIndex})";
        PrintAllPagesRadio.Content = snap.PageCount > 1 ? $"All Pages ({snap.PageCount})" : "All Pages";
        PrintAllPagesRadio.IsEnabled = snap.PageCount > 1;
        if (snap.PageCount <= 1 && PrintAllPagesRadio.IsChecked == true)
        {
            PrintCurrentPageRadio.IsChecked = true;
        }

        UpdateExportPresetSummary(snap);
        SetTabStatus(ExportStatusText, "normal", "Ready to export.");
    }

    private void UpdateExportPresetSummary(ToolsDocumentSnapshot? snap)
    {
        var baseName = snap?.HasActiveDocument == true ? snap.BaseName : "Document";
        if (ExportIdCardRadio.IsChecked == true)
        {
            ExportSubText.Text = $"Output: {baseName}_Template.pdf + {baseName}_Fields.json";
            ExportRunButton.Content = "Export ID Card";
        }
        else
        {
            ExportSubText.Text = $"Output: {baseName}_Print_CMYK.pdf";
            ExportRunButton.Content = "Export Print PDF";
        }
    }

    private void UpdateColorUi(ToolsDocumentSnapshot snap)
    {
        var hasSel = snap.SelectionCount > 0;
        ColorBannerText.Text = hasSel
            ? $"Page {snap.ActivePageIndex} • {snap.SelectionCount} object(s) selected"
            : $"Page {snap.ActivePageIndex} of {snap.PageCount} • No selection";
        ColorBannerText.Foreground = (Brush)FindResource("CorelDockerTextPrimary");
        ColorSubText.Text = "Fills, gradients, outlines & bitmaps (single Ctrl+Z Undo)";

        ColorScopeSelectionRadio.IsEnabled = hasSel;
        ColorScopeSelectionRadio.Content = hasSel ? $"Selection ({snap.SelectionCount})" : "Selection";
        ColorScopePageRadio.Content = $"Page {snap.ActivePageIndex}";
        ColorScopeAllPagesRadio.Content = snap.PageCount > 1 ? $"All ({snap.PageCount})" : "All Pages";

        if (hasSel)
        {
            ColorScopeSelectionRadio.IsChecked = true;
        }
        else if (ColorScopeSelectionRadio.IsChecked == true)
        {
            ColorScopePageRadio.IsChecked = true;
        }

        UpdateColorButtonLabel();
        SetTabStatus(ColorStatusText, "normal", "Ready to convert colors.");
    }

    private void UpdateColorButtonLabel()
    {
        if (!IsLoaded) return;
        ConvertColorButton.Content = ColorRgbRadio.IsChecked == true
            ? "Convert to RGB"
            : "Convert to CMYK";
    }

    private void UpdateActionButtonsState()
    {
        var hasDoc = _snapshot?.HasActiveDocument == true;
        ConvertCurvesButton.IsEnabled = hasDoc;
        CurvesUndoButton.IsEnabled = hasDoc;
        ExportRunButton.IsEnabled = hasDoc;
        ConvertColorButton.IsEnabled = hasDoc;
        ColorUndoButton.IsEnabled = hasDoc;
        CopyToPagesButton.IsEnabled = hasDoc;
        CopyUndoButton.IsEnabled = hasDoc;
    }

    private void UpdateCopyUi(ToolsDocumentSnapshot snap)
    {
        var hasSel = snap.SelectionCount > 0;
        var okBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var warnBrush = (Brush)FindResource("CorelDockerWarningFg");

        CopyBannerText.Text = hasSel
            ? $"Page {snap.ActivePageIndex}: {snap.SelectionCount} object(s) selected"
            : $"Page {snap.ActivePageIndex} of {snap.PageCount}: Nothing selected";
        CopyBannerText.Foreground = hasSel ? okBrush : warnBrush;
        CopySubText.Text = snap.PageCount > 1
            ? $"Document has {snap.PageCount} pages • Ready to copy across pages"
            : "Add more pages to copy across pages (or uncheck Skip current page)";

        CopySkipSourceCheckBox.Content = $"Skip current page (Page {snap.ActivePageIndex})";
        UpdateCopyTargetSummary(snap);

        SetTabStatus(
            CopyStatusText,
            hasSel ? "normal" : "warning",
            hasSel
                ? "Choose target pages and Back/Front order, then click Copy."
                : "Select one or more shapes/groups in CorelDRAW, then click ↻ or Copy.");
    }

    private PageCopyTargetMode GetSelectedCopyTargetMode()
    {
        if (CopyOddPagesRadio.IsChecked == true) return PageCopyTargetMode.OddPages;
        if (CopyEvenPagesRadio.IsChecked == true) return PageCopyTargetMode.EvenPages;
        if (CopyCustomRangeRadio.IsChecked == true) return PageCopyTargetMode.CustomRange;
        return PageCopyTargetMode.AllPages;
    }

    private void UpdateCopyTargetSummary(ToolsDocumentSnapshot? snap)
    {
        if (!IsLoaded) return;
        var mode = GetSelectedCopyTargetMode();
        CopyRangePanel.Visibility = mode == PageCopyTargetMode.CustomRange ? Visibility.Visible : Visibility.Collapsed;

        if (snap == null || !snap.HasActiveDocument)
        {
            CopyToPagesButton.Content = "Copy to Pages";
            return;
        }

        var skipSource = CopySkipSourceCheckBox.IsChecked == true;
        var pages = PageRangeParser.ResolveTargetPages(
            mode,
            CopyRangeTextBox.Text,
            snap.PageCount,
            snap.ActivePageIndex,
            skipSource,
            out _);

        CopyToPagesButton.Content = pages.Count > 0
            ? $"Copy to {pages.Count} Page(s)"
            : "Copy to Pages";
    }

    private void CopyTargetOption_Changed(object sender, RoutedEventArgs e) => UpdateCopyTargetSummary(_snapshot);

    private void CopyRangeTextBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateCopyTargetSummary(_snapshot);

    private void CopyToPagesButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentState(preserveCustomFolder: true);
        if (_snapshot == null || !_snapshot.HasActiveDocument)
        {
            SetTabStatus(CopyStatusText, "warning", "Open a CorelDRAW document first.");
            return;
        }

        var zOrder = PageCopyZOrder.FullBack;
        if (CopyZOrderComboBox.SelectedItem is ComboBoxItem zItem &&
            Enum.TryParse<PageCopyZOrder>(zItem.Tag?.ToString(), out var parsedZ))
        {
            zOrder = parsedZ;
        }

        var placement = PageCopyPlacement.KeepPosition;
        if (CopyPlacementComboBox.SelectedItem is ComboBoxItem pItem &&
            Enum.TryParse<PageCopyPlacement>(pItem.Tag?.ToString(), out var parsedP))
        {
            placement = parsedP;
        }

        var res = CorelDrawDockerBridge.CopySelectionToPages(
            GetSelectedCopyTargetMode(),
            CopyRangeTextBox.Text,
            CopySkipSourceCheckBox.IsChecked == true,
            zOrder,
            placement);

        if (res.Success)
        {
            RefreshDocumentState(preserveCustomFolder: true);
            SetTabStatus(CopyStatusText, "success", res.Message);
        }
        else
        {
            SetTabStatus(CopyStatusText, res.Message.Contains("Select") || res.Message.Contains("Add more") ? "warning" : "error", res.Message);
        }
    }

    private void ExportPresetRadio_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        var isIdCard = ExportIdCardRadio.IsChecked == true;
        PrintOptionsPanel.Visibility = isIdCard ? Visibility.Collapsed : Visibility.Visible;
        IdCardExportOptionsPanel.Visibility = isIdCard ? Visibility.Visible : Visibility.Collapsed;
        UpdateExportPresetSummary(_snapshot);
    }

    private void IdCardExportCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        var pdfOn = ExportIdPdfCheckBox.IsChecked == true;
        StripDynamicIdPdfCheckBox.IsEnabled = pdfOn;
        PutTagsIdPdfCheckBox.IsEnabled = pdfOn;
    }

    private void ColorTargetRadio_Changed(object sender, RoutedEventArgs e) => UpdateColorButtonLabel();

    private void ConvertCurvesButton_Click(object sender, RoutedEventArgs e)
    {
        var scope = CurveAllPagesRadio.IsChecked == true
            ? ToolsScope.AllPages
            : CurveSelectionRadio.IsChecked == true
                ? ToolsScope.Selection
                : ToolsScope.CurrentPage;

        var unlockLocked = UnlockLockedCheckBox.IsChecked == true;
        var res = CorelDrawDockerBridge.ConvertTextToCurves(scope, unlockLocked);

        if (res.Success)
        {
            RefreshDocumentState(preserveCustomFolder: true);
            SetTabStatus(CurvesStatusText, res.ProcessedCount > 0 ? "success" : "warning", res.Message);
        }
        else
        {
            SetTabStatus(CurvesStatusText, "error", res.Message);
        }
    }

    private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select folder for exported CorelMate files",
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

    private void ExportRunButton_Click(object sender, RoutedEventArgs e)
    {
        var outDir = (OutputFolderTextBox.Text ?? string.Empty).Trim();
        if (ExportIdCardRadio.IsChecked == true)
        {
            var exportPdf = ExportIdPdfCheckBox.IsChecked == true;
            var exportJson = ExportIdJsonCheckBox.IsChecked == true;
            if (!exportPdf && !exportJson)
            {
                SetTabStatus(ExportStatusText, "warning", "Select at least one ID Card output (PDF or JSON).");
                return;
            }

            var idSnapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard();
            if (!idSnapshot.HasActiveDocument)
            {
                SetTabStatus(ExportStatusText, "warning", idSnapshot.StatusMessage);
                return;
            }

            var idRes = CorelDrawDockerBridge.GenerateIdCardTemplate(
                idSnapshot,
                outDir,
                exportPdf,
                exportJson,
                StripDynamicIdPdfCheckBox.IsChecked == true,
                PutTagsIdPdfCheckBox.IsChecked == true);

            if (idRes.Success)
            {
                _lastExportedFilePath = !string.IsNullOrWhiteSpace(idRes.PdfPath) ? idRes.PdfPath : idRes.JsonPath;
                SetTabStatus(ExportStatusText, "success", idRes.Message, $"PDF: {idRes.PdfPath}\nJSON: {idRes.JsonPath}");
            }
            else
            {
                SetTabStatus(ExportStatusText, "error", idRes.Message);
            }
            return;
        }

        var exportAllPages = PrintAllPagesRadio.IsChecked == true;
        var textAsCurves = PrintTextAsCurvesCheckBox.IsChecked == true;
        var printRes = CorelDrawDockerBridge.ExportPrintCmykPdf(outDir, exportAllPages, textAsCurves, 600);

        if (printRes.Success)
        {
            _lastExportedFilePath = printRes.PdfPath;
            SetTabStatus(ExportStatusText, "success", printRes.Message, printRes.PdfPath);
        }
        else
        {
            SetTabStatus(ExportStatusText, "error", printRes.Message);
        }
    }

    private void OpenExportFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var dir = (OutputFolderTextBox.Text ?? string.Empty).Trim();
        try
        {
            if (!string.IsNullOrWhiteSpace(_lastExportedFilePath) && File.Exists(_lastExportedFilePath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_lastExportedFilePath}\"")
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
            SetTabStatus(ExportStatusText, "error", $"Cannot open folder: {ex.Message}");
        }
    }

    private void ConvertColorButton_Click(object sender, RoutedEventArgs e)
    {
        var fills = ColorFillsCheckBox.IsChecked == true;
        var outlines = ColorOutlinesCheckBox.IsChecked == true;
        var bitmaps = ColorBitmapsCheckBox.IsChecked == true;
        if (!fills && !outlines && !bitmaps)
        {
            SetTabStatus(ColorStatusText, "warning", "Select at least one element type (Fills, Outlines, or Bitmaps).");
            return;
        }

        var scope = ColorScopeAllPagesRadio.IsChecked == true
            ? ToolsScope.AllPages
            : ColorScopeSelectionRadio.IsChecked == true
                ? ToolsScope.Selection
                : ToolsScope.CurrentPage;

        var targetCmyk = ColorRgbRadio.IsChecked != true;
        var res = CorelDrawDockerBridge.ConvertColors(
            scope,
            targetCmyk,
            fills,
            outlines,
            bitmaps);

        if (res.Success)
        {
            SetTabStatus(ColorStatusText, res.ProcessedCount > 0 ? "success" : "warning", res.Message);
        }
        else
        {
            SetTabStatus(ColorStatusText, "error", res.Message);
        }
    }

    private void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        var targetStatus = _activeTab switch
        {
            ToolsTab.Export => ExportStatusText,
            ToolsTab.Color => ColorStatusText,
            ToolsTab.Copy => CopyStatusText,
            _ => CurvesStatusText
        };

        if (CorelDrawDockerBridge.UndoLastCorelAction(out var msg))
        {
            RefreshDocumentState(preserveCustomFolder: true);
            SetTabStatus(targetStatus, "success", msg);
        }
        else
        {
            SetTabStatus(targetStatus, "warning", msg);
        }
    }

    private void SetTabStatus(TextBlock target, string level, string text, string? tooltip = null)
    {
        target.Text = text;
        target.ToolTip = tooltip ?? text;
        target.Foreground = level switch
        {
            "error" => (Brush)FindResource("CorelDockerErrorFg"),
            "warning" => (Brush)FindResource("CorelDockerWarningFg"),
            "success" => (Brush)FindResource("CorelDockerSuccessFg"),
            _ => (Brush)FindResource("CorelDockerTextSecondary")
        };
    }
}
