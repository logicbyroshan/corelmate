using System;
using System.Collections.Generic;
using System.Linq;
using CorelMate.HindiConverter.Profiles;

namespace CorelMate.HindiConverter.Core;

public sealed class EncodingRegistry
{
    private readonly Dictionary<string, EncodingProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<EncodingProfile> _orderedProfiles = new();

    public static EncodingRegistry CreateDefault()
    {
        var registry = new EncodingRegistry();
        registry.Register(UnicodeDevanagariProfile.Create());
        registry.Register(EnglishPhoneticProfile.Create());
        registry.Register(KrutiDev010Profile.Create());
        registry.Register(DevLys010Profile.Create());
        registry.Register(ShreeDev0714Profile.Create());
        registry.Register(ShreeLipiProfile.Create());
        registry.Register(ChanakyaProfile.Create());
        registry.Register(AbbasiProfile.CreateStandard());
        registry.Register(AbbasiProfile.CreateAkshar());
        registry.Register(AbbasiProfile.CreateSymbolPuaUnsupported());
        return registry;
    }

    public void Register(EncodingProfile profile)
    {
        if (profile == null) throw new ArgumentNullException(nameof(profile));
        if (string.IsNullOrWhiteSpace(profile.Id)) throw new ArgumentException("Profile Id is required.", nameof(profile));

        if (_profiles.ContainsKey(profile.Id))
        {
            _orderedProfiles.RemoveAll(p => string.Equals(p.Id, profile.Id, StringComparison.OrdinalIgnoreCase));
        }

        _profiles[profile.Id] = profile;
        _orderedProfiles.Add(profile);
    }

    public EncodingProfile? GetById(string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId)) return null;
        return _profiles.TryGetValue(profileId.Trim(), out var profile) ? profile : null;
    }

    public IReadOnlyList<EncodingProfile> GetAllProfiles() => _orderedProfiles;

    public EncodingProfile? FindByFontName(string fontName)
    {
        if (string.IsNullOrWhiteSpace(fontName)) return null;
        var clean = fontName.Trim();

        // 1. Exact hint match first
        foreach (var profile in _orderedProfiles)
        {
            if (profile.FontNameHints.Any(h => string.Equals(h, clean, StringComparison.OrdinalIgnoreCase)))
            {
                return profile;
            }
        }

        // 2. Specific substring match (prefer more specific hints like "Abbasi Akshar" before generic "Abbasi")
        EncodingProfile? best = null;
        var bestLen = 0;
        foreach (var profile in _orderedProfiles)
        {
            foreach (var hint in profile.FontNameHints)
            {
                if (clean.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0 && hint.Length > bestLen)
                {
                    best = profile;
                    bestLen = hint.Length;
                }
            }
        }

        return best;
    }

    public IReadOnlyList<CompatibilityMatrixEntry> BuildCompatibilityMatrix()
    {
        var entries = new List<CompatibilityMatrixEntry>();
        foreach (var src in _orderedProfiles)
        {
            foreach (var dst in _orderedProfiles)
            {
                if (string.Equals(src.Id, dst.Id, StringComparison.OrdinalIgnoreCase)) continue;

                string status;
                string notes;
                if (!src.SupportsDecode || !dst.SupportsEncode ||
                    src.VerificationStatus == VerificationStatus.UnverifiedUnsupported ||
                    dst.VerificationStatus == VerificationStatus.UnverifiedUnsupported)
                {
                    status = "Unsupported";
                    notes = !src.SupportsDecode
                        ? src.VerificationNotes
                        : dst.VerificationNotes;
                }
                else if (src.VerificationStatus == VerificationStatus.VerifiedComplete &&
                         dst.VerificationStatus == VerificationStatus.VerifiedComplete)
                {
                    status = "Verified";
                    notes = "Routed via Canonical Unicode Devanagari intermediate representation.";
                }
                else
                {
                    status = "Partial";
                    notes = "Routed via Canonical Unicode; unsupported glyphs are preserved and flagged in report.";
                }

                entries.Add(new CompatibilityMatrixEntry(src.DisplayName, dst.DisplayName, status, notes));
            }
        }

        return entries;
    }
}
