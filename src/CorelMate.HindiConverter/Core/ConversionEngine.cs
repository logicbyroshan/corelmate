using System;

namespace CorelMate.HindiConverter.Core;

/// <summary>
/// Canonical intermediate-representation Hindi encoding conversion engine:
/// Source Text -> Identify Source Encoding -> Decode to Canonical Unicode ->
/// Normalize Unicode -> Apply Devanagari Conjunct/Matra Rules ->
/// Encode Destination Format -> Validate -> Output + Loss-Aware Report.
///
/// Legacy-to-legacy conversions ALWAYS route through Canonical Unicode Devanagari.
/// </summary>
public sealed class ConversionEngine
{
    private readonly EncodingRegistry _registry;
    private readonly AutoDetector _detector;

    public ConversionEngine(EncodingRegistry? registry = null)
    {
        _registry = registry ?? EncodingRegistry.CreateDefault();
        _detector = new AutoDetector(_registry);
    }

    public EncodingRegistry Registry => _registry;
    public AutoDetector Detector => _detector;

    public ConversionResult Convert(ConversionRequest request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        var input = request.InputText ?? string.Empty;
        var report = new ConversionReport { InputLength = input.Length };
        var result = new ConversionResult { Report = report };

        // 1. Identify Source Encoding
        var sourceId = (request.SourceProfileId ?? "auto").Trim();
        if (string.Equals(sourceId, "auto", StringComparison.OrdinalIgnoreCase))
        {
            var detection = _detector.Detect(input, request.SourceFontNameHint);
            result.Detection = detection;

            if (string.IsNullOrWhiteSpace(detection.RecommendedProfileId))
            {
                report.HasError = true;
                report.Issues.Add(new ConversionIssue(
                    ConversionIssueSeverity.Error,
                    "AUTO_DETECT_FAILED",
                    detection.Summary));
                result.Success = false;
                result.OutputText = input;
                return result;
            }

            if (detection.IsAmbiguous && !request.AllowUncertainAutoDetect)
            {
                report.HasWarnings = true;
                report.Issues.Add(new ConversionIssue(
                    ConversionIssueSeverity.Warning,
                    "AUTO_DETECT_AMBIGUOUS",
                    detection.Summary));
                result.ResolvedSourceProfileId = detection.RecommendedProfileId!;
                result.ResolvedDestinationProfileId = request.DestinationProfileId;
                result.Success = false;
                result.OutputText = input;
                return result;
            }

            sourceId = detection.RecommendedProfileId!;
        }

        var sourceProfile = _registry.GetById(sourceId);
        var destinationProfile = _registry.GetById(request.DestinationProfileId);

        if (sourceProfile == null)
        {
            report.HasError = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Error,
                "UNKNOWN_SOURCE_PROFILE",
                $"Source encoding profile '{sourceId}' is not registered."));
            result.Success = false;
            result.OutputText = input;
            return result;
        }

        if (destinationProfile == null)
        {
            report.HasError = true;
            report.Issues.Add(new ConversionIssue(
                ConversionIssueSeverity.Error,
                "UNKNOWN_DESTINATION_PROFILE",
                $"Destination encoding profile '{request.DestinationProfileId}' is not registered."));
            result.Success = false;
            result.OutputText = input;
            return result;
        }

        report.SourceProfileId = sourceProfile.Id;
        report.DestinationProfileId = destinationProfile.Id;
        result.ResolvedSourceProfileId = sourceProfile.Id;
        result.ResolvedDestinationProfileId = destinationProfile.Id;

        // 2. Validate Source & Destination Profiles
        ValidationEngine.ValidateInput(input, sourceProfile, report);
        ValidationEngine.ValidateDestinationProfile(destinationProfile, report);
        if (report.HasError)
        {
            result.Success = false;
            result.OutputText = input;
            return result;
        }

        if (string.IsNullOrEmpty(input))
        {
            result.Success = true;
            result.OutputText = string.Empty;
            result.CanonicalUnicode = string.Empty;
            return result;
        }

        // Same-profile short-circuit with canonical normalization for Unicode
        if (string.Equals(sourceProfile.Id, destinationProfile.Id, StringComparison.OrdinalIgnoreCase))
        {
            var normalized = sourceProfile.IsUnicode ? UnicodeNormalizer.NormalizeToCanonical(input) : input;
            result.CanonicalUnicode = sourceProfile.IsUnicode ? normalized : DecodeToCanonicalUnicode(input, sourceProfile, report);
            result.OutputText = normalized;
            report.OutputLength = normalized.Length;
            result.Success = true;
            return result;
        }

        // 3. Decode Source -> Canonical Unicode Devanagari Intermediate Representation
        string canonical;
        if (string.Equals(sourceProfile.Id, Profiles.EnglishPhoneticProfile.ProfileId, StringComparison.OrdinalIgnoreCase))
        {
            canonical = Profiles.EnglishPhoneticProfile.TransliterateToUnicode(input, out var phonTokens, request.WordOverrides);
            report.MappedTokenCount += phonTokens;
        }
        else if (sourceProfile.IsUnicode)
        {
            canonical = UnicodeNormalizer.NormalizeToCanonical(input);
        }
        else
        {
            canonical = DecodeToCanonicalUnicode(input, sourceProfile, report);
        }

        // 4. Normalize Unicode & Canonicalize Conjuncts
        canonical = UnicodeNormalizer.NormalizeToCanonical(canonical);
        canonical = ConjunctHandler.CanonicalizeConjuncts(canonical);
        result.CanonicalUnicode = canonical;

        // 5. Encode Canonical Unicode -> Destination Format
        string output;
        if (string.Equals(destinationProfile.Id, Profiles.EnglishPhoneticProfile.ProfileId, StringComparison.OrdinalIgnoreCase))
        {
            output = Profiles.EnglishPhoneticProfile.TransliterateFromUnicode(canonical, out var romTokens);
            report.MappedTokenCount += romTokens;
        }
        else if (destinationProfile.IsUnicode)
        {
            output = canonical;
        }
        else
        {
            output = EncodeFromCanonicalUnicode(canonical, destinationProfile, report);
        }

        // 6. Validate Converted Text
        ValidationEngine.ValidateOutput(canonical, output, destinationProfile, report);

        report.OutputLength = output.Length;
        result.OutputText = output;
        result.Success = !report.HasError;
        return result;
    }

    private static string DecodeToCanonicalUnicode(string legacyText, EncodingProfile profile, ConversionReport report)
    {
        var working = legacyText;

        // Expand any composite visual glyphs (e.g. Kruti Dev 'Æ' -> reph + short-i, 'Ç' -> short-i + anusvara)
        foreach (var exp in profile.Reordering.PreReorderingExpansions)
        {
            working = working.Replace(exp.Source, exp.Target);
        }

        // Replace profile-specific short-i / reph tokens with safe internal markers before single-pass table decode
        // Note: Single-pass decode rules map short-i & reph tokens directly to InternalShortIMarker / InternalRephMarker!
        var mapped = CharacterMapper.ApplySinglePass(
            working,
            profile.DecodeRules,
            profile.UnsupportedCharacters,
            flagUnmappedDevanagari: false,
            flagUnmappedHighLegacy: true);

        report.MappedTokenCount += mapped.MappedTokenCount;
        report.AmbiguousMappingCount += mapped.AmbiguousCount;
        foreach (var token in mapped.UnmappedTokens)
        {
            if (!report.UnmappedCharacters.Contains(token))
            {
                report.UnmappedCharacters.Add(token);
            }
        }
        report.UnmappedCharacterCount = report.UnmappedCharacters.Count;

        // Apply Devanagari visual-to-logical reordering (pre-base short-i -> post-cluster ि; post-cluster reph -> pre-cluster र्)
        var logical = MatraReordering.ReorderVisualToLogical(mapped.Output);
        return logical;
    }

    private static string EncodeFromCanonicalUnicode(string canonicalUnicode, EncodingProfile profile, ConversionReport report)
    {
        // 1. Reorder logical Unicode short-i (ि) and Reph (र्) to visual marker positions
        var visualMarked = MatraReordering.ReorderLogicalToVisual(canonicalUnicode, profile.Reordering);

        // 2. Single-pass longest-match encode to destination legacy encoding
        var mapped = CharacterMapper.ApplySinglePass(
            visualMarked,
            profile.EncodeRules,
            profile.UnsupportedCharacters,
            flagUnmappedDevanagari: true,
            flagUnmappedHighLegacy: false);

        report.MappedTokenCount += mapped.MappedTokenCount;
        report.AmbiguousMappingCount += mapped.AmbiguousCount;
        foreach (var token in mapped.UnmappedTokens)
        {
            if (!report.UnmappedCharacters.Contains(token))
            {
                report.UnmappedCharacters.Add(token);
            }
        }
        report.UnmappedCharacterCount = report.UnmappedCharacters.Count;

        return mapped.Output;
    }
}
