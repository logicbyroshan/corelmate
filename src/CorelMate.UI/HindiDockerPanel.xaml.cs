using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
    private readonly Dictionary<string, string> _wordOverrides = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _installedFonts;
    private string? _loadedFontHint;
    private bool _suppressEvents;

    // Active word state for Google Input Tools–style word correction strip
    private string _activeSourceWord = string.Empty;
    private bool _activeSuggestionIsOutputEdit;
    private int _activeOutputWordStart;
    private int _activeOutputWordLength;
    private List<string> _currentCandidates = new();

    public string Title => "Hindi";
    public string Caption => "Hindi";

    public HindiDockerPanel()
    {
        _installedFonts = LoadInstalledFonts();
        LoadWordOverrides();
        InitializeComponent();
        InitializeDropdowns(preserveSelection: false);
        Loaded += (_, _) => TryLoadCorelSelection(silentIfEmpty: true);
    }

    private bool IsEnglishHindiMode => EnglishHindiModeCheckBox?.IsChecked == true;

    private ConversionEngine ActiveEngine => IsEnglishHindiMode ? _bilingualEngine : _fontMapEngine;

    private static string OverridesFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CorelMate",
        "hindi_word_overrides.txt");

    private void LoadWordOverrides()
    {
        try
        {
            var path = OverridesFilePath;
            if (!File.Exists(path)) return;
            foreach (var rawLine in File.ReadAllLines(path, Encoding.UTF8))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#", StringComparison.Ordinal)) continue;
                var eq = line.IndexOf('=');
                if (eq <= 0 || eq >= line.Length - 1) continue;
                var key = line.Substring(0, eq).Trim();
                var val = line.Substring(eq + 1).Trim();
                if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                {
                    _wordOverrides[key] = val;
                }
            }
        }
        catch
        {
        }
    }

    private void SaveWordOverrides()
    {
        try
        {
            var path = OverridesFilePath;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var lines = _wordOverrides.Select(kvp => $"{kvp.Key}={kvp.Value}");
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
        }
        catch
        {
        }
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
            _suppressEvents = true;
            OutputTextBox.Text = string.Empty;
            _suppressEvents = false;
            UpdateCounts();
            HideWordSuggestions();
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
            AllowUncertainAutoDetect = allowUncertainAutoDetect,
            WordOverrides = _wordOverrides
        });

        if (!res.Success && res.Report.Issues.Any(i => i.Code == "AUTO_DETECT_AMBIGUOUS"))
        {
            var previewRes = engine.Convert(new ConversionRequest
            {
                InputText = input,
                SourceProfileId = srcId,
                DestinationProfileId = dstId,
                SourceFontNameHint = _loadedFontHint,
                AllowUncertainAutoDetect = true,
                WordOverrides = _wordOverrides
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
                _suppressEvents = true;
                OutputTextBox.Text = previewRes.OutputText;
                _suppressEvents = false;
                UpdateCounts();
                UpdateOutputFontPreview();

                var topName = engine.Registry.GetById(previewRes.ResolvedSourceProfileId)?.DisplayName ?? previewRes.ResolvedSourceProfileId;
                var targetName = engine.Registry.GetById(previewRes.ResolvedDestinationProfileId)?.DisplayName ?? previewRes.ResolvedDestinationProfileId;
                SetStatus("warning", $"Preview ({topName} → {targetName}) — pick exact 'From' before applying.");
                UpdateWordSuggestionsFromInput();
                return;
            }

            SetStatus("warning", "Select exact 'From' encoding.");
            HideWordSuggestions();
            return;
        }

        _suppressEvents = true;
        OutputTextBox.Text = res.OutputText;
        _suppressEvents = false;
        UpdateCounts();
        UpdateOutputFontPreview();

        if (!res.Success)
        {
            SetStatus("error", string.Join(" ", res.Report.Issues.Select(i => i.Message)));
            HideWordSuggestions();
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

        UpdateWordSuggestionsFromInput();
    }

    private void UpdateWordSuggestionsFromInput()
    {
        if (WordSuggestionsBorder == null || SuggestionsWrapPanel == null) return;

        var srcId = SourceFormatCombo.SelectedValue as string ?? "auto";
        if (!IsEnglishHindiMode || srcId != EnglishPhoneticProfile.ProfileId)
        {
            HideWordSuggestions();
            return;
        }

        var text = InputTextBox.Text ?? string.Empty;
        var caret = Math.Max(0, Math.Min(InputTextBox.CaretIndex, text.Length));
        var word = ExtractAsciiWordAroundCaret(text, caret);
        if (string.IsNullOrEmpty(word))
        {
            HideWordSuggestions();
            return;
        }

        var candidates = EnglishPhoneticProfile.GetCandidatesForWord(word, _wordOverrides, maxResults: 6);
        if (candidates.Count == 0)
        {
            HideWordSuggestions();
            return;
        }

        _activeSourceWord = word;
        _activeSuggestionIsOutputEdit = false;
        RenderSuggestionChips($"Word: \"{word}\"", candidates, candidates[0]);
    }

    private void UpdateWordSuggestionsFromOutput()
    {
        if (WordSuggestionsBorder == null || SuggestionsWrapPanel == null) return;

        var dstId = DestinationFormatCombo.SelectedValue as string ?? UnicodeDevanagariProfile.ProfileId;
        if (dstId != UnicodeDevanagariProfile.ProfileId)
        {
            return;
        }

        var text = OutputTextBox.Text ?? string.Empty;
        var caret = Math.Max(0, Math.Min(OutputTextBox.CaretIndex, text.Length));
        if (!TryExtractDevanagariWordAroundCaret(text, caret, out var word, out var start, out var length))
        {
            return;
        }

        var candidates = EnglishPhoneticProfile.GetUnicodeWordVariants(word, maxResults: 6);
        if (candidates.Count <= 1)
        {
            return;
        }

        _activeSourceWord = word;
        _activeSuggestionIsOutputEdit = true;
        _activeOutputWordStart = start;
        _activeOutputWordLength = length;
        RenderSuggestionChips($"Fix word: \"{word}\"", candidates, word);
    }

    private void RenderSuggestionChips(string headerLabel, IReadOnlyList<string> candidates, string currentActive)
    {
        _currentCandidates = new List<string>(candidates);
        ActiveWordLabel.Text = headerLabel;
        SuggestionsWrapPanel.Children.Clear();

        var hoverBg = (Brush)FindResource("CorelDockerSelectedBg");
        var focusBorder = (Brush)FindResource("CorelDockerFocusBorder");
        var normalStyle = (Style)FindResource("DockerSecondaryButtonStyle");

        for (var idx = 0; idx < candidates.Count; idx++)
        {
            var candidate = candidates[idx];
            var btn = new Button
            {
                Content = $"{idx + 1}. {candidate}",
                Tag = candidate,
                Height = 22,
                Padding = new Thickness(7, 0, 7, 0),
                Margin = new Thickness(0, 2, 4, 2),
                Style = normalStyle,
                ToolTip = $"Click or press Alt+{idx + 1} to use '{candidate}'"
            };

            if (string.Equals(candidate, currentActive, StringComparison.Ordinal))
            {
                btn.Background = hoverBg;
                btn.BorderBrush = focusBorder;
            }

            btn.Click += SuggestionChip_Click;
            SuggestionsWrapPanel.Children.Add(btn);
        }

        WordSuggestionsBorder.Visibility = Visibility.Visible;
    }

    private void HideWordSuggestions()
    {
        if (WordSuggestionsBorder == null) return;
        WordSuggestionsBorder.Visibility = Visibility.Collapsed;
        SuggestionsWrapPanel.Children.Clear();
        _currentCandidates.Clear();
        _activeSourceWord = string.Empty;
    }

    private void ApplyCandidateChoice(string chosenCandidate)
    {
        if (string.IsNullOrWhiteSpace(chosenCandidate)) return;

        if (_activeSuggestionIsOutputEdit)
        {
            var text = OutputTextBox.Text ?? string.Empty;
            if (_activeOutputWordStart >= 0 && _activeOutputWordStart + _activeOutputWordLength <= text.Length)
            {
                _suppressEvents = true;
                OutputTextBox.Text = text.Substring(0, _activeOutputWordStart) +
                                     chosenCandidate +
                                     text.Substring(_activeOutputWordStart + _activeOutputWordLength);
                _suppressEvents = false;
                UpdateCounts();
                SetStatus("success", $"Updated '{_activeSourceWord}' → '{chosenCandidate}'.");
            }
            UpdateWordSuggestionsFromOutput();
            return;
        }

        if (!string.IsNullOrEmpty(_activeSourceWord))
        {
            _wordOverrides[_activeSourceWord] = chosenCandidate;
            SaveWordOverrides();
            RunConversion(allowUncertainAutoDetect: false, interactivePrompt: false);
            SetStatus("success", $"'{_activeSourceWord}' → '{chosenCandidate}' saved.");
        }
    }

    private void SuggestionChip_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string chosen)
        {
            ApplyCandidateChoice(chosen);
        }
    }

    private static string ExtractAsciiWordAroundCaret(string text, int caret)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        var probe = caret;
        if (probe >= text.Length) probe = text.Length - 1;
        // If caret sits right after a completed word before whitespace, step back onto that word
        while (probe > 0 && !IsAsciiLetter(text[probe]))
        {
            probe--;
        }

        if (probe < 0 || !IsAsciiLetter(text[probe])) return string.Empty;

        var start = probe;
        while (start > 0 && IsAsciiLetter(text[start - 1])) start--;
        var end = probe;
        while (end + 1 < text.Length && IsAsciiLetter(text[end + 1])) end++;

        return text.Substring(start, end - start + 1);
    }

    private static bool TryExtractDevanagariWordAroundCaret(string text, int caret, out string word, out int start, out int length)
    {
        word = string.Empty;
        start = 0;
        length = 0;
        if (string.IsNullOrEmpty(text)) return false;

        var probe = caret >= text.Length ? text.Length - 1 : caret;
        if (probe < 0) return false;
        if (!IsDevanagariChar(text[probe]) && probe > 0 && IsDevanagariChar(text[probe - 1]))
        {
            probe--;
        }
        if (!IsDevanagariChar(text[probe])) return false;

        start = probe;
        while (start > 0 && IsDevanagariChar(text[start - 1])) start--;
        var end = probe;
        while (end + 1 < text.Length && IsDevanagariChar(text[end + 1])) end++;

        length = end - start + 1;
        word = text.Substring(start, length);
        return true;
    }

    private static bool IsAsciiLetter(char ch)
        => (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z');

    private static bool IsDevanagariChar(char ch)
        => (ch >= '\u0900' && ch <= '\u097F');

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
        HideWordSuggestions();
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
            engine, snapshot.TextObjects, srcId, dstId, allowUncertainAutoDetect: false, _wordOverrides);
        var readyCount = previewItems.Count(p => p.CanApply);

        if (readyCount == 0 && string.Equals(srcId, "auto", StringComparison.OrdinalIgnoreCase))
        {
            var uncertainItems = CorelDrawDockerBridge.BuildConversionPreview(
                engine, snapshot.TextObjects, srcId, dstId, allowUncertainAutoDetect: true, _wordOverrides);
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
            engine, srcId, dstId, dstFont, singleOverride, allowUncertainApply, _wordOverrides);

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

    private void InputTextBox_SelectionChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents) return;
        UpdateWordSuggestionsFromInput();
    }

    private void OutputTextBox_SelectionChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents) return;
        UpdateWordSuggestionsFromOutput();
    }

    private void InputTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Alt && _currentCandidates.Count > 0)
        {
            var key = e.SystemKey != Key.None ? e.SystemKey : e.Key;
            var index = key switch
            {
                Key.D1 => 0, Key.D2 => 1, Key.D3 => 2, Key.D4 => 3, Key.D5 => 4, Key.D6 => 5,
                Key.NumPad1 => 0, Key.NumPad2 => 1, Key.NumPad3 => 2, Key.NumPad4 => 3, Key.NumPad5 => 4, Key.NumPad6 => 5,
                _ => -1
            };
            if (index >= 0 && index < _currentCandidates.Count)
            {
                ApplyCandidateChoice(_currentCandidates[index]);
                e.Handled = true;
            }
        }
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
