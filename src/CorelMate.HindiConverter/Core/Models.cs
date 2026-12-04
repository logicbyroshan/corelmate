using System;
using System.Collections.Generic;

namespace CorelMate.HindiConverter.Core;

public enum VerificationStatus
{
    VerifiedComplete,
    VerifiedPartial,
    UnverifiedUnsupported
}

public enum ConversionIssueSeverity
{
    Info,
    Warning,
    Error
}

public sealed class MappingRule
{
    public MappingRule(string source, string target, string category = "general", bool isAmbiguous = false)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        Target = target ?? throw new ArgumentNullException(nameof(target));
        Category = category ?? "general";
        IsAmbiguous = isAmbiguous;
    }

    public string Source { get; }
    public string Target { get; }
    public string Category { get; }
    public bool IsAmbiguous { get; }
}

public sealed class ReorderingConfig
{
    public bool UsesPreBaseShortI { get; set; }
    public string[] ShortITokens { get; set; } = Array.Empty<string>();
    public string[] ShortIWithAnusvaraTokens { get; set; } = Array.Empty<string>();
    public string EncodedShortIToken { get; set; } = string.Empty;

    public bool UsesPostClusterReph { get; set; }
    public string[] RephTokens { get; set; } = Array.Empty<string>();
    public string EncodedRephToken { get; set; } = string.Empty;

    /// <summary>
    /// Optional composite tokens that expand before short-i / reph reordering
    /// (e.g. Kruti Dev 'Æ' -> 'र्' + shortI, 'Ç' -> shortI + 'ं', 'Ê' -> 'ी' + reph).
    /// </summary>
    public List<MappingRule> PreReorderingExpansions { get; } = new();
}

public sealed class EncodingProfile
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Family { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public bool IsUnicode { get; set; }
    public bool SupportsDecode { get; set; }
    public bool SupportsEncode { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.UnverifiedUnsupported;
    public string MappingSource { get; set; } = string.Empty;
    public string VerificationNotes { get; set; } = string.Empty;

    /// <summary>Primary font face name to apply in CorelDRAW when this profile is selected as destination.</summary>
    public string DefaultFontName { get; set; } = string.Empty;

    /// <summary>Known font name substrings/aliases used to match CorelDRAW text object fonts.</summary>
    public List<string> FontNameHints { get; } = new();

    /// <summary>Supported Unicode or variant font presets selectable under this profile.</summary>
    public List<string> FontPresets { get; } = new();

    /// <summary>Decode table: Legacy sequence -> Canonical Unicode Devanagari.</summary>
    public List<MappingRule> DecodeRules { get; } = new();

    /// <summary>Encode table: Canonical Unicode Devanagari -> Destination Legacy sequence.</summary>
    public List<MappingRule> EncodeRules { get; } = new();

    /// <summary>Characters known to be unsupported or unmapped in this profile.</summary>
    public HashSet<char> UnsupportedCharacters { get; } = new();

    /// <summary>Distinctive signature tokens used by AutoDetector.</summary>
    public List<string> SignatureTokens { get; } = new();

    /// <summary>Characters that legitimately appear in encoded text of this profile.</summary>
    public HashSet<char> KnownEncodedCharacters { get; } = new();

    public ReorderingConfig Reordering { get; set; } = new();
}

public sealed class ConversionIssue
{
    public ConversionIssue(ConversionIssueSeverity severity, string code, string message, string? sample = null)
    {
        Severity = severity;
        Code = code ?? string.Empty;
        Message = message ?? string.Empty;
        Sample = sample;
    }

    public ConversionIssueSeverity Severity { get; }
    public string Code { get; }
    public string Message { get; }
    public string? Sample { get; }
}

public sealed class DetectionCandidate
{
    public DetectionCandidate(string profileId, string displayName, double confidence, string reason)
    {
        ProfileId = profileId;
        DisplayName = displayName;
        Confidence = confidence;
        Reason = reason;
    }

    public string ProfileId { get; }
    public string DisplayName { get; }
    public double Confidence { get; }
    public string Reason { get; }
}

public sealed class DetectionResult
{
    public string? RecommendedProfileId { get; set; }
    public string? RecommendedDisplayName { get; set; }
    public double Confidence { get; set; }
    public bool IsAmbiguous { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<DetectionCandidate> Candidates { get; } = new();
}

public sealed class ConversionReport
{
    public string SourceProfileId { get; set; } = string.Empty;
    public string DestinationProfileId { get; set; } = string.Empty;
    public int InputLength { get; set; }
    public int OutputLength { get; set; }
    public int MappedTokenCount { get; set; }
    public int UnmappedCharacterCount { get; set; }
    public int AmbiguousMappingCount { get; set; }
    public bool HasDataLoss => UnmappedCharacterCount > 0 || HasError;
    public bool HasWarnings { get; set; }
    public bool HasError { get; set; }
    public List<string> UnmappedCharacters { get; } = new();
    public List<ConversionIssue> Issues { get; } = new();
}

public sealed class ConversionRequest
{
    public string InputText { get; set; } = string.Empty;
    public string SourceProfileId { get; set; } = "auto";
    public string DestinationProfileId { get; set; } = "unicode_devanagari";
    public string? SourceFontNameHint { get; set; }
    public bool AllowUncertainAutoDetect { get; set; }
    public IDictionary<string, string>? WordOverrides { get; set; }
}

public sealed class ConversionResult
{
    public bool Success { get; set; }
    public string OutputText { get; set; } = string.Empty;
    public string CanonicalUnicode { get; set; } = string.Empty;
    public string ResolvedSourceProfileId { get; set; } = string.Empty;
    public string ResolvedDestinationProfileId { get; set; } = string.Empty;
    public DetectionResult? Detection { get; set; }
    public ConversionReport Report { get; set; } = new();
}

public sealed class CompatibilityMatrixEntry
{
    public CompatibilityMatrixEntry(string sourceProfile, string destinationProfile, string status, string notes)
    {
        SourceProfile = sourceProfile;
        DestinationProfile = destinationProfile;
        Status = status;
        Notes = notes;
    }

    public string SourceProfile { get; }
    public string DestinationProfile { get; }
    public string Status { get; }
    public string Notes { get; }
}
