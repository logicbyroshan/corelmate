using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CorelMate.HindiConverter.Core;
using CorelMate.HindiConverter.Profiles;

namespace CorelMate.Dialogs;

public sealed class FormatOptionItem
{
    public FormatOptionItem(string id, string label)
    {
        Id = id;
        Label = label;
    }

    public string Id { get; }
    public string Label { get; }
}

public partial class HindiConverterWindow : Window
{
    private readonly ConversionEngine _engine = new();
    private readonly HashSet<string> _installedFonts;
    private List<CorelSelectedTextItem> _loadedSelection = new();
    private string? _loadedFontHint;
    private bool _suppressSelectionEvents;

    public HindiConverterWindow()
    {
        _installedFonts = LoadInstalledFonts();
        InitializeComponent();
        InitializeDropdowns();
        Loaded += (_, _) => TryLoadCorelSelection(silentIfEmpty: true);
    }

    private static HashSet<string> LoadInstalledFonts()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var collection = new InstalledFontCollection();
            foreach (var family in collection.Families)
            {
                if (!string.IsNullOrWhiteSpace(family.Name))
                {
                    set.Add(family.Name);
                }
            }
        }
        catch
        {
            // Ignore font enumeration failures
        }

        return set;
    }

    private void InitializeDropdowns()
    {
        _suppressSelectionEvents = true;

        var sourceItems = new List<FormatOptionItem>
        {
            new("auto", "Auto Detect")
        };
        var destItems = new List<FormatOptionItem>();

        foreach (var profile in _engine.Registry.GetAllProfiles())
        {
            if (profile.VerificationStatus == VerificationStatus.UnverifiedUnsupported)
            {
                continue;
            }

            sourceItems.Add(new FormatOptionItem(profile.Id, profile.DisplayName));
            destItems.Add(new FormatOptionItem(profile.Id, profile.DisplayName));
        }

        SourceFormatCombo.ItemsSource = sourceItems;
        SourceFormatCombo.SelectedValue = "auto";

        DestinationFormatCombo.ItemsSource = destItems;
        DestinationFormatCombo.SelectedValue = UnicodeDevanagariProfile.ProfileId;

        _suppressSelectionEvents = false;
        PopulateDestinationFonts();
        UpdateOutputFontPreview();
    }

    private void PopulateDestinationFonts()
    {
        var destId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;
        var profile = _engine.Registry.GetById(destId);
        if (profile == null) return;

        var presets = new List<string>(profile.FontPresets);
        if (presets.Count == 0 && !string.IsNullOrWhiteSpace(profile.DefaultFontName))
        {
            presets.Add(profile.DefaultFontName);
        }

        DestinationFontCombo.ItemsSource = presets;

        // Pick first installed preset if available, otherwise profile default
        var firstInstalled = presets.FirstOrDefault(f => _installedFonts.Contains(f));
        DestinationFontCombo.Text = firstInstalled ?? profile.DefaultFontName;
        UpdateInstalledFontStatus();
    }

    private void UpdateInstalledFontStatus()
    {
        var fontName = (DestinationFontCombo.Text ?? string.Empty).Trim();
        var isInstalled = !string.IsNullOrWhiteSpace(fontName) && _installedFonts.Contains(fontName);

        if (isInstalled)
        {
            FontInstalledBadge.Text = "Installed";
            FontInstalledBadge.Foreground = (Brush)FindResource("ModalSuccessFg");
            MissingFontBanner.Visibility = Visibility.Collapsed;
        }
        else
        {
            FontInstalledBadge.Text = "Not Installed";
            FontInstalledBadge.Foreground = (Brush)FindResource("ModalWarningFg");
            MissingFontText.Text =
                $"Destination font '{fontName}' is not installed on this PC. Conversion still produces accurate encoded characters, " +
                $"but install '{fontName}' (copy its .ttf into Windows Fonts) to preview and render it properly in CorelDRAW.";
            MissingFontBanner.Visibility = Visibility.Visible;
        }

        UpdateOutputFontPreview();
    }

    private void UpdateOutputFontPreview()
    {
        if (OutputTextBox == null) return;
        var fontName = (DestinationFontCombo.Text ?? string.Empty).Trim();
        var useTargetFont = PreviewDestinationFontCheck?.IsChecked == true;

        if (useTargetFont && !string.IsNullOrWhiteSpace(fontName) && _installedFonts.Contains(fontName))
        {
            OutputTextBox.FontFamily = new FontFamily(fontName);
            OutputFontHintText.Text = $"Previewing output in '{fontName}'.";
        }
        else
        {
            OutputTextBox.FontFamily = new FontFamily("Segoe UI");
            OutputFontHintText.Text = useTargetFont
                ? "Showing raw encoded characters (destination font not installed)."
                : "Showing raw encoded characters (font preview turned off).";
        }
    }

    private void TryLoadCorelSelection(bool silentIfEmpty)
    {
        var snapshot = CorelDrawTextBridge.ReadSelectedTextObjects();
        _loadedSelection = snapshot.TextObjects;
        CorelSelectionStatusText.Text = snapshot.StatusMessage;

        if (snapshot.TextObjects.Count == 0)
        {
            _loadedFontHint = null;
            if (!silentIfEmpty)
            {
                ShowBanner("info", "CorelDRAW Selection", snapshot.StatusMessage);
            }
            return;
        }

        var distinctFonts = snapshot.TextObjects
            .Select(x => x.FontName)
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        _loadedFontHint = distinctFonts.Count == 1 ? distinctFonts[0] : null;

        if (snapshot.TextObjects.Count == 1)
        {
            var obj = snapshot.TextObjects[0];
            InputTextBox.Text = obj.OriginalText;
            CorelSelectionStatusText.Text =
                $"Loaded 1 selected text object ({obj.Name}) • Font: {(string.IsNullOrWhiteSpace(obj.FontName) ? "Unknown" : obj.FontName)}";

            // Suggest matching source profile automatically when font matches cleanly
            var byFont = _engine.Registry.FindByFontName(obj.FontName);
            if (byFont != null && byFont.VerificationStatus != VerificationStatus.UnverifiedUnsupported)
            {
                SourceFormatCombo.SelectedValue = byFont.Id;
                AutoDetectStatusText.Text = $"Matched CorelDRAW font '{obj.FontName}' -> {byFont.DisplayName}.";
            }
            else if (byFont != null && byFont.VerificationStatus == VerificationStatus.UnverifiedUnsupported)
            {
                ShowBanner("warning", "Unsupported Font Variant Detected", byFont.VerificationNotes);
            }
        }
        else
        {
            // Multi-object selection: combine readable preview separated by blank lines
            var sb = new StringBuilder();
            for (var i = 0; i < snapshot.TextObjects.Count; i++)
            {
                var item = snapshot.TextObjects[i];
                if (i > 0) sb.AppendLine().AppendLine();
                sb.Append(item.OriginalText);
            }

            InputTextBox.Text = sb.ToString();
            var fontList = distinctFonts.Count > 0 ? string.Join(", ", distinctFonts.Take(3)) : "Mixed";
            CorelSelectionStatusText.Text =
                $"Loaded {snapshot.TextObjects.Count} selected text objects (Fonts: {fontList}). Click Apply to convert each object independently.";
        }
    }

    private void RunConversion(bool allowUncertainAutoDetect)
    {
        var input = InputTextBox.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            ShowBanner("warning", "No Input Text", "Paste Hindi text or click 'Load Selected Text' from CorelDRAW first.");
            return;
        }

        var srcId = SourceFormatCombo.SelectedValue as string ?? "auto";
        var dstId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;

        var res = _engine.Convert(new ConversionRequest
        {
            InputText = input,
            SourceProfileId = srcId,
            DestinationProfileId = dstId,
            SourceFontNameHint = _loadedFontHint,
            AllowUncertainAutoDetect = allowUncertainAutoDetect
        });

        if (res.Detection != null)
        {
            var topCandidates = string.Join(" | ", res.Detection.Candidates.Select(c => $"{c.DisplayName} ({Math.Round(c.Confidence * 100)}%)"));
            AutoDetectStatusText.Text = string.IsNullOrWhiteSpace(topCandidates)
                ? res.Detection.Summary
                : $"{res.Detection.Summary} Candidates: {topCandidates}";
        }

        if (!res.Success && res.Report.Issues.Any(i => i.Code == "AUTO_DETECT_AMBIGUOUS"))
        {
            var ask = MessageBox.Show(
                $"{res.Detection?.Summary}\n\n" +
                "Because legacy Hindi fonts reuse overlapping character codes, CorelMate does not silently guess.\n\n" +
                $"Would you like to preview conversion using the top match ({res.Detection?.RecommendedDisplayName})?\n" +
                "Click No to choose the exact Source Format manually from the dropdown.",
                "Confirm Source Encoding",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (ask == MessageBoxResult.Yes)
            {
                RunConversion(allowUncertainAutoDetect: true);
            }
            else
            {
                ShowBanner("warning", "Manual Source Selection Recommended", res.Detection?.Summary ?? "Select the exact source font encoding.");
            }
            return;
        }

        OutputTextBox.Text = res.OutputText;
        OutputStatsText.Text = $"{res.OutputText.Length} chars";
        UpdateOutputFontPreview();

        if (!res.Success)
        {
            var errMsg = string.Join(" ", res.Report.Issues.Select(i => i.Message));
            ShowBanner("error", "Conversion Blocked", errMsg);
            return;
        }

        if (res.Report.HasWarnings)
        {
            var details = string.Join(" • ", res.Report.Issues.Select(i =>
                string.IsNullOrWhiteSpace(i.Sample) ? i.Message : $"{i.Message} [{i.Sample}]"));
            ShowBanner("warning",
                $"Converted with Warnings ({res.Report.MappedTokenCount} mapped, {res.Report.UnmappedCharacterCount} unmapped)",
                details);
        }
        else
        {
            var srcName = _engine.Registry.GetById(res.ResolvedSourceProfileId)?.DisplayName ?? res.ResolvedSourceProfileId;
            var dstName = _engine.Registry.GetById(res.ResolvedDestinationProfileId)?.DisplayName ?? res.ResolvedDestinationProfileId;
            ShowBanner("success",
                $"Converted Cleanly: {srcName} → {dstName}",
                $"{res.Report.MappedTokenCount} token(s) mapped via canonical Unicode Devanagari • 0 unmapped characters.");
        }
    }

    private void ShowBanner(string level, string headline, string details)
    {
        ReportBanner.Visibility = Visibility.Visible;
        ReportHeadlineText.Text = headline;
        ReportDetailsText.Text = details;

        if (level == "error")
        {
            ReportBanner.Background = (Brush)FindResource("ModalErrorBg");
            ReportHeadlineText.Foreground = (Brush)FindResource("ModalErrorFg");
        }
        else if (level == "warning")
        {
            ReportBanner.Background = (Brush)FindResource("ModalWarningBg");
            ReportHeadlineText.Foreground = (Brush)FindResource("ModalWarningFg");
        }
        else if (level == "success")
        {
            ReportBanner.Background = (Brush)FindResource("ModalSuccessBg");
            ReportHeadlineText.Foreground = (Brush)FindResource("ModalSuccessFg");
        }
        else
        {
            ReportBanner.Background = (Brush)FindResource("ModalSubtleBg");
            ReportHeadlineText.Foreground = (Brush)FindResource("ModalTextPrimary");
        }
    }

    private void ConvertButton_Click(object sender, RoutedEventArgs e)
    {
        RunConversion(allowUncertainAutoDetect: false);
    }

    private void SwapButton_Click(object sender, RoutedEventArgs e)
    {
        var currentSrc = SourceFormatCombo.SelectedValue as string ?? "auto";
        var currentDst = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;

        if (string.Equals(currentSrc, "auto", StringComparison.OrdinalIgnoreCase))
        {
            // Swap auto -> current destination becomes source, Unicode becomes destination (or Kruti Dev if already Unicode)
            _suppressSelectionEvents = true;
            SourceFormatCombo.SelectedValue = currentDst;
            DestinationFormatCombo.SelectedValue = string.Equals(currentDst, UnicodeDevanagariProfile.ProfileId, StringComparison.OrdinalIgnoreCase)
                ? KrutiDev010Profile.ProfileId
                : UnicodeDevanagariProfile.ProfileId;
            _suppressSelectionEvents = false;
        }
        else
        {
            _suppressSelectionEvents = true;
            SourceFormatCombo.SelectedValue = currentDst;
            DestinationFormatCombo.SelectedValue = currentSrc;
            _suppressSelectionEvents = false;
        }

        if (!string.IsNullOrEmpty(OutputTextBox.Text))
        {
            var prevOut = OutputTextBox.Text;
            InputTextBox.Text = prevOut;
            OutputTextBox.Text = string.Empty;
        }

        _loadedFontHint = null;
        PopulateDestinationFonts();
    }

    private void CopyOutputButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(OutputTextBox.Text))
        {
            ShowBanner("warning", "Nothing to Copy", "Convert some text first before copying.");
            return;
        }

        try
        {
            Clipboard.SetText(OutputTextBox.Text);
            ShowBanner("success", "Copied to Clipboard", $"Copied {OutputTextBox.Text.Length} character(s) to the clipboard.");
        }
        catch (Exception ex)
        {
            ShowBanner("error", "Clipboard Error", ex.Message);
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        InputTextBox.Text = string.Empty;
        OutputTextBox.Text = string.Empty;
        _loadedFontHint = null;
        InputStatsText.Text = "0 chars";
        OutputStatsText.Text = "0 chars";
        AutoDetectStatusText.Text = "Paste Hindi text or load selected CorelDRAW text objects.";
        ReportBanner.Visibility = Visibility.Collapsed;
    }

    private void LoadSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        TryLoadCorelSelection(silentIfEmpty: false);
    }

    private void ApplyToCorelButton_Click(object sender, RoutedEventArgs e)
    {
        var snapshot = CorelDrawTextBridge.ReadSelectedTextObjects();
        if (!snapshot.CorelConnected || !snapshot.HasActiveDocument)
        {
            ShowBanner("warning", "CorelDRAW Not Ready", snapshot.StatusMessage);
            return;
        }

        if (snapshot.TextObjects.Count == 0)
        {
            ShowBanner("warning", "No Text Selected", "Select one or more Hindi text objects in CorelDRAW before applying.");
            return;
        }

        var srcId = SourceFormatCombo.SelectedValue as string ?? "auto";
        var dstId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;
        var dstFont = (DestinationFontCombo.Text ?? string.Empty).Trim();

        // Build validated preview BEFORE touching CorelDRAW
        var previewItems = CorelDrawTextBridge.BuildConversionPreview(
            _engine, snapshot.TextObjects, srcId, dstId, allowUncertainAutoDetect: false);

        var readyCount = previewItems.Count(p => p.CanApply);
        var skippedCount = previewItems.Count - readyCount;

        if (readyCount == 0)
        {
            // Check if blocked solely because of uncertain auto-detect
            var firstNote = previewItems.FirstOrDefault()?.StatusNote ?? "Unable to convert selected text.";
            ShowBanner("warning", "Conversion Preview Blocked",
                $"0 of {previewItems.Count} selected text objects could be converted safely. {firstNote} Select the exact Source Format manually.");
            return;
        }

        // Build concise preview confirmation showing before -> after and destination font
        var sb = new StringBuilder();
        sb.AppendLine($"Apply converted Hindi text to {readyCount} of {previewItems.Count} selected CorelDRAW object(s)?");
        sb.AppendLine($"Destination Font: {dstFont}");
        if (skippedCount > 0)
        {
            sb.AppendLine($"Skipped (left untouched): {skippedCount} object(s)");
        }
        sb.AppendLine();
        foreach (var item in previewItems.Take(5))
        {
            var previewSnippet = item.CanApply
                ? Truncate(item.ConvertedText.Replace("\r", " ").Replace("\n", " "), 42)
                : $"SKIPPED ({item.StatusNote})";
            sb.AppendLine($"• {item.Name} [{item.FontName}] → {previewSnippet}");
        }
        if (previewItems.Count > 5)
        {
            sb.AppendLine($"... and {previewItems.Count - 5} more object(s).");
        }
        sb.AppendLine();
        sb.Append("All changes are grouped into one Undo step (Ctrl+Z).");

        var confirm = MessageBox.Show(
            sb.ToString(),
            "Confirm Apply to CorelDRAW",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        // If 1 object selected and OutputTextBox already holds converted text, allow applying it; otherwise convert per-object
        var singleOverride = snapshot.TextObjects.Count == 1 && !string.IsNullOrEmpty(OutputTextBox.Text)
            ? OutputTextBox.Text
            : null;

        var applyResult = CorelDrawTextBridge.ApplyConvertedTextToSelection(
            _engine, srcId, dstId, dstFont, singleOverride, allowUncertainAutoDetect: false);

        if (applyResult.Success)
        {
            UndoCorelButton.IsEnabled = true;
            var detailLine = applyResult.Details.Count > 0
                ? string.Join(" • ", applyResult.Details.Take(3))
                : "Formatting (size, bold, italic, color, alignment, spacing, position) preserved.";
            ShowBanner(applyResult.WarningCount > 0 || applyResult.SkippedCount > 0 ? "warning" : "success",
                applyResult.Message,
                detailLine);
        }
        else
        {
            ShowBanner("error", "Apply Failed", applyResult.Message);
        }
    }

    private void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        if (CorelDrawTextBridge.UndoLastCorelAction(out var msg))
        {
            UndoCorelButton.IsEnabled = false;
            ShowBanner("info", "Undo Complete", msg);
            TryLoadCorelSelection(silentIfEmpty: true);
        }
        else
        {
            ShowBanner("warning", "Undo Unavailable", msg);
        }
    }

    private void InputTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var text = InputTextBox.Text ?? string.Empty;
        InputStatsText.Text = $"{text.Length} chars";

        if ((SourceFormatCombo.SelectedValue as string) == "auto" && !string.IsNullOrWhiteSpace(text))
        {
            var det = _engine.Detector.Detect(text, _loadedFontHint);
            AutoDetectStatusText.Text = det.Summary;
        }
    }

    private void FormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelectionEvents) return;
        if ((SourceFormatCombo.SelectedValue as string) != "auto")
        {
            var p = _engine.Registry.GetById(SourceFormatCombo.SelectedValue as string ?? string.Empty);
            if (p != null)
            {
                AutoDetectStatusText.Text = $"Manual source selected: {p.DisplayName} ({p.Version}).";
            }
        }
    }

    private void DestinationFormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelectionEvents) return;
        PopulateDestinationFonts();
    }

    private void DestinationFontCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelectionEvents) return;
        Dispatcher.BeginInvoke(new Action(UpdateInstalledFontStatus));
    }

    private void DestinationFontCombo_LostFocus(object sender, RoutedEventArgs e)
    {
        UpdateInstalledFontStatus();
    }

    private void PreviewFontCheck_Changed(object sender, RoutedEventArgs e)
    {
        UpdateOutputFontPreview();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private static string Truncate(string s, int maxLen)
        => s.Length <= maxLen ? s : s.Substring(0, maxLen - 1) + "…";
}
