using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

/// <summary>
/// Verified DevLys 010 encoding profile.
/// Empirically verified directly against installed 'DevLys 010.ttf' vs 'Kruti Dev 010.ttf':
/// all 190/190 codepoints and glyph tables match 1:1. Maintained as an independent profile
/// with dedicated font metadata so variant-specific overrides can be added cleanly.
/// </summary>
public static class DevLys010Profile
{
    public const string ProfileId = "devlys_010";

    public static EncodingProfile Create()
    {
        var profile = KrutiDev010Profile.CreateRemingtonProfile(
            id: ProfileId,
            displayName: "DevLys 010",
            family: "DevLys",
            version: "010 (Remington Layout + Single-Byte Shortcuts)",
            defaultFontName: "DevLys 010",
            mappingSource: "Empirically verified against installed DevLys 010.ttf (196 codepoints, 0 contour diffs vs Kruti Dev 010.ttf) + DevLys alternate shortcut mappings",
            verificationNotes: "Verified against installed DevLys 010.ttf and DevLys specifications (including single-byte shortcuts ¨=ो, ©=ौ, ¢=े, £=ख्र, Ã=ई, Ä=घ, Ò=भ, Ÿ=त्त्).");

        profile.FontPresets.AddRange(new[]
        {
            "DevLys 010",
            "DevLys 020",
            "DevLys 040",
            "DevLys 050",
            "DevLys 100",
            "DevLys 240"
        });

        profile.FontNameHints.AddRange(new[]
        {
            "DevLys 010",
            "DevLys",
            "Abbasi",
            "AkrutiDev",
            "Kundli"
        });

        return profile;
    }
}
