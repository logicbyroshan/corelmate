using System.Linq;
using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

/// <summary>
/// Empirically verified Abbasi font family profiles, directly inspected from installed
/// Windows TTF files (Abbasi Chanakya New Normal.TTF, Abbasi Akshar Bold.TTF, ABBASI72/96.TTF):
///
/// 1. Abbasi Standard (Chanakya New / Bhaskar / Devlipi ANSI series):
///    - Core ASCII 0x21..0x7E uses Remington layout (similar to Kruti Dev 010)
///    - DIFFERS from Kruti Dev 010 on CP1252 0x82..0x9F (no alt-code Devanagari digits or #150..#153 ligatures),
///      0xBF='[', 0xC0=']', 0xDC='श्र', 0xF0='ठ', 0xF8='['.
/// 2. Abbasi Akshar (Devanagari Numerals variant):
///    - ASCII '0'..'9' render directly as Devanagari digits '०'..'९', '(' renders as 'ः' (visarga),
///      lacks 0x82..0x9F and 0xF1..0xFF conjunct slots.
/// 3. Abbasi Symbol PUA Variants (e.g. Abbasi 728, Abbasi 986, Abbasi Chanakaya Bold):
///    - Encoded in Windows Symbol PUA (U+F020..U+F0FF); marked Unverified/Unsupported so
///      CorelMate never fabricates mappings or corrupts text.
/// </summary>
public static class AbbasiProfile
{
    public const string StandardProfileId = "abbasi_standard";
    public const string AksharProfileId = "abbasi_akshar";
    public const string SymbolPuaProfileId = "abbasi_symbol_pua";

    public static EncodingProfile CreateStandard()
    {
        var profile = KrutiDev010Profile.CreateRemingtonProfile(
            id: StandardProfileId,
            displayName: "Abbasi (Standard / Chanakya New)",
            family: "Abbasi",
            version: "ANSI Series (Abbasi Chanakya New / Bhaskar / Devlipi)",
            defaultFontName: "Abbasi Chanakya New",
            mappingSource: "Empirically verified directly against installed Abbasi Chanakya New Normal.TTF & Abbasi Bhaskar 2 Normal.TTF",
            verificationNotes: "Verified ANSI Abbasi variant: lacks CP1252 0x82..0x9F Devanagari digits/ligatures (Devanagari digits ०..९ and दृ/न्न are flagged as unsupported if encoded); uses 0xBF='[', 0xC0=']', 0xDC='श्र', 0xF0='ठ'.");

        profile.VerificationStatus = VerificationStatus.VerifiedPartial;

        // Remove CP1252 0x82..0x9F rules that do NOT exist in Abbasi ANSI TTF files
        var absentInAbbasi = new[] { "‚", "ƒ", "„", "…", "†", "‡", "ˆ", "‰", "Š", "‹", "Œ", "‘", "’", "“", "”", "–", "—", "˜", "™" };
        profile.DecodeRules.RemoveAll(r => absentInAbbasi.Any(a => r.Source.Contains(a)));
        profile.EncodeRules.RemoveAll(r => absentInAbbasi.Any(a => r.Target.Contains(a)));

        // Override empirically verified differences on Abbasi Chanakya New Normal.TTF
        profile.DecodeRules.RemoveAll(r => r.Source is "¿" or "À" or "Ü" or "ð" or "ø" or "Þ" or "ß");
        profile.DecodeRules.Add(new MappingRule("¿", "[", "punctuation"));
        profile.DecodeRules.Add(new MappingRule("À", "]", "punctuation"));
        profile.DecodeRules.Add(new MappingRule("ø", "[", "punctuation"));
        profile.DecodeRules.Add(new MappingRule("Ü", "श्र", "conjunct"));
        profile.DecodeRules.Add(new MappingRule("ð", "ठ", "consonant"));

        profile.EncodeRules.RemoveAll(r => r.Source is "{" or "}" or "ऑ" or "ॉ" or "दृ" or "न्न्" or "०" or "१" or "२" or "३" or "४" or "५" or "६" or "७" or "८" or "९" or "\"");
        // In Abbasi Standard, '[' / ']' map to ¿ / À; 'ऑ' can use 'vkW' (verified W=ॅ at 0x57)
        profile.EncodeRules.Add(new MappingRule("ऑ", "vkW", "vowel"));
        profile.EncodeRules.Add(new MappingRule("ॉ", "kW", "matra"));
        profile.EncodeRules.Add(new MappingRule("[", "¿", "punctuation"));
        profile.EncodeRules.Add(new MappingRule("]", "À", "punctuation"));

        // Mark Devanagari digits as unsupported in Abbasi Standard (preserved & reported instead of emitting broken glyphs)
        foreach (var ch in "०१२३४५६७८९")
        {
            profile.UnsupportedCharacters.Add(ch);
        }

        profile.FontPresets.AddRange(new[]
        {
            "Abbasi Chanakya New",
            "Abbasi Bhaskar 2",
            "Abbasi Bhaskar 5",
            "Abbasi Devlipi",
            "Abbasi Nagari",
            "Abbasi Priya"
        });

        profile.FontNameHints.AddRange(new[]
        {
            "Abbasi Chanakya New",
            "Abbasi Bhaskar",
            "Abbasi Devlipi",
            "Abbasi Nagari",
            "Abbasi Priya",
            "Abbasi Kalidas",
            "Abbasi Chetana",
            "Abbasi Delhi",
            "Abbasi Munib",
            "Abbasi Neelam",
            "Abbasi Prabal",
            "Abbasi Prabhat",
            "Abbasi Raghav",
            "Abbasi Raman",
            "Abbasi Sardar",
            "Abbasi Shaili",
            "Abbasi Shiksha",
            "Abbasi Shishir",
            "Abbasi Shrikant",
            "Abbasi Shubhanjali",
            "Abbasi Tushar",
            "Abbasi Vartula",
            "Abbasi Yamini"
        });

        return profile;
    }

    public static EncodingProfile CreateAkshar()
    {
        var profile = CreateStandard();
        profile.Id = AksharProfileId;
        profile.DisplayName = "Abbasi Akshar (Devanagari Digits)";
        profile.Version = "Abbasi Akshar Bold/Normal (ASCII 0–9 = ०–९)";
        profile.DefaultFontName = "Abbasi Akshar";
        profile.MappingSource = "Empirically verified directly against installed Abbasi Akshar Bold.TTF";
        profile.VerificationNotes = "Verified Abbasi Akshar variant: ASCII 0–9 map to Devanagari digits ०–९, '(' maps to visarga 'ः'; lacks 0x82..0x9F and 0xF1..0xFF conjunct slots.";

        // Clear inherited unsupported digits — Abbasi Akshar natively maps 0..9 to ०..९!
        profile.UnsupportedCharacters.Clear();

        // Remove '(' -> ';' and replace with verified '(' -> 'ः'
        profile.DecodeRules.RemoveAll(r => r.Source == "(" || r.Source is "ö" or "÷" or "ù" or "ó" or "ô");
        profile.DecodeRules.Add(new MappingRule("(", "ः", "sign"));

        // Add verified ASCII 0..9 <-> Devanagari ०..९ rules
        const string devDigits = "०१२३४५६७८९";
        for (var i = 0; i < 10; i++)
        {
            var ascii = ((char)('0' + i)).ToString();
            var dev = devDigits[i].ToString();
            profile.DecodeRules.Add(new MappingRule(ascii, dev, "digit"));
            profile.EncodeRules.Add(new MappingRule(dev, ascii, "digit"));
        }

        // Remove 0xF1..0xFF encode targets that are Latin glyphs in Abbasi Akshar
        profile.EncodeRules.RemoveAll(r => r.Target is "ó" or "ô" or "ö" or "÷" or "ù" or "ð" or "¿" or "À");
        profile.EncodeRules.RemoveAll(r => r.Source == ";");

        profile.FontPresets.Clear();
        profile.FontPresets.Add("Abbasi Akshar");
        profile.FontNameHints.Clear();
        profile.FontNameHints.Add("Abbasi Akshar");

        return profile;
    }

    public static EncodingProfile CreateSymbolPuaUnsupported()
    {
        var profile = new EncodingProfile
        {
            Id = SymbolPuaProfileId,
            DisplayName = "Abbasi (Symbol PUA Variant — Unverified)",
            Family = "Abbasi",
            Version = "Symbol PUA 0xF020–0xF0FF (Abbasi 715/728/970/986/Chanakaya Bold)",
            IsUnicode = false,
            SupportsDecode = false,
            SupportsEncode = false,
            VerificationStatus = VerificationStatus.UnverifiedUnsupported,
            MappingSource = "Empirically identified as Windows Symbol PUA (0xF020–0xF0FF) on installed ABBASI72.TTF / ABBASI96.TTF / Abbasi Chanakaya Bold.TTF",
            VerificationNotes = "Symbol-PUA Abbasi variants (Abbasi 728, 986, Chanakaya Bold, etc.) use non-standard 0xF020–0xF0FF encoding not yet independently mapped per glyph. Conversion is blocked safely to prevent garbled Hindi.",
            DefaultFontName = "Abbasi 728"
        };

        profile.FontNameHints.AddRange(new[]
        {
            "Abbasi Chanakaya",
            "Abbasi 715",
            "Abbasi 728",
            "Abbasi 744",
            "Abbasi 747",
            "Abbasi 970",
            "ABBASI 976",
            "Abbasi 981",
            "Abbasi 986",
            "Abbasi 988",
            "abbasi 989",
            "abbasi 993",
            "Abbasi 997"
        });

        return profile;
    }
}
