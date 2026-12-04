using System.Collections.Generic;
using System.Linq;

namespace CorelMate.HindiConverter.Core;

public static class ValidationEngine
{
    public static void ValidateInput(string input, EncodingProfile sourceProfile, ConversionReport report)
    {
        if (string.IsNullOrEmpty(input))
        {
            return;
        }

        // Detect Windows Symbol PUA encoding (e.g. Symbol-encoded Abbasi variants 0xF020..0xF0FF)
        var puaChars = input.Where(c => c >= '\uF020' && c <= '\uF0FF').Distinct().Take(6).ToList();
        if (puaChars.Count > 0)
        {
            report.HasWarnings = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Warning,
                "SYMBOL_PUA_DETECTED",
                "Input contains Windows Symbol Private-Use characters (U+F020–U+F0FF), typical of symbol-encoded legacy variants (such as older Abbasi numeric fonts). These glyphs are preserved unchanged and require a verified symbol-PUA profile.",
                string.Join(", ", puaChars.Select(c => $"U+{(int)c:X4}"))));
        }

        if (sourceProfile.VerificationStatus == VerificationStatus.UnverifiedUnsupported)
        {
            report.HasError = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Error,
                "UNSUPPORTED_SOURCE_PROFILE",
                $"Source profile '{sourceProfile.DisplayName}' is not verified for decoding. Conversion was stopped to prevent corrupted Hindi output."));
        }
        else if (sourceProfile.VerificationStatus == VerificationStatus.VerifiedPartial)
        {
            report.HasWarnings = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Warning,
                "PARTIAL_SOURCE_PROFILE",
                $"Source profile '{sourceProfile.DisplayName}' has partial verification coverage: {sourceProfile.VerificationNotes}"));
        }
    }

    public static void ValidateDestinationProfile(EncodingProfile destinationProfile, ConversionReport report)
    {
        if (destinationProfile.VerificationStatus == VerificationStatus.UnverifiedUnsupported)
        {
            report.HasError = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Error,
                "UNSUPPORTED_DESTINATION_PROFILE",
                $"Destination profile '{destinationProfile.DisplayName}' is not verified for encoding. Conversion was stopped to prevent corrupted Hindi output."));
        }
        else if (destinationProfile.VerificationStatus == VerificationStatus.VerifiedPartial)
        {
            report.HasWarnings = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Warning,
                "PARTIAL_DESTINATION_PROFILE",
                $"Destination profile '{destinationProfile.DisplayName}' has partial verification coverage: {destinationProfile.VerificationNotes}"));
        }
    }

    public static void ValidateOutput(
        string canonicalUnicode,
        string finalOutput,
        EncodingProfile destinationProfile,
        ConversionReport report)
    {
        // Check for leaked internal markers
        if (finalOutput.Contains(MatraReordering.InternalShortIMarker) ||
            finalOutput.Contains(MatraReordering.InternalShortIAnusvaraMarker) ||
            finalOutput.Contains(MatraReordering.InternalRephMarker))
        {
            report.HasWarnings = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Warning,
                "UNRESOLVED_REORDER_MARKER",
                "An internal matra/reph reordering marker could not be resolved cleanly. Verify the source encoding matches the input text."));
        }

        // Check for orphaned matras in canonical Unicode
        if (!string.IsNullOrEmpty(canonicalUnicode))
        {
            var orphaned = new List<string>();
            for (var i = 0; i < canonicalUnicode.Length; i++)
            {
                var ch = canonicalUnicode[i];
                if (ch >= '\u093E' && ch <= '\u094C') // dependent vowel matra
                {
                    if (i == 0 || (!UnicodeNormalizer.IsDevanagariConsonant(canonicalUnicode[i - 1]) && canonicalUnicode[i - 1] != '\u093C'))
                    {
                        var desc = $"U+{(int)ch:X4} at index {i}";
                        if (orphaned.Count < 5) orphaned.Add(desc);
                    }
                }
            }

            if (orphaned.Count > 0)
            {
                report.HasWarnings = true;
                report.Issues.Add(new ConversionIssue(
                    ConversionIssueSeverity.Warning,
                    "ORPHANED_MATRA",
                    "One or more dependent vowel matras appeared without a preceding consonant. Check if the selected source encoding is correct.",
                    string.Join(", ", orphaned)));
            }
        }

        // If destination is a legacy profile, check whether any Devanagari Unicode characters remained unencoded
        if (!destinationProfile.IsUnicode && !string.IsNullOrEmpty(finalOutput))
        {
            var leftoverDev = finalOutput.Where(UnicodeNormalizer.IsDevanagariChar).Distinct().Take(8).ToList();
            if (leftoverDev.Count > 0)
            {
                report.HasWarnings = true;
                report.Issues.Add(new ConversionIssue(
                    ConversionIssueSeverity.Warning,
                    "UNENCODED_DEVANAGARI_PRESERVED",
                    $"Some Devanagari characters have no verified mapping in '{destinationProfile.DisplayName}' and were preserved verbatim rather than deleted.",
                    string.Join(", ", leftoverDev.Select(c => $"'{c}' (U+{(int)c:X4})"))));
            }
        }

        if (report.UnmappedCharacterCount > 0)
        {
            report.HasWarnings = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Warning,
                "UNMAPPED_CHARACTERS",
                $"{report.UnmappedCharacterCount} unsupported or unmapped character(s) were preserved verbatim.",
                string.Join(", ", report.UnmappedCharacters.Take(8))));
        }

        if (report.AmbiguousMappingCount > 0)
        {
            report.HasWarnings = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Info,
                "AMBIGUOUS_MAPPINGS",
                $"{report.AmbiguousMappingCount} character mapping(s) have known visual/encoding ambiguity in legacy fonts; review the converted text carefully."));
        }
    }
}
