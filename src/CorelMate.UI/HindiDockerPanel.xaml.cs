using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CorelMate.HindiConverter.Core;
using CorelMate.HindiConverter.Profiles;

namespace CorelMate.UI;

internal sealed class DockerFormatOption
{
    public DockerFormatOption(string id, string label)
    {
        Id = id;
        Label = label;
    }

    public string Id { get; }
    public string Label { get; }
}

public partial class HindiDockerPanel : UserControl
{
    private readonly ConversionEngine _fontMapEngine = new(EncodingRegistry.CreateDefault());
    private readonly ConversionEngine _bilingualEngine = new(EncodingRegistry.CreateWithEnglishPhonetic());
    private readonly HashSet<string> _installedFonts;
    private string? _loadedFontHint;
    private bool _suppressEvents;

    public string Title => "Hindi";
    public string Caption => "Hindi";

    public HindiDockerPanel()
    {
        _installedFonts = LoadInstalledFonts();
        InitializeComponent();
        InitializeDropdowns(preserveSelection: false);
        Loaded += (_, _) => TryLoadCorelSelection(silentIfEmpty: true);
    }

    private bool IsEnglishHindiMode => EnglishHindiModeCheckBox?.IsChecked == true;

    private ConversionEngine ActiveEngine => IsEnglishHindiMode ? _bilingualEngine : _fontMapEngine;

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
        }

        return set;
    }

    private void InitializeDropdowns(bool preserveSelection)
    {
        var prevSrc = SourceFormatCombo.SelectedValue as string;
        var prevDst = DestinationFormatCombo.SelectedValue as string;

        _suppressEvents = true;

        var sourceItems = new List<DockerFormatOption>();
        var destItems = new List<DockerFormatOption>();

        if (IsEnglishHindiMode)
        {
            sourceItems.Add(new DockerFormatOption(EnglishPhoneticProfile.ProfileId, "English (Phonetic)"));
            sourceItems.Add(new DockerFormatOption("auto", "Auto Detect (Hindi)"));
            foreach (var profile in _bilingualEngine.Registry.GetAllProfiles())
            {
                if (profile.Id == EnglishPhoneticProfile.ProfileId || profile.VerificationStatus == VerificationStatus.UnverifiedUnsupported)
                {
                    continue;
                }

                if (profile.SupportsDecode)
                {
                    sourceItems.Add(new DockerFormatOption(profile.Id, profile.DisplayName));
                }

                if (profile.SupportsEncode)
                {
                    destItems.Add(new DockerFormatOption(profile.Id, profile.DisplayName));
                }
            }
            destItems.Add(new DockerFormatOption(EnglishPhoneticProfile.ProfileId, "English (Phonetic)"));

            SourceFormatCombo.ItemsSource = sourceItems;
            DestinationFormatCombo.ItemsSource = destItems;

            var inputText = InputTextBox?.Text ?? string.Empty;
            var hasDevanagari = inputText.Any(UnicodeNormalizer.IsDevanagariChar);
            var hintHindiProfile = !string.IsNullOrWhiteSpace(_loadedFontHint)
                ? _bilingualEngine.Registry.FindByFontName(_loadedFontHint!)
                : null;
            if (hintHindiProfile?.Id == EnglishPhoneticProfile.ProfileId)
            {
                hintHindiProfile = null;
            }

            if (hasDevanagari)
            {
                SourceFormatCombo.SelectedValue = UnicodeDevanagariProfile.ProfileId;
                DestinationFormatCombo.SelectedValue = EnglishPhoneticProfile.ProfileId;
            }
            else if (hintHindiProfile != null)
            {
                SourceFormatCombo.SelectedValue = hintHindiProfile.Id;
                DestinationFormatCombo.SelectedValue = EnglishPhoneticProfile.ProfileId;
            }
            else
            {
                SourceFormatCombo.SelectedValue = EnglishPhoneticProfile.ProfileId;
                DestinationFormatCombo.SelectedValue = preserveSelection && destItems.Any(d => d.Id == prevDst) && prevDst != EnglishPhoneticProfile.ProfileId
                    ? prevDst
                    : UnicodeDevanagariProfile.ProfileId;
            }
        }
        else
        {
            sourceItems.Add(new DockerFormatOption("auto", "Auto Detect"));
            foreach (var profile in _fontMapEngine.Registry.GetAllProfiles())
            {
                if (profile.VerificationStatus == VerificationStatus.UnverifiedUnsupported)
                {
                    continue;
                }

                if (profile.SupportsDecode)
                {
                    sourceItems.Add(new DockerFormatOption(profile.Id, profile.DisplayName));
                }

                if (profile.SupportsEncode)
                {
                    destItems.Add(new DockerFormatOption(profile.Id, profile.DisplayName));
                }
            }

            SourceFormatCombo.ItemsSource = sourceItems;
            DestinationFormatCombo.ItemsSource = destItems;

            SourceFormatCombo.SelectedValue = preserveSelection && sourceItems.Any(s => s.Id == prevSrc)
                ? prevSrc
                : "auto";
            DestinationFormatCombo.SelectedValue = preserveSelection && destItems.Any(d => d.Id == prevDst)
                ? prevDst
                : UnicodeDevanagariProfile.ProfileId;
        }

        _suppressEvents = false;
        PopulateDestinationFonts();
        UpdateOutputFontPreview();
    }

    private void PopulateDestinationFonts()
    {
        var destId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;
        var profile = ActiveEngine.Registry.GetById(destId);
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
            FontInstalledBadge.Foreground = (Brush)FindResource("CorelDockerSuccessFg");
            FontInstalledBadge.ToolTip = $"'{fontName}' is installed on this PC.";
        }
        else
        {
            FontInstalledBadge.Text = "Missing";
            FontInstalledBadge.Foreground = (Brush)FindResource("CorelDockerWarningFg");
            FontInstalledBadge.ToolTip = $"Install '{fontName}' (.ttf) in Windows Fonts for CorelDRAW rendering.";
        }

        UpdateOutputFontPreview();
    }

    private void UpdateOutputFontPreview()
    {
        if (OutputTextBox == null) return;
        var destId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;
        var fontName = (DestinationFontCombo.Text ?? string.Empty).Trim();

        if (destId == EnglishPhoneticProfile.ProfileId)
        {
            OutputTextBox.FontFamily = new FontFamily("Segoe UI");
            return;
        }

        if (PreviewTargetFontCheck.IsChecked == true &&
            !string.IsNullOrWhiteSpace(fontName) &&
            _installedFonts.Contains(fontName))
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
        var snapshot = CorelDrawDockerBridge.ReadSelectedTextObjects();
        if (snapshot.TextObjects.Count == 0)
        {
            _loadedFontHint = null;
            SelectionStatusText.Text = silentIfEmpty
                ? "Select text in CorelDRAW or type below."
                : snapshot.StatusMessage;
            SelectionStatusText.ToolTip = SelectionStatusText.Text;
            return;
        }

        var distinctFonts = snapshot.TextObjects
            .Select(x => x.FontName)
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        _loadedFontHint = distinctFonts.Count == 1 ? distinctFonts[0] : null;

        string loadedText;
        if (snapshot.TextObjects.Count == 1)
        {
            var obj = snapshot.TextObjects[0];
            loadedText = obj.OriginalText;
            var fontDisplay = string.IsNullOrWhiteSpace(obj.FontName) ? "Unknown" : obj.FontName;
            SelectionStatusText.Text = $"{obj.Name} ({fontDisplay})";
        }
        else
        {
            var sb = new StringBuilder();
            for (var i = 0; i < snapshot.TextObjects.Count; i++)
            {
                if (i > 0) sb.AppendLine().AppendLine();
                sb.Append(snapshot.TextObjects[i].OriginalText);
            }

            loadedText = sb.ToString();
            var fontList = distinctFonts.Count > 0 ? string.Join(", ", distinctFonts.Take(2)) : "Mixed";
            SelectionStatusText.Text = $"{snapshot.TextObjects.Count} items ({fontList})";
        }
        SelectionStatusText.ToolTip = SelectionStatusText.Text;

        _suppressEvents = true;
        InputTextBox.Text = loadedText;

        var matchedHindiProfile = !string.IsNullOrWhiteSpace(_loadedFontHint)
            ? _fontMapEngine.Registry.FindByFontName(_loadedFontHint!)
            : null;
        var hasDevanagari = loadedText.Any(UnicodeNormalizer.IsDevanagariChar);

        if (IsEnglishHindiMode)
        {
            if (hasDevanagari)
            {
                SourceFormatCombo.SelectedValue = UnicodeDevanagariProfile.ProfileId;
                if (DestinationFormatCombo.SelectedValue as string == UnicodeDevanagariProfile.ProfileId)
                {
                    DestinationFormatCombo.SelectedValue = EnglishPhoneticProfile.ProfileId;
                }
            }
            else if (matchedHindiProfile != null && matchedHindiProfile.VerificationStatus != VerificationStatus.UnverifiedUnsupported)
            {
                SourceFormatCombo.SelectedValue = matchedHindiProfile.Id;
                if (DestinationFormatCombo.SelectedValue as string == matchedHindiProfile.Id)
                {
                    DestinationFormatCombo.SelectedValue = EnglishPhoneticProfile.ProfileId;
                }
            }
            else
            {
                SourceFormatCombo.SelectedValue = EnglishPhoneticProfile.ProfileId;
                if (DestinationFormatCombo.SelectedValue as string == EnglishPhoneticProfile.ProfileId)
                {
                    DestinationFormatCombo.SelectedValue = UnicodeDevanagariProfile.ProfileId;
                }
            }
        }
        else if (matchedHindiProfile != null && matchedHindiProfile.VerificationStatus != VerificationStatus.UnverifiedUnsupported)
        {
            SourceFormatCombo.SelectedValue = matchedHindiProfile.Id;
        }
        else if (hasDevanagari)
        {
            SourceFormatCombo.SelectedValue = UnicodeDevanagariProfile.ProfileId;
        }

        _suppressEvents = false;
        PopulateDestinationFonts();
        UpdateCounts();
        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
    }

    private void UpdateCounts()
    {
        InputCountText.Text = $"{(InputTextBox.Text ?? string.Empty).Length} chars";
        OutputCountText.Text = $"{(OutputTextBox.Text ?? string.Empty).Length} chars";
    }

    private void RunConversion(bool allowUncertainAutoDetect, bool interactivePrompt)
    {
        var input = InputTextBox.Text ?? string.Empty;
        UpdateCounts();

        if (string.IsNullOrWhiteSpace(input))
        {
            OutputTextBox.Text = string.Empty;
            UpdateCounts();
            SetStatus("normal", IsEnglishHindiMode
                ? "English ↔ Hindi mode — type English/Hinglish → Unicode/Font, or Hindi → English."
                : "Font Map mode — supports Unicode, Kruti Dev 010, DevLys 010, Shree Dev 0714, Shree Lipi.");
            return;
        }

        var engine = ActiveEngine;
        var srcId = SourceFormatCombo.SelectedValue as string ?? "auto";
        var dstId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;

        var res = engine.Convert(new ConversionRequest
        {
            InputText = input,
            SourceProfileId = srcId,
            DestinationProfileId = dstId,
            SourceFontNameHint = _loadedFontHint,
            AllowUncertainAutoDetect = allowUncertainAutoDetect
        });

        if (!res.Success && res.Report.Issues.Any(i => i.Code == "AUTO_DETECT_AMBIGUOUS"))
        {
            var previewRes = engine.Convert(new ConversionRequest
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
                    $"Use top match ({res.Detection?.RecommendedDisplayName})?",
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
                UpdateCounts();
                UpdateOutputFontPreview();

                var topName = engine.Registry.GetById(previewRes.ResolvedSourceProfileId)?.DisplayName ?? previewRes.ResolvedSourceProfileId;
                var targetName = engine.Registry.GetById(previewRes.ResolvedDestinationProfileId)?.DisplayName ?? previewRes.ResolvedDestinationProfileId;
                SetStatus("warning", $"Preview ({topName} → {targetName}) — pick exact 'From' before applying.");
                return;
            }

            SetStatus("warning", "Select exact 'From' encoding.");
            return;
        }

        OutputTextBox.Text = res.OutputText;
        UpdateCounts();
        UpdateOutputFontPreview();

        if (!res.Success)
        {
            SetStatus("error", string.Join(" ", res.Report.Issues.Select(i => i.Message)));
            return;
        }

        var srcName = engine.Registry.GetById(res.ResolvedSourceProfileId)?.DisplayName ?? res.ResolvedSourceProfileId;
        var dstName = engine.Registry.GetById(res.ResolvedDestinationProfileId)?.DisplayName ?? res.ResolvedDestinationProfileId;

        if (res.Report.HasWarnings)
        {
            var detail = string.Join(" • ", res.Report.Issues.Select(i => i.Message));
            SetStatus("warning", $"{srcName} → {dstName} ({res.Report.UnmappedCharacterCount} unmapped) — {detail}", detail);
        }
        else if (srcId == EnglishPhoneticProfile.ProfileId && dstId != UnicodeDevanagariProfile.ProfileId && dstId != EnglishPhoneticProfile.ProfileId && !string.IsNullOrWhiteSpace(res.CanonicalUnicode))
        {
            SetStatus("success", $"Hindi: {Truncate(res.CanonicalUnicode.Replace("\r", " ").Replace("\n", " "), 36)} → {dstName}", res.CanonicalUnicode);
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

        StatusLineText.Foreground = level switch
        {
            "error" => (Brush)FindResource("CorelDockerErrorFg"),
            "warning" => (Brush)FindResource("CorelDockerWarningFg"),
            "success" => (Brush)FindResource("CorelDockerSuccessFg"),
            _ => (Brush)FindResource("CorelDockerTextSecondary")
        };
    }

    private void ModeCheckBox_Click(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(sender, FontMapModeCheckBox))
        {
            FontMapModeCheckBox.IsChecked = true;
            EnglishHindiModeCheckBox.IsChecked = false;
        }
        else
        {
            EnglishHindiModeCheckBox.IsChecked = true;
            FontMapModeCheckBox.IsChecked = false;
        }

        InitializeDropdowns(preserveSelection: true);
        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
    }

    private void LoadSelectionButton_Click(object sender, RoutedEventArgs e)
        => TryLoadCorelSelection(silentIfEmpty: false);

    private void ConvertButton_Click(object sender, RoutedEventArgs e)
        => RunConversion(allowUncertainAutoDetect: false, interactivePrompt: true);

    private void SwapButton_Click(object sender, RoutedEventArgs e)
    {
        var engine = ActiveEngine;
        var currentSrc = SourceFormatCombo.SelectedValue as string ?? "auto";
        var currentDst = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;
        var srcProfile = engine.Registry.GetById(currentSrc);

        _suppressEvents = true;
        if (string.Equals(currentSrc, "auto", StringComparison.OrdinalIgnoreCase) || srcProfile == null || !srcProfile.SupportsEncode)
        {
            SourceFormatCombo.SelectedValue = currentDst;
            DestinationFormatCombo.SelectedValue = IsEnglishHindiMode
                ? (currentDst == EnglishPhoneticProfile.ProfileId ? UnicodeDevanagariProfile.ProfileId : EnglishPhoneticProfile.ProfileId)
                : (currentDst == UnicodeDevanagariProfile.ProfileId ? KrutiDev010Profile.ProfileId : UnicodeDevanagariProfile.ProfileId);
        }
        else
        {
            SourceFormatCombo.SelectedValue = currentDst;
            DestinationFormatCombo.SelectedValue = currentSrc;
        }
        _suppressEvents = false;

        if (!string.IsNullOrEmpty(OutputTextBox.Text))
        {
            _suppressEvents = true;
            InputTextBox.Text = OutputTextBox.Text;
            _suppressEvents = false;
        }

        PopulateDestinationFonts();
        RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _suppressEvents = true;
        InputTextBox.Text = string.Empty;
        OutputTextBox.Text = string.Empty;
        _loadedFontHint = null;
        _suppressEvents = false;
        UpdateCounts();
        SetStatus("normal", "Cleared.");
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(OutputTextBox.Text))
        {
            SetStatus("warning", "Nothing to copy yet.");
            return;
        }

        try
        {
            Clipboard.SetText(OutputTextBox.Text);
            SetStatus("success", "Converted text copied to clipboard.");
        }
        catch (Exception ex)
        {
            SetStatus("error", $"Clipboard error: {ex.Message}");
        }
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        var snapshot = CorelDrawDockerBridge.ReadSelectedTextObjects();
        if (snapshot.TextObjects.Count == 0)
        {
            SetStatus("warning", snapshot.StatusMessage);
            return;
        }

        var engine = ActiveEngine;
        var srcId = SourceFormatCombo.SelectedValue as string ?? "auto";
        var dstId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;
        var dstFont = (DestinationFontCombo.Text ?? string.Empty).Trim();
        var allowUncertainApply = false;

        var previewItems = CorelDrawDockerBridge.BuildConversionPreview(
            engine, snapshot.TextObjects, srcId, dstId, allowUncertainAutoDetect: false);
        var readyCount = previewItems.Count(p => p.CanApply);

        if (readyCount == 0 && string.Equals(srcId, "auto", StringComparison.OrdinalIgnoreCase))
        {
            var uncertainItems = CorelDrawDockerBridge.BuildConversionPreview(
                engine, snapshot.TextObjects, srcId, dstId, allowUncertainAutoDetect: true);
            if (uncertainItems.Any(p => p.CanApply))
            {
                var topId = uncertainItems.First(p => p.CanApply).ResolvedSourceProfileId;
                var topName = engine.Registry.GetById(topId)?.DisplayName ?? topId;
                var ask = MessageBox.Show(
                    $"Auto Detect matched '{topName}', though multiple legacy layouts share keys.\n\nApply using '{topName}'?",
                    "Confirm Source Format",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (ask != MessageBoxResult.Yes)
                {
                    SetStatus("warning", "Choose exact 'From' encoding before applying.");
                    return;
                }

                allowUncertainApply = true;
                previewItems = uncertainItems;
                readyCount = previewItems.Count(p => p.CanApply);
            }
        }

        if (readyCount == 0)
        {
            SetStatus("warning", $"Cannot apply safely: {previewItems.FirstOrDefault()?.StatusNote ?? "Check source format."}");
            return;
        }

        var singleOverride = snapshot.TextObjects.Count == 1 && !string.IsNullOrEmpty(OutputTextBox.Text)
            ? OutputTextBox.Text
            : null;

        var result = CorelDrawDockerBridge.ApplyConvertedTextToSelection(
            engine, srcId, dstId, dstFont, singleOverride, allowUncertainApply);

        if (result.Success)
        {
            UndoButton.IsEnabled = true;
            SetStatus(result.WarningCount > 0 || result.SkippedCount > 0 ? "warning" : "success", result.Message);
        }
        else
        {
            SetStatus("error", result.Message);
        }
    }

    private void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        if (CorelDrawDockerBridge.UndoLastCorelAction(out var msg))
        {
            UndoButton.IsEnabled = false;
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
        => UpdateInstalledFontStatus();

    private void PreviewTargetFontCheck_Changed(object sender, RoutedEventArgs e)
        => UpdateOutputFontPreview();

    private static string Truncate(string s, int maxLen)
        => s.Length <= maxLen ? s : s.Substring(0, maxLen - 1) + "…";
}
