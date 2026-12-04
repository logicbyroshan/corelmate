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
    private string? _loadedFontHint;
    private bool _suppressEvents;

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
            // Ignore font enumeration errors
        }

        return set;
    }

    private void InitializeDropdowns()
    {
        _suppressEvents = true;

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

            if (profile.SupportsDecode)
            {
                sourceItems.Add(new FormatOptionItem(profile.Id, profile.DisplayName));
            }

            if (profile.SupportsEncode)
            {
                destItems.Add(new FormatOptionItem(profile.Id, profile.DisplayName));
            }
        }

        SourceFormatCombo.ItemsSource = sourceItems;
        SourceFormatCombo.SelectedValue = "auto";

        DestinationFormatCombo.ItemsSource = destItems;
        DestinationFormatCombo.SelectedValue = UnicodeDevanagariProfile.ProfileId;

        _suppressEvents = false;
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
            FontInstalledBadge.ToolTip = $"'{fontName}' is installed.";
        }
        else
        {
            FontInstalledBadge.Text = "Missing";
            FontInstalledBadge.Foreground = (Brush)FindResource("ModalWarningFg");
            FontInstalledBadge.ToolTip = $"Install '{fontName}' (.ttf) in Windows Fonts to preview & render in CorelDRAW.";
        }

        UpdateOutputFontPreview();
    }

    private void UpdateOutputFontPreview()
    {
        if (OutputTextBox == null) return;
        var fontName = (DestinationFontCombo.Text ?? string.Empty).Trim();

        if (!string.IsNullOrWhiteSpace(fontName) && _installedFonts.Contains(fontName))
        {
            OutputTextBox.FontFamily = new FontFamily(fontName);
        }
        else
        {
            OutputTextBox.FontFamily = new FontFamily("Segoe UI");
        }
    }

    private void TryLoadCorelSelection(bool silentIfEmpty)
    {
        var snapshot = CorelDrawTextBridge.ReadSelectedTextObjects();
        if (snapshot.TextObjects.Count == 0)
        {
            _loadedFontHint = null;
            CorelSelectionStatusText.Text = silentIfEmpty
                ? "Select text in CorelDRAW or type/paste text below."
                : snapshot.StatusMessage;
            return;
        }

        var distinctFonts = snapshot.TextObjects
            .Select(x => x.FontName)
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        _loadedFontHint = distinctFonts.Count == 1 ? distinctFonts[0] : null;

        _suppressEvents = true;
        if (snapshot.TextObjects.Count == 1)
        {
            var obj = snapshot.TextObjects[0];
            InputTextBox.Text = obj.OriginalText;
            var fontDisplay = string.IsNullOrWhiteSpace(obj.FontName) ? "Unknown" : obj.FontName;
            CorelSelectionStatusText.Text = $"Selected: {obj.Name} ({fontDisplay})";

            var byFont = _engine.Registry.FindByFontName(obj.FontName);
            if (byFont != null && byFont.VerificationStatus == VerificationStatus.UnverifiedUnsupported)
            {
                SetStatus("warning", byFont.VerificationNotes);
            }
            else if (byFont != null)
            {
                SourceFormatCombo.SelectedValue = byFont.Id;
            }
        }
        else
        {
            var sb = new StringBuilder();
            for (var i = 0; i < snapshot.TextObjects.Count; i++)
            {
                if (i > 0) sb.AppendLine().AppendLine();
                sb.Append(snapshot.TextObjects[i].OriginalText);
            }
            InputTextBox.Text = sb.ToString();
            var fontList = distinctFonts.Count > 0 ? string.Join(", ", distinctFonts.Take(2)) : "Mixed";
            CorelSelectionStatusText.Text = $"Selected: {snapshot.TextObjects.Count} objects ({fontList})";
        }
        _suppressEvents = false;

        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
    }

    private void RunConversion(bool allowUncertainAutoDetect, bool interactivePrompt)
    {
        var input = InputTextBox.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            OutputTextBox.Text = string.Empty;
            SetStatus("normal", "Ready — supports Unicode Hindi, Kruti Dev 010, DevLys 010, Shree Dev 0714, and Shree Lipi.");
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

        if (!res.Success && res.Report.Issues.Any(i => i.Code == "AUTO_DETECT_AMBIGUOUS"))
        {
            // Compute a live preview using top candidate even when overlapping layouts (e.g. Kruti Dev 010 / DevLys 010) tie
            var previewRes = _engine.Convert(new ConversionRequest
            {
                InputText = input,
                SourceProfileId = srcId,
                DestinationProfileId = dstId,
                SourceFontNameHint = _loadedFontHint,
                AllowUncertainAutoDetect = true
            });

            if (interactivePrompt)
            {
                var ask = MessageBox.Show(
                    $"{res.Detection?.Summary}\n\n" +
                    $"Apply conversion using top match ({res.Detection?.RecommendedDisplayName})?",
                    "Confirm Source Format",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (ask == MessageBoxResult.Yes)
                {
                    RunConversion(allowUncertainAutoDetect: true, interactivePrompt: false);
                    return;
                }
            }

            if (previewRes.Success)
            {
                OutputTextBox.Text = previewRes.OutputText;
                UpdateOutputFontPreview();
                var topName = _engine.Registry.GetById(previewRes.ResolvedSourceProfileId)?.DisplayName ?? previewRes.ResolvedSourceProfileId;
                var targetName = _engine.Registry.GetById(previewRes.ResolvedDestinationProfileId)?.DisplayName ?? previewRes.ResolvedDestinationProfileId;
                var altNames = res.Detection?.Candidates
                    .Skip(1)
                    .Take(2)
                    .Select(c => c.DisplayName)
                    .ToList();
                var altText = altNames != null && altNames.Count > 0 ? $" (or {string.Join(" / ", altNames)})" : string.Empty;
                SetStatus("warning", $"Preview: {topName}{altText} → {targetName} — select exact 'From' before applying.");
                return;
            }

            SetStatus("warning", "Select exact 'From' format (Kruti Dev 010, DevLys 010, Shree Dev 0714, Shree Lipi, or Unicode).");
            return;
        }

        OutputTextBox.Text = res.OutputText;
        UpdateOutputFontPreview();

        if (!res.Success)
        {
            var errMsg = string.Join(" ", res.Report.Issues.Select(i => i.Message));
            SetStatus("error", errMsg);
            return;
        }

        var srcName = _engine.Registry.GetById(res.ResolvedSourceProfileId)?.DisplayName ?? res.ResolvedSourceProfileId;
        var dstName = _engine.Registry.GetById(res.ResolvedDestinationProfileId)?.DisplayName ?? res.ResolvedDestinationProfileId;

        if (res.Report.HasWarnings)
        {
            var detail = string.Join(" • ", res.Report.Issues.Select(i => i.Message));
            SetStatus("warning", $"{srcName} → {dstName} ({res.Report.UnmappedCharacterCount} unmapped) — {detail}", detail);
        }
        else
        {
            SetStatus("success", $"{srcName} → {dstName} ({res.Report.MappedTokenCount} mapped)");
        }
    }

    private void SetStatus(string level, string text, string? tooltip = null)
    {
        StatusLineText.Text = text;
        StatusLineText.ToolTip = tooltip ?? text;

        if (level == "error")
        {
            StatusLineText.Foreground = (Brush)FindResource("ModalErrorFg");
        }
        else if (level == "warning")
        {
            StatusLineText.Foreground = (Brush)FindResource("ModalWarningFg");
        }
        else if (level == "success")
        {
            StatusLineText.Foreground = (Brush)FindResource("ModalSuccessFg");
        }
        else
        {
            StatusLineText.Foreground = (Brush)FindResource("ModalTextSecondary");
        }
    }

    private void ConvertButton_Click(object sender, RoutedEventArgs e)
    {
        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: true);
    }

    private void SwapButton_Click(object sender, RoutedEventArgs e)
    {
        var currentSrc = SourceFormatCombo.SelectedValue as string ?? "auto";
        var currentDst = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;

        var srcProfile = _engine.Registry.GetById(currentSrc);
        var dstProfile = _engine.Registry.GetById(currentDst);

        _suppressEvents = true;
        if (string.Equals(currentSrc, "auto", StringComparison.OrdinalIgnoreCase) || srcProfile == null || !srcProfile.SupportsEncode)
        {
            SourceFormatCombo.SelectedValue = currentDst;
            DestinationFormatCombo.SelectedValue = string.Equals(currentDst, UnicodeDevanagariProfile.ProfileId, StringComparison.OrdinalIgnoreCase)
                ? KrutiDev010Profile.ProfileId
                : UnicodeDevanagariProfile.ProfileId;
        }
        else if (dstProfile != null && dstProfile.SupportsDecode)
        {
            SourceFormatCombo.SelectedValue = currentDst;
            DestinationFormatCombo.SelectedValue = currentSrc;
        }

        if (!string.IsNullOrEmpty(OutputTextBox.Text))
        {
            InputTextBox.Text = OutputTextBox.Text;
            OutputTextBox.Text = string.Empty;
        }
        _suppressEvents = false;

        _loadedFontHint = null;
        PopulateDestinationFonts();
        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
    }

    private void CopyOutputButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(OutputTextBox.Text))
        {
            SetStatus("warning", "Nothing to copy yet.");
            return;
        }

        try
        {
            Clipboard.SetText(OutputTextBox.Text);
            SetStatus("success", $"Copied {OutputTextBox.Text.Length} character(s) to clipboard.");
        }
        catch (Exception ex)
        {
            SetStatus("error", ex.Message);
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _suppressEvents = true;
        InputTextBox.Text = string.Empty;
        OutputTextBox.Text = string.Empty;
        _suppressEvents = false;
        _loadedFontHint = null;
        SetStatus("normal", "Cleared.");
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
            SetStatus("warning", snapshot.StatusMessage);
            return;
        }

        if (snapshot.TextObjects.Count == 0)
        {
            SetStatus("warning", "Select one or more text objects in CorelDRAW first.");
            return;
        }

        var srcId = SourceFormatCombo.SelectedValue as string ?? "auto";
        var dstId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;
        var dstFont = (DestinationFontCombo.Text ?? string.Empty).Trim();

        var allowUncertainApply = false;
        var previewItems = CorelDrawTextBridge.BuildConversionPreview(
            _engine, snapshot.TextObjects, srcId, dstId, allowUncertainAutoDetect: false);

        var readyCount = previewItems.Count(p => p.CanApply);
        var skippedCount = previewItems.Count - readyCount;

        if (readyCount == 0 && string.Equals(srcId, "auto", StringComparison.OrdinalIgnoreCase))
        {
            var uncertainItems = CorelDrawTextBridge.BuildConversionPreview(
                _engine, snapshot.TextObjects, srcId, dstId, allowUncertainAutoDetect: true);
            if (uncertainItems.Any(p => p.CanApply))
            {
                var sample = uncertainItems.First(p => p.CanApply);
                var sampleSrcName = _engine.Registry.GetById(sample.ResolvedSourceProfileId)?.DisplayName ?? sample.ResolvedSourceProfileId;
                var confirmAuto = MessageBox.Show(
                    $"Multiple legacy layouts share similar keys (best match: {sampleSrcName}).\n\n" +
                    $"Apply conversion using {sampleSrcName}?",
                    "Confirm Source Format",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (confirmAuto != MessageBoxResult.Yes)
                {
                    SetStatus("warning", "Select the exact 'From' format before applying.");
                    return;
                }

                allowUncertainApply = true;
                previewItems = uncertainItems;
                readyCount = previewItems.Count(p => p.CanApply);
                skippedCount = previewItems.Count - readyCount;
            }
        }

        if (readyCount == 0)
        {
            var firstNote = previewItems.FirstOrDefault()?.StatusNote ?? "Select the exact 'From' format.";
            SetStatus("warning", $"Cannot apply safely: {firstNote}");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Apply converted text to {readyCount} of {previewItems.Count} selected object(s)?");
        sb.AppendLine($"Target Font: {dstFont}");
        if (skippedCount > 0) sb.AppendLine($"Skipped: {skippedCount}");
        sb.AppendLine();

        foreach (var item in previewItems.Take(5))
        {
            var snippet = item.CanApply
                ? Truncate(item.ConvertedText.Replace("\r", " ").Replace("\n", " "), 38)
                : $"SKIPPED ({item.StatusNote})";
            sb.AppendLine($"• {item.Name}: {snippet}");
        }
        sb.AppendLine();
        sb.Append("Undoable in one step (Ctrl+Z).");

        var confirm = MessageBox.Show(sb.ToString(), "Apply to CorelDRAW", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        var singleOverride = snapshot.TextObjects.Count == 1 && !string.IsNullOrEmpty(OutputTextBox.Text)
            ? OutputTextBox.Text
            : null;

        var applyResult = CorelDrawTextBridge.ApplyConvertedTextToSelection(
            _engine, srcId, dstId, dstFont, singleOverride, allowUncertainAutoDetect: allowUncertainApply);

        if (applyResult.Success)
        {
            UndoCorelButton.IsEnabled = true;
            SetStatus(applyResult.WarningCount > 0 || applyResult.SkippedCount > 0 ? "warning" : "success", applyResult.Message);
        }
        else
        {
            SetStatus("error", applyResult.Message);
        }
    }

    private void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        if (CorelDrawTextBridge.UndoLastCorelAction(out var msg))
        {
            UndoCorelButton.IsEnabled = false;
            SetStatus("normal", msg);
            TryLoadCorelSelection(silentIfEmpty: true);
        }
        else
        {
            SetStatus("warning", msg);
        }
    }

    private void InputTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressEvents) return;
        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
    }

    private void FormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
    }

    private void DestinationFormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        PopulateDestinationFonts();
        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
    }

    private void DestinationFontCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        Dispatcher.BeginInvoke(new Action(UpdateInstalledFontStatus));
    }

    private void DestinationFontCombo_LostFocus(object sender, RoutedEventArgs e)
    {
        UpdateInstalledFontStatus();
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
