using System.Collections.Generic;
using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

/// <summary>
/// Verified Kruti Dev 010 encoding profile.
/// Empirically cross-verified against the installed 'Kruti Dev 010.ttf' glyph table
/// (all 190 codepoints across 0x21..0xF9) and canonical Kruti Dev 010 specifications.
/// </summary>
public static class KrutiDev010Profile
{
    public const string ProfileId = "krutidev_010";

    public static EncodingProfile Create()
    {
        var profile = CreateRemingtonProfile(
            id: ProfileId,
            displayName: "Kruti Dev 010",
            family: "Kruti Dev",
            version: "010 (Standard Remington)",
            defaultFontName: "Kruti Dev 010",
            mappingSource: "Empirically verified against installed Kruti Dev 010.ttf (190 codepoints) + canonical Kruti Dev 010 mapping specification",
            verificationNotes: "Full bidirectional coverage for vowels, consonants, matras, half-letters, conjuncts, reph (Z/Æ/É/Ê), rakar (z/ª), nukta (+), Devanagari digits (å/Œ, ƒ..‹), and punctuation.");

        profile.FontPresets.AddRange(new[]
        {
            "Kruti Dev 010",
            "Kruti Dev 011",
            "Kruti Dev 016",
            "Kruti Dev 020",
            "Kruti Dev 050",
            "Kruti Dev 100"
        });

        profile.FontNameHints.AddRange(new[]
        {
            "Kruti Dev 010",
            "Kruti Dev",
            "KrutiDev"
        });

        return profile;
    }

    internal static EncodingProfile CreateRemingtonProfile(
        string id,
        string displayName,
        string family,
        string version,
        string defaultFontName,
        string mappingSource,
        string verificationNotes)
    {
        var profile = new EncodingProfile
        {
            Id = id,
            DisplayName = displayName,
            Family = family,
            Version = version,
            IsUnicode = false,
            SupportsDecode = true,
            SupportsEncode = true,
            VerificationStatus = VerificationStatus.VerifiedComplete,
            MappingSource = mappingSource,
            VerificationNotes = verificationNotes,
            DefaultFontName = defaultFontName,
            Reordering = new ReorderingConfig
            {
                UsesPreBaseShortI = true,
                ShortITokens = new[] { "f" },
                ShortIWithAnusvaraTokens = new[] { "Ç" },
                EncodedShortIToken = "f",
                UsesPostClusterReph = true,
                RephTokens = new[] { "Z" },
                EncodedRephToken = "Z"
            }
        };

        // Pre-reordering composite glyph expansions verified on Kruti Dev 010.ttf (0x9B, 0xB1, 0xC6..0xCA, 0xF5)
        profile.Reordering.PreReorderingExpansions.AddRange(new[]
        {
            new MappingRule("Q+Z", "QZ+", "order_fix"),
            new MappingRule("sas", "sa", "order_fix"),
            new MappingRule("aa", "a", "order_fix"),
            new MappingRule("ZZ", "Z", "order_fix"),
            new MappingRule("±", "aZ", "reph_anusvara"),
            new MappingRule("Ê", "hZ", "ee_reph"),
            new MappingRule("õ", "SaZ", "ai_anusvara_reph"),
            new MappingRule("›", "SaZ", "ai_anusvara_reph"),
            new MappingRule("=kk", "=k", "order_fix"),
            new MappingRule("f=k", "f=", "order_fix")
        });

        var d = profile.DecodeRules;
        var iMarker = MatraReordering.InternalShortIMarker;
        var iaMarker = MatraReordering.InternalShortIAnusvaraMarker;
        var rMarker = MatraReordering.InternalRephMarker;

        // Visual reordering tokens
        d.Add(new MappingRule("f", iMarker, "matra_prebase"));
        d.Add(new MappingRule("Ç", iaMarker, "matra_prebase_anusvara"));
        d.Add(new MappingRule("Æ", "र्" + iMarker, "reph_short_i"));
        d.Add(new MappingRule("É", "र्" + iaMarker, "reph_short_i_anusvara"));
        d.Add(new MappingRule("Z", rMarker, "reph"));
        d.Add(new MappingRule(")Z", "र्द्ध", "reph_conjunct"));
        d.Add(new MappingRule("nzZ", "र्द्र", "reph_conjunct"));

        // Smart quotes in Kruti Dev 010.ttf: 0x91/0x92 = ष्, 0x93/0x94 = श्
        d.Add(new MappingRule("‘k", "ष", "consonant"));
        d.Add(new MappingRule("’k", "ष", "consonant"));
        d.Add(new MappingRule("“k", "श", "consonant"));
        d.Add(new MappingRule("”k", "श", "consonant"));
        d.Add(new MappingRule("‘", "ष्", "half"));
        d.Add(new MappingRule("’", "ष्", "half"));
        d.Add(new MappingRule("“", "श्", "half"));
        d.Add(new MappingRule("”", "श्", "half"));

        // Devanagari digits (CP1252 0x83..0x8C & 0xE5 verified on Kruti Dev 010.ttf)
        d.Add(new MappingRule("å", "०", "digit"));
        d.Add(new MappingRule("Œ", "०", "digit"));
        d.Add(new MappingRule("ƒ", "१", "digit"));
        d.Add(new MappingRule("„", "२", "digit"));
        d.Add(new MappingRule("…", "३", "digit"));
        d.Add(new MappingRule("†", "४", "digit"));
        d.Add(new MappingRule("‡", "५", "digit"));
        d.Add(new MappingRule("ˆ", "६", "digit"));
        d.Add(new MappingRule("‰", "७", "digit"));
        d.Add(new MappingRule("Š", "८", "digit"));
        d.Add(new MappingRule("‹", "९", "digit"));

        // Nukta sequences
        d.Add(new MappingRule("¶+", "फ़्", "nukta"));
        d.Add(new MappingRule("d+", "क़", "nukta"));
        d.Add(new MappingRule("[+k", "ख़", "nukta"));
        d.Add(new MappingRule("[k+", "ख़", "nukta"));
        d.Add(new MappingRule("[+", "ख़्", "nukta"));
        d.Add(new MappingRule("x+", "ग़", "nukta"));
        d.Add(new MappingRule("T+", "ज़्", "nukta"));
        d.Add(new MappingRule("t+", "ज़", "nukta"));
        d.Add(new MappingRule("M+", "ड़", "nukta"));
        d.Add(new MappingRule("<+", "ढ़", "nukta"));
        d.Add(new MappingRule("Q+", "फ़", "nukta"));
        d.Add(new MappingRule(";+", "य़", "nukta"));
        d.Add(new MappingRule("j+", "ऱ", "nukta"));
        d.Add(new MappingRule("u+", "ऩ", "nukta"));

        // Conjuncts & special ligatures
        d.Add(new MappingRule("Ùk", "त्त", "conjunct"));
        d.Add(new MappingRule("Ù", "त्त्", "conjunct"));
        d.Add(new MappingRule("Ÿ", "त्त्", "conjunct"));
        d.Add(new MappingRule("ä", "क्त", "conjunct"));
        d.Add(new MappingRule("–", "दृ", "conjunct"));
        d.Add(new MappingRule("—", "कृ", "conjunct"));
        d.Add(new MappingRule("Ñ", "कृ", "conjunct"));
        d.Add(new MappingRule("é", "न्न", "conjunct"));
        d.Add(new MappingRule("™", "न्न्", "conjunct"));
        d.Add(new MappingRule("à", "ह्न", "conjunct"));
        d.Add(new MappingRule("á", "ह्य", "conjunct"));
        d.Add(new MappingRule("â", "हृ", "conjunct"));
        d.Add(new MappingRule("ã", "ह्म", "conjunct"));
        d.Add(new MappingRule("ºz", "ह्र", "conjunct"));
        d.Add(new MappingRule("º", "ह्", "half"));
        d.Add(new MappingRule("í", "द्द", "conjunct"));
        d.Add(new MappingRule("Ì", "द्द", "conjunct"));
        d.Add(new MappingRule("{k", "क्ष", "conjunct"));
        d.Add(new MappingRule("{", "क्ष्", "conjunct"));
        d.Add(new MappingRule("=", "त्र", "conjunct"));
        d.Add(new MappingRule("«", "त्र्", "conjunct"));
        d.Add(new MappingRule("Nî", "छ्य", "conjunct"));
        d.Add(new MappingRule("Vî", "ट्य", "conjunct"));
        d.Add(new MappingRule("Bî", "ठ्य", "conjunct"));
        d.Add(new MappingRule("Mî", "ड्य", "conjunct"));
        d.Add(new MappingRule("<î", "ढ्य", "conjunct"));
        d.Add(new MappingRule("î", "्य", "conjunct"));
        d.Add(new MappingRule("Ó", "्य", "conjunct"));
        d.Add(new MappingRule("|", "द्य", "conjunct"));
        d.Add(new MappingRule("ù", "द्म", "conjunct"));
        d.Add(new MappingRule("K", "ज्ञ", "conjunct"));
        d.Add(new MappingRule("}", "द्व", "conjunct"));
        d.Add(new MappingRule("ð", "ठ्ठ", "conjunct"));
        d.Add(new MappingRule("J", "श्र", "conjunct"));
        d.Add(new MappingRule("Vª", "ट्र", "rakar"));
        d.Add(new MappingRule("Bª", "ठ्र", "rakar"));
        d.Add(new MappingRule("Mª", "ड्र", "rakar"));
        d.Add(new MappingRule("<ªª", "ढ्र", "rakar"));
        d.Add(new MappingRule("<ª", "ढ्र", "rakar"));
        d.Add(new MappingRule("Nª", "छ्र", "rakar"));
        d.Add(new MappingRule("Ø", "क्र", "conjunct"));
        d.Add(new MappingRule("Ý", "फ्र", "conjunct"));
        d.Add(new MappingRule("æ", "द्र", "conjunct"));
        d.Add(new MappingRule("ç", "प्र", "conjunct"));
        d.Add(new MappingRule("Á", "प्र", "conjunct"));
        d.Add(new MappingRule("xz", "ग्र", "conjunct"));
        d.Add(new MappingRule("ó", "स्त्र", "conjunct"));
        d.Add(new MappingRule("#", "रु", "conjunct"));
        d.Add(new MappingRule(":", "रू", "conjunct"));
        d.Add(new MappingRule("ô", "क्क", "conjunct"));
        d.Add(new MappingRule("ê", "ट्ट", "conjunct"));
        d.Add(new MappingRule("Í", "ट्ट", "conjunct"));
        d.Add(new MappingRule("ë", "ट्ठ", "conjunct"));
        d.Add(new MappingRule("Î", "ट्ठ", "conjunct"));
        d.Add(new MappingRule("ì", "ड्ड", "conjunct"));
        d.Add(new MappingRule("Ï", "ड्ड", "conjunct"));
        d.Add(new MappingRule("ï", "ड्ढ", "conjunct"));
        d.Add(new MappingRule("Ô", "ड्ढ", "conjunct"));
        d.Add(new MappingRule(")", "द्ध", "conjunct"));
        d.Add(new MappingRule("˜", "द्भ", "conjunct"));
        d.Add(new MappingRule("ö", "द्भ", "conjunct"));

        // Independent vowels
        d.Add(new MappingRule("v‚", "ऑ", "vowel"));
        d.Add(new MappingRule("vkW", "ऑ", "vowel"));
        d.Add(new MappingRule("vks", "ओ", "vowel"));
        d.Add(new MappingRule("vkS", "औ", "vowel"));
        d.Add(new MappingRule("vk", "आ", "vowel"));
        d.Add(new MappingRule("v", "अ", "vowel"));
        d.Add(new MappingRule("b±", "ईं", "vowel"));
        d.Add(new MappingRule("bZa", "ईं", "vowel"));
        d.Add(new MappingRule("Ã", "ई", "vowel"));
        d.Add(new MappingRule("bZ", "ई", "vowel"));
        d.Add(new MappingRule("b", "इ", "vowel"));
        d.Add(new MappingRule("m", "उ", "vowel"));
        d.Add(new MappingRule("Å", "ऊ", "vowel"));
        d.Add(new MappingRule(",s", "ऐ", "vowel"));
        d.Add(new MappingRule(",", "ए", "vowel"));
        d.Add(new MappingRule("_", "ऋ", "vowel"));

        // Consonants & half-consonants
        d.Add(new MappingRule("Dk", "क", "consonant"));
        d.Add(new MappingRule("d", "क", "consonant"));
        d.Add(new MappingRule("D", "क्", "half"));
        d.Add(new MappingRule("[k", "ख", "consonant"));
        d.Add(new MappingRule("£", "ख्र", "conjunct"));
        d.Add(new MappingRule("[", "ख्", "half"));
        d.Add(new MappingRule("Xk", "ग", "consonant"));
        d.Add(new MappingRule("x", "ग", "consonant"));
        d.Add(new MappingRule("X", "ग्", "half"));
        d.Add(new MappingRule("?k", "घ", "consonant"));
        d.Add(new MappingRule("Ä", "घ", "consonant"));
        d.Add(new MappingRule("?", "घ्", "half"));
        d.Add(new MappingRule("³", "ङ", "consonant"));
        d.Add(new MappingRule("Pk", "च", "consonant"));
        d.Add(new MappingRule("p", "च", "consonant"));
        d.Add(new MappingRule("P", "च्", "half"));
        d.Add(new MappingRule("N", "छ", "consonant"));
        d.Add(new MappingRule("Tk", "ज", "consonant"));
        d.Add(new MappingRule("t", "ज", "consonant"));
        d.Add(new MappingRule("T", "ज्", "half"));
        d.Add(new MappingRule(">", "झ", "consonant"));
        d.Add(new MappingRule("÷", "झ्", "half"));
        d.Add(new MappingRule("Ö", "झ्", "half"));
        d.Add(new MappingRule("¥", "ञ", "consonant"));
        d.Add(new MappingRule("´", "ञ", "consonant"));
        d.Add(new MappingRule("V", "ट", "consonant"));
        d.Add(new MappingRule("B", "ठ", "consonant"));
        d.Add(new MappingRule("M", "ड", "consonant"));
        d.Add(new MappingRule("<", "ढ", "consonant"));
        d.Add(new MappingRule(".k", "ण", "consonant"));
        d.Add(new MappingRule(".", "ण्", "half"));
        d.Add(new MappingRule("Rk", "त", "consonant"));
        d.Add(new MappingRule("r", "त", "consonant"));
        d.Add(new MappingRule("R", "त्", "half"));
        d.Add(new MappingRule("Fk", "थ", "consonant"));
        d.Add(new MappingRule("F", "थ्", "half"));
        d.Add(new MappingRule("n", "द", "consonant"));
        d.Add(new MappingRule("/k", "ध", "consonant"));
        d.Add(new MappingRule("èk", "ध", "consonant"));
        d.Add(new MappingRule("Ëk", "ध", "consonant"));
        d.Add(new MappingRule("/", "ध्", "half"));
        d.Add(new MappingRule("è", "ध्", "half"));
        d.Add(new MappingRule("Ë", "ध्", "half"));
        d.Add(new MappingRule("Uk", "न", "consonant"));
        d.Add(new MappingRule("u", "न", "consonant"));
        d.Add(new MappingRule("U", "न्", "half"));
        d.Add(new MappingRule("Ik", "प", "consonant"));
        d.Add(new MappingRule("i", "प", "consonant"));
        d.Add(new MappingRule("I", "प्", "half"));
        d.Add(new MappingRule("Q", "फ", "consonant"));
        d.Add(new MappingRule("¶", "फ्", "half"));
        d.Add(new MappingRule("Ck", "ब", "consonant"));
        d.Add(new MappingRule("c", "ब", "consonant"));
        d.Add(new MappingRule("C", "ब्", "half"));
        d.Add(new MappingRule("Hk", "भ", "consonant"));
        d.Add(new MappingRule("Ò", "भ", "consonant"));
        d.Add(new MappingRule("H", "भ्", "half"));
        d.Add(new MappingRule("Ek", "म", "consonant"));
        d.Add(new MappingRule("e", "म", "consonant"));
        d.Add(new MappingRule("E", "म्", "half"));
        d.Add(new MappingRule(";", "य", "consonant"));
        d.Add(new MappingRule("¸", "य्", "half"));
        d.Add(new MappingRule("j", "र", "consonant"));
        d.Add(new MappingRule("Yk", "ल", "consonant"));
        d.Add(new MappingRule("y", "ल", "consonant"));
        d.Add(new MappingRule("Y", "ल्", "half"));
        d.Add(new MappingRule("G", "ळ", "consonant"));
        d.Add(new MappingRule("Ok", "व", "consonant"));
        d.Add(new MappingRule("o", "व", "consonant"));
        d.Add(new MappingRule("O", "व्", "half"));
        d.Add(new MappingRule("Üo", "श्व", "conjunct"));
        d.Add(new MappingRule("Üz", "श्र्", "conjunct"));
        d.Add(new MappingRule("Ük`", "शृ", "conjunct"));
        d.Add(new MappingRule("'k", "श", "consonant"));
        d.Add(new MappingRule("Ük", "श", "consonant"));
        d.Add(new MappingRule("Ü", "श्", "half"));
        d.Add(new MappingRule("'", "श्", "half"));
        d.Add(new MappingRule("\"k", "ष", "consonant"));
        d.Add(new MappingRule("\"", "ष्", "half"));
        d.Add(new MappingRule("Lk", "स", "consonant"));
        d.Add(new MappingRule("l", "स", "consonant"));
        d.Add(new MappingRule("L", "स्", "half"));
        d.Add(new MappingRule("g", "ह", "consonant"));

        // Matras, signs & punctuation
        d.Add(new MappingRule("ks", "ो", "matra"));
        d.Add(new MappingRule("kS", "ौ", "matra"));
        d.Add(new MappingRule("¨", "ो", "matra"));
        d.Add(new MappingRule("©", "ौ", "matra"));
        d.Add(new MappingRule("®", "ो", "matra"));
        d.Add(new MappingRule("‚", "ॉ", "matra"));
        d.Add(new MappingRule("k", "ा", "matra"));
        d.Add(new MappingRule("È", "ीं", "matra"));
        d.Add(new MappingRule("h", "ी", "matra"));
        d.Add(new MappingRule("q", "ु", "matra"));
        d.Add(new MappingRule("w", "ू", "matra"));
        d.Add(new MappingRule("`", "ृ", "matra"));
        d.Add(new MappingRule("s", "े", "matra"));
        d.Add(new MappingRule("¢", "े", "matra"));
        d.Add(new MappingRule("S", "ै", "matra"));
        d.Add(new MappingRule("a", "ं", "sign"));
        d.Add(new MappingRule("¡", "ँ", "sign"));
        d.Add(new MappingRule("%", "ः", "sign"));
        d.Add(new MappingRule("W", "ॅ", "matra"));
        d.Add(new MappingRule("·", "ऽ", "sign"));
        d.Add(new MappingRule("•", "ऽ", "sign"));
        d.Add(new MappingRule("∙", "ऽ", "sign"));
        d.Add(new MappingRule("~j", "्र", "rakar"));
        d.Add(new MappingRule("z", "्र", "rakar"));
        d.Add(new MappingRule("ª", "्र", "rakar"));
        d.Add(new MappingRule("~", "्", "halant"));
        d.Add(new MappingRule("+", "़", "nukta"));
        d.Add(new MappingRule("\\", "?", "punctuation"));
        d.Add(new MappingRule("^", "'", "punctuation"));
        d.Add(new MappingRule("*", "'", "punctuation"));
        d.Add(new MappingRule("Þ", "\"", "punctuation"));
        d.Add(new MappingRule("ß", "\"", "punctuation"));
        d.Add(new MappingRule("(", ";", "punctuation"));
        d.Add(new MappingRule("¼", "(", "punctuation"));
        d.Add(new MappingRule("½", ")", "punctuation"));
        d.Add(new MappingRule("¿", "{", "punctuation"));
        d.Add(new MappingRule("À", "}", "punctuation"));
        d.Add(new MappingRule("¾", "=", "punctuation"));
        d.Add(new MappingRule("A", "।", "punctuation"));
        d.Add(new MappingRule("-", ".", "punctuation"));
        d.Add(new MappingRule("&", "-", "punctuation"));
        d.Add(new MappingRule("]", ",", "punctuation"));
        d.Add(new MappingRule("@", "/", "punctuation"));
        d.Add(new MappingRule("ñ", "॰", "symbol"));
        d.Add(new MappingRule("$", "+", "punctuation"));
        d.Add(new MappingRule("!", "!", "punctuation"));

        // Encode rules (Canonical Unicode -> Kruti Dev 010)
        var e = profile.EncodeRules;
        e.Add(new MappingRule(iMarker, "f", "matra_prebase"));
        e.Add(new MappingRule(iaMarker, "Ç", "matra_prebase_anusvara"));
        e.Add(new MappingRule(rMarker, "Z", "reph"));

        // Nukta (fully reversible!)
        e.Add(new MappingRule("फ़्", "¶+", "nukta"));
        e.Add(new MappingRule("क़", "d+", "nukta"));
        e.Add(new MappingRule("ख़्", "[+", "nukta"));
        e.Add(new MappingRule("ख़", "[k+", "nukta"));
        e.Add(new MappingRule("ग़", "x+", "nukta"));
        e.Add(new MappingRule("ज़्", "T+", "nukta"));
        e.Add(new MappingRule("ज़", "t+", "nukta"));
        e.Add(new MappingRule("ड़", "M+", "nukta"));
        e.Add(new MappingRule("ढ़", "<+", "nukta"));
        e.Add(new MappingRule("फ़", "Q+", "nukta"));
        e.Add(new MappingRule("य़", ";+", "nukta"));
        e.Add(new MappingRule("ऱ", "j+", "nukta"));
        e.Add(new MappingRule("ऩ", "u+", "nukta"));

        // Conjuncts & ligatures
        e.Add(new MappingRule("त्त्", "Ù", "conjunct"));
        e.Add(new MappingRule("त्त", "Ùk", "conjunct"));
        e.Add(new MappingRule("क्त", "ä", "conjunct"));
        e.Add(new MappingRule("ख्र", "£", "conjunct"));
        e.Add(new MappingRule("दृ", "–", "conjunct"));
        e.Add(new MappingRule("कृ", "Ñ", "conjunct"));
        e.Add(new MappingRule("न्न", "é", "conjunct"));
        e.Add(new MappingRule("न्न्", "™", "conjunct"));
        e.Add(new MappingRule("ह्न", "à", "conjunct"));
        e.Add(new MappingRule("ह्य", "á", "conjunct"));
        e.Add(new MappingRule("हृ", "â", "conjunct"));
        e.Add(new MappingRule("ह्म", "ã", "conjunct"));
        e.Add(new MappingRule("ह्र", "ºz", "conjunct"));
        e.Add(new MappingRule("ह्", "º", "half"));
        e.Add(new MappingRule("द्द", "í", "conjunct"));
        e.Add(new MappingRule("द्भ", "ö", "conjunct"));
        e.Add(new MappingRule("द्म", "ù", "conjunct"));
        e.Add(new MappingRule("क्ष्", "{", "conjunct"));
        e.Add(new MappingRule("क्ष", "{k", "conjunct"));
        e.Add(new MappingRule("त्र्", "«", "conjunct"));
        e.Add(new MappingRule("त्र", "=", "conjunct"));
        e.Add(new MappingRule("ज्ञ्", "K~", "conjunct"));
        e.Add(new MappingRule("ज्ञ", "K", "conjunct"));
        e.Add(new MappingRule("छ्य", "Nî", "conjunct"));
        e.Add(new MappingRule("ट्य", "Vî", "conjunct"));
        e.Add(new MappingRule("ठ्य", "Bî", "conjunct"));
        e.Add(new MappingRule("ड्य", "Mî", "conjunct"));
        e.Add(new MappingRule("ढ्य", "<î", "conjunct"));
        e.Add(new MappingRule("द्य", "|", "conjunct"));
        e.Add(new MappingRule("द्व", "}", "conjunct"));
        e.Add(new MappingRule("द्ध", ")", "conjunct"));
        e.Add(new MappingRule("ठ्ठ", "ð", "conjunct"));
        e.Add(new MappingRule("श्व", "Üo", "conjunct"));
        e.Add(new MappingRule("श्र्", "Üz", "conjunct"));
        e.Add(new MappingRule("शृ", "Ük`", "conjunct"));
        e.Add(new MappingRule("श्र", "J", "conjunct"));
        e.Add(new MappingRule("ट्र", "Vª", "rakar"));
        e.Add(new MappingRule("ठ्र", "Bª", "rakar"));
        e.Add(new MappingRule("ड्र", "Mª", "rakar"));
        e.Add(new MappingRule("ढ्र", "<ª", "rakar"));
        e.Add(new MappingRule("छ्र", "Nª", "rakar"));
        e.Add(new MappingRule("क्र", "Ø", "conjunct"));
        e.Add(new MappingRule("फ्र", "Ý", "conjunct"));
        e.Add(new MappingRule("द्र", "æ", "conjunct"));
        e.Add(new MappingRule("प्र", "ç", "conjunct"));
        e.Add(new MappingRule("ग्र", "xz", "conjunct"));
        e.Add(new MappingRule("स्त्र", "ó", "conjunct"));
        e.Add(new MappingRule("क्क", "ô", "conjunct"));
        e.Add(new MappingRule("ट्ट", "ê", "conjunct"));
        e.Add(new MappingRule("ट्ठ", "ë", "conjunct"));
        e.Add(new MappingRule("ड्ड", "ì", "conjunct"));
        e.Add(new MappingRule("ड्ढ", "ï", "conjunct"));
        e.Add(new MappingRule("रु", "#", "conjunct"));
        e.Add(new MappingRule("रू", ":", "conjunct"));

        // Independent vowels
        e.Add(new MappingRule("ऑ", "v‚", "vowel"));
        e.Add(new MappingRule("ओ", "vks", "vowel"));
        e.Add(new MappingRule("औ", "vkS", "vowel"));
        e.Add(new MappingRule("आ", "vk", "vowel"));
        e.Add(new MappingRule("अ", "v", "vowel"));
        e.Add(new MappingRule("ई", "bZ", "vowel"));
        e.Add(new MappingRule("इ", "b", "vowel"));
        e.Add(new MappingRule("उ", "m", "vowel"));
        e.Add(new MappingRule("ऊ", "Å", "vowel"));
        e.Add(new MappingRule("ऐ", ",s", "vowel"));
        e.Add(new MappingRule("ए", ",", "vowel"));
        e.Add(new MappingRule("ऋ", "_", "vowel"));

        // Consonants & half-consonants
        e.Add(new MappingRule("क्", "D", "half"));
        e.Add(new MappingRule("क", "d", "consonant"));
        e.Add(new MappingRule("ख्", "[", "half"));
        e.Add(new MappingRule("ख", "[k", "consonant"));
        e.Add(new MappingRule("ग्", "X", "half"));
        e.Add(new MappingRule("ग", "x", "consonant"));
        e.Add(new MappingRule("घ्", "?", "half"));
        e.Add(new MappingRule("घ", "?k", "consonant"));
        e.Add(new MappingRule("ङ", "³", "consonant"));
        e.Add(new MappingRule("च्", "P", "half"));
        e.Add(new MappingRule("च", "p", "consonant"));
        e.Add(new MappingRule("छ", "N", "consonant"));
        e.Add(new MappingRule("ज्", "T", "half"));
        e.Add(new MappingRule("ज", "t", "consonant"));
        e.Add(new MappingRule("झ्", "÷", "half"));
        e.Add(new MappingRule("झ", ">", "consonant"));
        e.Add(new MappingRule("ञ", "¥", "consonant"));
        e.Add(new MappingRule("ट", "V", "consonant"));
        e.Add(new MappingRule("ठ", "B", "consonant"));
        e.Add(new MappingRule("ड", "M", "consonant"));
        e.Add(new MappingRule("ढ", "<", "consonant"));
        e.Add(new MappingRule("ण्", ".", "half"));
        e.Add(new MappingRule("ण", ".k", "consonant"));
        e.Add(new MappingRule("त्", "R", "half"));
        e.Add(new MappingRule("त", "r", "consonant"));
        e.Add(new MappingRule("थ्", "F", "half"));
        e.Add(new MappingRule("थ", "Fk", "consonant"));
        e.Add(new MappingRule("द", "n", "consonant"));
        e.Add(new MappingRule("ध्", "/", "half"));
        e.Add(new MappingRule("ध", "/k", "consonant"));
        e.Add(new MappingRule("न्", "U", "half"));
        e.Add(new MappingRule("न", "u", "consonant"));
        e.Add(new MappingRule("प्", "I", "half"));
        e.Add(new MappingRule("प", "i", "consonant"));
        e.Add(new MappingRule("फ्", "¶", "half"));
        e.Add(new MappingRule("फ", "Q", "consonant"));
        e.Add(new MappingRule("ब्", "C", "half"));
        e.Add(new MappingRule("ब", "c", "consonant"));
        e.Add(new MappingRule("भ्", "H", "half"));
        e.Add(new MappingRule("भ", "Hk", "consonant"));
        e.Add(new MappingRule("म्", "E", "half"));
        e.Add(new MappingRule("म", "e", "consonant"));
        e.Add(new MappingRule("य्", "¸", "half"));
        e.Add(new MappingRule("य", ";", "consonant"));
        e.Add(new MappingRule("र", "j", "consonant"));
        e.Add(new MappingRule("ल्", "Y", "half"));
        e.Add(new MappingRule("ल", "y", "consonant"));
        e.Add(new MappingRule("ळ", "G", "consonant"));
        e.Add(new MappingRule("व्", "O", "half"));
        e.Add(new MappingRule("व", "o", "consonant"));
        e.Add(new MappingRule("श्", "'", "half"));
        e.Add(new MappingRule("श", "'k", "consonant"));
        e.Add(new MappingRule("ष्", "\"", "half"));
        e.Add(new MappingRule("ष", "\"k", "consonant"));
        e.Add(new MappingRule("स्", "L", "half"));
        e.Add(new MappingRule("स", "l", "consonant"));
        e.Add(new MappingRule("ह", "g", "consonant"));

        // Matras, signs, digits & punctuation
        e.Add(new MappingRule("ॉ", "‚", "matra"));
        e.Add(new MappingRule("ो", "ks", "matra"));
        e.Add(new MappingRule("ौ", "kS", "matra"));
        e.Add(new MappingRule("ा", "k", "matra"));
        e.Add(new MappingRule("ी", "h", "matra"));
        e.Add(new MappingRule("ु", "q", "matra"));
        e.Add(new MappingRule("ू", "w", "matra"));
        e.Add(new MappingRule("ृ", "`", "matra"));
        e.Add(new MappingRule("े", "s", "matra"));
        e.Add(new MappingRule("ै", "S", "matra"));
        e.Add(new MappingRule("ं", "a", "sign"));
        e.Add(new MappingRule("ँ", "¡", "sign"));
        e.Add(new MappingRule("ः", "%", "sign"));
        e.Add(new MappingRule("ॅ", "W", "matra"));
        e.Add(new MappingRule("ऽ", "·", "sign"));
        e.Add(new MappingRule("्र", "z", "rakar"));
        e.Add(new MappingRule("्", "~", "halant"));
        e.Add(new MappingRule("़", "+", "nukta"));

        // Devanagari digits
        e.Add(new MappingRule("०", "å", "digit"));
        e.Add(new MappingRule("१", "ƒ", "digit"));
        e.Add(new MappingRule("२", "„", "digit"));
        e.Add(new MappingRule("३", "…", "digit"));
        e.Add(new MappingRule("४", "†", "digit"));
        e.Add(new MappingRule("५", "‡", "digit"));
        e.Add(new MappingRule("६", "ˆ", "digit"));
        e.Add(new MappingRule("७", "‰", "digit"));
        e.Add(new MappingRule("८", "Š", "digit"));
        e.Add(new MappingRule("९", "‹", "digit"));

        // Punctuation
        e.Add(new MappingRule("।", "A", "punctuation"));
        e.Add(new MappingRule("॥", "AA", "punctuation"));
        e.Add(new MappingRule("?", "\\", "punctuation"));
        e.Add(new MappingRule(".", "-", "punctuation"));
        e.Add(new MappingRule("-", "&", "punctuation"));
        e.Add(new MappingRule(",", "]", "punctuation"));
        e.Add(new MappingRule(";", "(", "punctuation"));
        e.Add(new MappingRule("(", "¼", "punctuation"));
        e.Add(new MappingRule(")", "½", "punctuation"));
        e.Add(new MappingRule("{", "¿", "punctuation"));
        e.Add(new MappingRule("}", "À", "punctuation"));
        e.Add(new MappingRule("=", "¾", "punctuation"));
        e.Add(new MappingRule("/", "@", "punctuation"));
        e.Add(new MappingRule("+", "$", "punctuation"));
        e.Add(new MappingRule("॰", "ñ", "symbol"));
        e.Add(new MappingRule(":", "%", "punctuation", isAmbiguous: true));
        e.Add(new MappingRule("\"", "Þ", "punctuation"));
        e.Add(new MappingRule("'", "^", "punctuation"));

        profile.SignatureTokens.AddRange(new[] { "vk", "vks", "vkS", "bZ", "esa", "dh", "dk", "gS", "ds", "fd", "A" });
        foreach (var r in d)
        {
            foreach (var ch in r.Source) profile.KnownEncodedCharacters.Add(ch);
        }
        foreach (var ch in "0123456789 \t\r\n") profile.KnownEncodedCharacters.Add(ch);

        return profile;
    }
}
