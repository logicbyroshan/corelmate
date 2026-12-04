using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

public static class UnicodeDevanagariProfile
{
    public const string ProfileId = "unicode_devanagari";

    public static EncodingProfile Create()
    {
        var profile = new EncodingProfile
        {
            Id = ProfileId,
            DisplayName = "Unicode Hindi (Devanagari)",
            Family = "Unicode",
            Version = "Unicode 15.1 Devanagari (U+0900–U+097F)",
            IsUnicode = true,
            SupportsDecode = true,
            SupportsEncode = true,
            VerificationStatus = VerificationStatus.VerifiedComplete,
            MappingSource = "ISO/IEC 10646 & Unicode Standard Devanagari Block (U+0900–U+097F)",
            VerificationNotes = "Canonical intermediate representation used by the CorelMate Hindi conversion pipeline.",
            DefaultFontName = "Nirmala UI"
        };

        profile.FontPresets.AddRange(new[]
        {
            "Nirmala UI",
            "Mangal",
            "Kokila",
            "Aparajita",
            "Khand",
            "Noto Sans Devanagari",
            "Noto Serif Devanagari"
        });

        profile.FontNameHints.AddRange(new[]
        {
            "Mangal",
            "Nirmala UI",
            "Nirmala Text",
            "Kokila",
            "Aparajita",
            "Khand",
            "Noto Sans Devanagari",
            "Noto Serif Devanagari",
            "Arial Unicode MS",
            "Siddhanta",
            "Lohit Devanagari",
            "Poppins",
            "Hind"
        });

        return profile;
    }
}
