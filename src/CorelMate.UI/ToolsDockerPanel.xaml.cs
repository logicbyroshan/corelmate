using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
        Copy,
        Images,
        Split
    }

    private ToolsDocumentSnapshot? _snapshot;
    private CardSheetSnapshot? _currentSheetSnapshot;
    private ToolsTab _activeTab = ToolsTab.Curves;
    private string _activePageContextKey = string.Empty;
    private string _lastExportedFilePath = string.Empty;
    private bool _suppressImageSelectionJump;
    private bool _suppressSplitSelectionJump;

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
                "images" => ToolsTab.Images,
                "split" => ToolsTab.Split,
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
        ImagesTabPanel.Visibility = tab == ToolsTab.Images ? Visibility.Visible : Visibility.Collapsed;
        SplitTabPanel.Visibility = tab == ToolsTab.Split ? Visibility.Visible : Visibility.Collapsed;

        var active = (Style)FindResource("DockerTabActiveStyle");
        var inactive = (Style)FindResource("DockerTabInactiveStyle");
        CurvesTabButton.Style = tab == ToolsTab.Curves ? active : inactive;
        ExportTabButton.Style = tab == ToolsTab.Export ? active : inactive;
        ColorTabButton.Style = tab == ToolsTab.Color ? active : inactive;
        CopyTabButton.Style = tab == ToolsTab.Copy ? active : inactive;
        ImagesTabButton.Style = tab == ToolsTab.Images ? active : inactive;
        SplitTabButton.Style = tab == ToolsTab.Split ? active : inactive;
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
        else if (ReferenceEquals(sender, ImagesTabButton))
        {
            ApplyActiveTab(ToolsTab.Images);
        }
        else if (ReferenceEquals(sender, SplitTabButton))
        {
            ApplyActiveTab(ToolsTab.Split);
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

        DocSummaryText.Text = snap.HasActiveDocument
            ? $"{snap.DocumentName} • P{snap.ActivePageIndex}/{snap.PageCount}"
            : snap.StatusMessage;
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
            UpdateImagesUi(snap);
            UpdateSplitUi();
        }
        else
        {
            var warnBrush = (Brush)FindResource("CorelDockerWarningFg");

            CurvesBannerText.Text = "No active document";
            CurvesBannerText.Foreground = warnBrush;
            CurveCurrentPageBadge.Text = string.Empty;
            CurveAllPagesBadge.Text = string.Empty;
            CurveSelectionBadge.Text = string.Empty;
            CurveSelectionRadio.IsEnabled = false;
            if (CurveSelectionRadio.IsChecked == true) CurveCurrentPageRadio.IsChecked = true;

            ColorScopeSelectionRadio.IsEnabled = false;
            if (ColorScopeSelectionRadio.IsChecked == true) ColorScopePageRadio.IsChecked = true;

            ImagesScopeSelectionRadio.IsEnabled = false;
            if (ImagesScopeSelectionRadio.IsChecked == true) ImagesScopeAllPagesRadio.IsChecked = true;
            ImagesSummaryText.Text = "No active document";
            ImagesSummaryText.Foreground = warnBrush;
            ImagesListBox.ItemsSource = null;

            CopyBannerText.Text = "No active document";
            CopyBannerText.Foreground = warnBrush;
            CopyToPagesButton.Content = "Copy to Pages";

            _currentSheetSnapshot = null;
            SplitTabButton.Content = "Split";
            SheetBannerText.Text = "No active document";
            SheetBannerText.Foreground = warnBrush;
            SheetCardSizeText.Text = "Size: —";
            SheetBreakdownText.Visibility = Visibility.Collapsed;
            DetectedCardsHeaderText.Text = "Cards (0)";
            DetectedCardsListBox.ItemsSource = null;
            SplitToPagesButton.Content = "Split to Pages";

            SetTabStatus(CurvesStatusText, "warning", snap.StatusMessage);
            SetTabStatus(ExportStatusText, "warning", snap.StatusMessage);
            SetTabStatus(ColorStatusText, "warning", snap.StatusMessage);
            SetTabStatus(CopyStatusText, "warning", snap.StatusMessage);
            SetTabStatus(ImagesStatusText, "warning", snap.StatusMessage);
            SetTabStatus(SplitStatusLineText, "warning", snap.StatusMessage);
        }

        UpdateActionButtonsState();
    }

    private void UpdateCurvesUi(ToolsDocumentSnapshot snap)
    {
        var hasSel = snap.SelectionCount > 0;
        var okBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var warnBrush = (Brush)FindResource("CorelDockerWarningFg");

        CurvesBannerText.Text = snap.CurrentPageTextCount > 0
            ? $"Page {snap.ActivePageIndex} • {snap.CurrentPageTextCount} text"
            : $"Page {snap.ActivePageIndex} • 0 text";
        CurvesBannerText.Foreground = snap.CurrentPageTextCount > 0 ? okBrush : warnBrush;

        CurveCurrentPageTitle.Text = $"Current Page ({snap.ActivePageIndex})";
        CurveCurrentPageBadge.Text = $"{snap.CurrentPageTextCount} text";
        CurveAllPagesBadge.Text = $"{snap.PageCount} pg";

        CurveSelectionRadio.IsEnabled = hasSel;
        CurveSelectionBadge.Text = hasSel ? $"{snap.SelectionTextCount} text" : "0 sel";

        if (hasSel && snap.SelectionTextCount > 0)
        {
            CurveSelectionRadio.IsChecked = true;
        }
        else if (!hasSel && CurveSelectionRadio.IsChecked == true)
        {
            CurveCurrentPageRadio.IsChecked = true;
        }

        SetTabStatus(CurvesStatusText, "normal", "Ready.");
    }

    private void UpdateExportUi(ToolsDocumentSnapshot snap)
    {
        ExportCurrentPageRadio.Content = $"Page {snap.ActivePageIndex}";
        ExportAllPagesRadio.Content = snap.PageCount > 1 ? $"All ({snap.PageCount})" : "All";
        ExportAllPagesRadio.IsEnabled = snap.PageCount > 1;
        ExportRangeRadio.IsEnabled = snap.PageCount > 1;
        if (snap.PageCount <= 1 && (ExportAllPagesRadio.IsChecked == true || ExportRangeRadio.IsChecked == true))
        {
            ExportCurrentPageRadio.IsChecked = true;
        }

        UpdateExportButtonState();
        SetTabStatus(ExportStatusText, "normal", "Ready.");
    }

    private ExportPageScope GetSelectedExportScope()
    {
        if (ExportAllPagesRadio.IsChecked == true) return ExportPageScope.AllPages;
        if (ExportRangeRadio.IsChecked == true) return ExportPageScope.Range;
        return ExportPageScope.CurrentPage;
    }

    private void UpdateExportButtonState()
    {
        if (!IsLoaded) return;
        var isPreview = ExportPreviewRadio.IsChecked == true;
        PrintTextAsCurvesCheckBox.Visibility = isPreview ? Visibility.Collapsed : Visibility.Visible;
        ExportRangePanel.Visibility = ExportRangeRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        ExportRunButton.Content = isPreview ? "Export Preview PDF" : "Export PRINT PDF";
    }

    private void UpdateColorUi(ToolsDocumentSnapshot snap)
    {
        var hasSel = snap.SelectionCount > 0;
        ColorScopeSelectionRadio.IsEnabled = hasSel;
        ColorScopeSelectionRadio.Content = hasSel ? $"Selection ({snap.SelectionCount})" : "Selection";
        ColorScopePageRadio.Content = $"Page {snap.ActivePageIndex}";
        ColorScopeAllPagesRadio.Content = snap.PageCount > 1 ? $"All ({snap.PageCount})" : "All";

        if (hasSel)
        {
            ColorScopeSelectionRadio.IsChecked = true;
        }
        else if (ColorScopeSelectionRadio.IsChecked == true)
        {
            ColorScopePageRadio.IsChecked = true;
        }

        UpdateColorButtonLabel();
        SetTabStatus(ColorStatusText, "normal", "Ready.");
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
        ImagesConvertButton.IsEnabled = hasDoc;
        ImagesScanButton.IsEnabled = hasDoc;
        ImagesUndoButton.IsEnabled = hasDoc;
        DetectCardsButton.IsEnabled = hasDoc;
        SplitUndoButton.IsEnabled = hasDoc;
        var splittable = _currentSheetSnapshot?.Plan.SplitCandidateCards ?? 0;
        SplitToPagesButton.IsEnabled = hasDoc && splittable > 0;
    }

    private void UpdateImagesUi(ToolsDocumentSnapshot snap)
    {
        var hasSel = snap.SelectionCount > 0;
        ImagesScopeSelectionRadio.IsEnabled = hasSel;
        ImagesScopeSelectionRadio.Content = hasSel ? $"Selection ({snap.SelectionCount})" : "Selection";
        ImagesScopePageRadio.Content = $"Page {snap.ActivePageIndex}";
        ImagesScopeAllPagesRadio.Content = snap.PageCount > 1 ? $"All ({snap.PageCount})" : "All";

        if (!hasSel && ImagesScopeSelectionRadio.IsChecked == true)
        {
            ImagesScopeAllPagesRadio.IsChecked = true;
        }

        if (_activeTab == ToolsTab.Images)
        {
            RefreshImagesScan();
        }
    }

    private ToolsScope GetSelectedImagesScope()
    {
        if (ImagesScopeSelectionRadio.IsChecked == true) return ToolsScope.Selection;
        if (ImagesScopePageRadio.IsChecked == true) return ToolsScope.CurrentPage;
        return ToolsScope.AllPages;
    }

    private void RefreshImagesScan()
    {
        if (!IsLoaded) return;
        var scan = CorelDrawDockerBridge.ScanImagesForTools(GetSelectedImagesScope());
        _suppressImageSelectionJump = true;
        try
        {
            ImagesSummaryText.Text = scan.SummaryText;
            ImagesSummaryText.Foreground = scan.Images.Count > 0
                ? (Brush)FindResource("CorelDockerTextPrimary")
                : (Brush)FindResource("CorelDockerWarningFg");
            ImagesListBox.ItemsSource = scan.Images;
            SetTabStatus(ImagesStatusText, scan.Images.Count > 0 ? "normal" : "warning", scan.StatusMessage);
        }
        finally
        {
            _suppressImageSelectionJump = false;
        }
    }

    private void UpdateCopyUi(ToolsDocumentSnapshot snap)
    {
        var hasSel = snap.SelectionCount > 0;
        var okBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var warnBrush = (Brush)FindResource("CorelDockerWarningFg");

        CopyBannerText.Text = hasSel
            ? $"{snap.SelectionCount} selected • {snap.PageCount} page(s)"
            : $"No selection • {snap.PageCount} page(s)";
        CopyBannerText.Foreground = hasSel ? okBrush : warnBrush;

        CopySkipSourceCheckBox.Content = $"Skip Page {snap.ActivePageIndex}";
        UpdateCopyTargetSummary(snap);

        SetTabStatus(CopyStatusText, hasSel ? "normal" : "warning", hasSel ? "Ready." : "Select an object first.");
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

    private void ExportPresetRadio_Changed(object sender, RoutedEventArgs e) => UpdateExportButtonState();

    private void ExportPageOption_Changed(object sender, RoutedEventArgs e) => UpdateExportButtonState();

    private void ExportRangeTextBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateExportButtonState();

    private void ColorTargetRadio_Changed(object sender, RoutedEventArgs e) => UpdateColorButtonLabel();

    private void ImagesScopeRadio_Changed(object sender, RoutedEventArgs e)
    {
        if (_activeTab == ToolsTab.Images && _snapshot?.HasActiveDocument == true)
        {
            RefreshImagesScan();
        }
    }

    private void ImagesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressImageSelectionJump) return;
        if (ImagesListBox.SelectedItem is DockerImageItem item)
        {
            CorelDrawDockerBridge.FocusShapeByStaticId(item.PageIndex, item.StaticId);
        }
    }

    private void CopyTargetOption_Changed(object sender, RoutedEventArgs e) => UpdateCopyTargetSummary(_snapshot);

    private void CopyRangeTextBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateCopyTargetSummary(_snapshot);

    private void ConvertCurvesButton_Click(object sender, RoutedEventArgs e)
    {
        var scope = CurveAllPagesRadio.IsChecked == true
            ? ToolsScope.AllPages
            : CurveSelectionRadio.IsChecked == true
                ? ToolsScope.Selection
                : ToolsScope.CurrentPage;

        var res = CorelDrawDockerBridge.ConvertTextToCurves(scope, UnlockLockedCheckBox.IsChecked == true);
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
            Description = "Select export folder",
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
        var scope = GetSelectedExportScope();
        var rangeText = ExportRangeTextBox.Text;

        if (ExportPreviewRadio.IsChecked == true)
        {
            SetTabStatus(ExportStatusText, "normal", "Exporting 300 DPI Preview PDF...");
            var prevRes = CorelDrawDockerBridge.ExportPreviewCompressedPdf(outDir, scope, rangeText, 300, 75);
            if (prevRes.Success)
            {
                _lastExportedFilePath = prevRes.PdfPath;
                SetTabStatus(ExportStatusText, "success", prevRes.Message, prevRes.PdfPath);
            }
            else
            {
                SetTabStatus(ExportStatusText, "error", prevRes.Message);
            }
            return;
        }

        var textAsCurves = PrintTextAsCurvesCheckBox.IsChecked == true;
        var printRes = CorelDrawDockerBridge.ExportPrintCmykPdf(outDir, scope, rangeText, textAsCurves, 600);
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
            SetTabStatus(ExportStatusText, "error", ex.Message);
        }
    }

    private void ConvertColorButton_Click(object sender, RoutedEventArgs e)
    {
        var fills = ColorFillsCheckBox.IsChecked == true;
        var outlines = ColorOutlinesCheckBox.IsChecked == true;
        var bitmaps = ColorBitmapsCheckBox.IsChecked == true;
        if (!fills && !outlines && !bitmaps)
        {
            SetTabStatus(ColorStatusText, "warning", "Select at least one element.");
            return;
        }

        var scope = ColorScopeAllPagesRadio.IsChecked == true
            ? ToolsScope.AllPages
            : ColorScopeSelectionRadio.IsChecked == true
                ? ToolsScope.Selection
                : ToolsScope.CurrentPage;

        var targetCmyk = ColorRgbRadio.IsChecked != true;
        var res = CorelDrawDockerBridge.ConvertColors(scope, targetCmyk, fills, outlines, bitmaps);
        if (res.Success)
        {
            SetTabStatus(ColorStatusText, res.ProcessedCount > 0 ? "success" : "warning", res.Message);
        }
        else
        {
            SetTabStatus(ColorStatusText, "error", res.Message);
        }
    }

    private void CopyToPagesButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentState(preserveCustomFolder: true);
        if (_snapshot == null || !_snapshot.HasActiveDocument)
        {
            SetTabStatus(CopyStatusText, "warning", "No active document.");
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

    private void ImagesScanButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentState(preserveCustomFolder: true);
        if (_snapshot?.HasActiveDocument == true)
        {
            RefreshImagesScan();
        }
    }

    private void ImagesConvertButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ImageInspectionHelper.TryParseTargetDpi(ImageDpiComboBox.Text, out var dpi, out var keepDpi))
        {
            SetTabStatus(ImagesStatusText, "warning", "Enter DPI (36-2400) or Keep.");
            return;
        }

        var targetColor = ImageColorRgbRadio.IsChecked == true
            ? ImageTargetColorMode.Rgb
            : ImageColorKeepRadio.IsChecked == true
                ? ImageTargetColorMode.Keep
                : ImageTargetColorMode.Cmyk;

        var res = CorelDrawDockerBridge.ConvertImagesDpiAndColor(
            GetSelectedImagesScope(),
            applyDpi: !keepDpi,
            targetDpi: dpi,
            targetColor: targetColor);

        if (res.Success)
        {
            RefreshImagesScan();
            SetTabStatus(ImagesStatusText, res.ProcessedCount > 0 ? "success" : "warning", res.Message);
        }
        else
        {
            SetTabStatus(ImagesStatusText, "error", res.Message);
        }
    }

    private void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        var targetStatus = _activeTab switch
        {
            ToolsTab.Export => ExportStatusText,
            ToolsTab.Color => ColorStatusText,
            ToolsTab.Copy => CopyStatusText,
            ToolsTab.Images => ImagesStatusText,
            ToolsTab.Split => SplitStatusLineText,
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
        RefreshCardSheetState();
    }

    private void DetectCardsButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentState(preserveCustomFolder: true);
        if (_snapshot?.HasActiveDocument == true)
        {
            RefreshCardSheetState();
        }
    }

    private void UpdateSplitUi()
    {
        if (_activeTab == ToolsTab.Split)
        {
            RefreshCardSheetState();
        }
    }

    private void RefreshCardSheetState()
    {
        if (!IsLoaded) return;
        var sheetSnapshot = CorelDrawDockerBridge.InspectDocumentForCardSheet(GetSelectedSheetScope());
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
            DetectedCardsHeaderText.Text = "Cards (0)";
            DetectedCardsListBox.ItemsSource = null;
            SplitToPagesButton.Content = "Split to Pages";
            SetTabStatus(SplitStatusLineText, "warning", sheetSnapshot.StatusMessage);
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

            _suppressSplitSelectionJump = true;
            try
            {
                DetectedCardsListBox.ItemsSource = plan.Cards;
            }
            finally
            {
                _suppressSplitSelectionJump = false;
            }

            DetectedCardsHeaderText.Text = $"Cards ({plan.Cards.Count})";
            SplitToPagesButton.Content = $"Split {splittable} Card(s) → Pages";
            SetTabStatus(SplitStatusLineText, "success", $"{plan.StatusSummary} Click to move each card onto its own page.");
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
            DetectedCardsHeaderText.Text = "Cards (0)";
            DetectedCardsListBox.ItemsSource = null;
            SplitToPagesButton.Content = "Split to Pages";
            SetTabStatus(SplitStatusLineText, "normal", sheetSnapshot.StatusMessage);
        }

        UpdateActionButtonsState();
    }

    private void DetectedCardsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSplitSelectionJump) return;
        if (DetectedCardsListBox.SelectedItem is DetectedSheetCard card)
        {
            CorelDrawDockerBridge.SelectCardShapesOnPage(card.SourcePageIndex, card.ShapeStaticIds);
        }
    }

    private void SplitToPagesButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshCardSheetState();
        if (_currentSheetSnapshot == null ||
            !_currentSheetSnapshot.HasActiveDocument ||
            _currentSheetSnapshot.Plan.SplitCandidateCards <= 0)
        {
            SetTabStatus(SplitStatusLineText, "warning", "No splittable cards found on the chosen scope.");
            return;
        }

        var options = new CardSheetSplitOptions
        {
            ResizePageToCardSize = ResizeCardPageCheckBox.IsChecked == true,
            CenterCardOnPage = CenterCardPageCheckBox.IsChecked == true,
            RemoveOrphanSheetChrome = CleanSheetChromeCheckBox.IsChecked == true,
            GroupEachCard = GroupCardShapesCheckBox.IsChecked == true
        };

        SetTabStatus(SplitStatusLineText, "normal", "Moving cards onto separate card-sized pages...");
        var res = CorelDrawDockerBridge.SplitCardsToSeparatePages(_currentSheetSnapshot, options);
        if (res.Success)
        {
            RefreshDocumentState(preserveCustomFolder: true);
            ApplyActiveTab(ToolsTab.Split);
            RefreshCardSheetState();
            SetTabStatus(SplitStatusLineText, "success", res.Message);
        }
        else
        {
            SetTabStatus(SplitStatusLineText, "error", res.Message);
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
