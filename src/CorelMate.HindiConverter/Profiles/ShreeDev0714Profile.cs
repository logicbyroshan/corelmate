using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

/// <summary>
/// Verified Shree Dev 0714 (Series-07 / 0702 / 0714) encoding profile.
/// Distinct from Shree Lipi Classic (uses '{'/'['/p for short-i, 'o' for e-matra, 'n' for प, '~' for ब).
/// Cross-verified against canonical ShreeDev0714/0702 reference mapping tables.
/// </summary>
public static class ShreeDev0714Profile
{
    public const string ProfileId = "shreedev_0714";

    public static EncodingProfile Create()
    {
        var profile = new EncodingProfile
        {
            Id = ProfileId,
            DisplayName = "Shree Dev 0714",
            Family = "Shree Dev",
            Version = "0714 / 0702 (Shree-Dev Series-07)",
            IsUnicode = false,
            SupportsDecode = true,
            SupportsEncode = true,
            VerificationStatus = VerificationStatus.VerifiedComplete,
            MappingSource = "Verified against canonical Shree-Dev-0714 / Shree-Dev-0702 mapping specification",
            VerificationNotes = "Full bidirectional mapping for vowels, consonants, matras, half-forms, conjuncts, reph (©), rakar («), nukta (µ), and short-i ({).",
            DefaultFontName = "SHREE-DEV-0714",
            Reordering = new ReorderingConfig
            {
                UsesPreBaseShortI = true,
                ShortITokens = new[] { "{", "[", "p" },
                ShortIWithAnusvaraTokens = new[] { "q" },
                EncodedShortIToken = "{",
                UsesPostClusterReph = true,
                RephTokens = new[] { "©" },
                EncodedRephToken = "©"
            }
        };

        profile.FontPresets.AddRange(new[] { "SHREE-DEV-0714", "SHREE-DEV-0708", "SHREE-DEV-0702", "Shree-Dev7-0714" });
        profile.FontNameHints.AddRange(new[] { "SHREE-DEV-0714", "Shree-Dev-0714", "Shree Dev 0714", "SHREE-DEV-07", "ShreeDev" });

        // Composite pre-reordering glyphs in Shree Dev 0714
        profile.Reordering.PreReorderingExpansions.AddRange(new[]
        {
            new MappingRule("ª", "§©", "anusvara_reph"),
            new MappingRule("£", "¡©", "ai_reph"),
            new MappingRule("¤", "¢©", "ai_anusvara_reph"),
            new MappingRule("u", "r©", "ee_reph"),
            new MappingRule("v", "t©", "ee_anusvara_reph"),
            new MappingRule("}", "o©", "e_reph"),
            new MappingRule("]", "|©", "e_anusvara_reph")
        });

        var d = profile.DecodeRules;
        var iMarker = MatraReordering.InternalShortIMarker;
        var iaMarker = MatraReordering.InternalShortIAnusvaraMarker;
        var rMarker = MatraReordering.InternalRephMarker;

        // Visual reordering markers
        d.Add(new MappingRule("{", iMarker, "matra_prebase"));
        d.Add(new MappingRule("[", iMarker, "matra_prebase"));
        d.Add(new MappingRule("p", iMarker, "matra_prebase"));
        d.Add(new MappingRule("q", iaMarker, "matra_prebase_anusvara"));
        d.Add(new MappingRule("©", rMarker, "reph"));

        // Strip formatting joiner artifacts used in Shree Dev 0714
        d.Add(new MappingRule("$", "", "joiner"));
        d.Add(new MappingRule(">", "", "joiner"));

        // Independent vowels
        d.Add(new MappingRule("Am¡", "औ", "vowel"));
        d.Add(new MappingRule("Amo", "ओ", "vowel"));
        d.Add(new MappingRule("Am°", "ऑ", "vowel"));
        d.Add(new MappingRule("Am", "आ", "vowel"));
        d.Add(new MappingRule("A", "अ", "vowel"));
        d.Add(new MappingRule("B©", "ई", "vowel"));
        d.Add(new MappingRule("B", "इ", "vowel"));
        d.Add(new MappingRule("C", "उ", "vowel"));
        d.Add(new MappingRule("D", "ऊ", "vowel"));
        d.Add(new MappingRule("F", "ऋ", "vowel"));
        d.Add(new MappingRule("G", "ॠ", "vowel"));
        d.Add(new MappingRule("Eo", "ऐ", "vowel"));
        d.Add(new MappingRule("E", "ए", "vowel"));

        // Nukta consonants
        d.Add(new MappingRule("µH", "क़", "nukta"));
        d.Add(new MappingRule("™", "ख़्", "nukta"));
        d.Add(new MappingRule("˜", "ख़", "nukta"));
        d.Add(new MappingRule("µI", "ख़", "nukta"));
        d.Add(new MappingRule("µJ", "ग़", "nukta"));
        d.Add(new MappingRule("µO", "ज़", "nukta"));
        d.Add(new MappingRule("µS", "ड़", "nukta"));
        d.Add(new MappingRule("µT", "ढ़", "nukta"));
        d.Add(new MappingRule("µ\\", "फ़", "nukta"));

        // Conjuncts & special ligatures (longer multi-char sequences before standalone '—')
        d.Add(new MappingRule("N—>", "छ्र", "rakar"));
        d.Add(new MappingRule("N—", "छ्र", "rakar"));
        d.Add(new MappingRule("Q—>", "ट्र", "rakar"));
        d.Add(new MappingRule("Q—", "ट्र", "rakar"));
        d.Add(new MappingRule("S—>", "ड्र", "rakar"));
        d.Add(new MappingRule("S—", "ड्र", "rakar"));
        d.Add(new MappingRule("T—>", "ढ्र", "rakar"));
        d.Add(new MappingRule("T—", "ढ्र", "rakar"));
        d.Add(new MappingRule("N\u00AD", "छ्र", "rakar"));
        d.Add(new MappingRule("Q\u00AD", "ट्र", "rakar"));
        d.Add(new MappingRule("R\u00AD", "ठ्र", "rakar"));
        d.Add(new MappingRule("S\u00AD", "ड्र", "rakar"));
        d.Add(new MappingRule("T\u00AD", "ढ्र", "rakar"));
        d.Add(new MappingRule("µÁ", "ज़्", "nukta"));
        d.Add(new MappingRule("ú", "क्ष्", "conjunct"));
        d.Add(new MappingRule("j", "क्ष", "conjunct"));
        d.Add(new MappingRule("k", "ज्ञ", "conjunct"));
        d.Add(new MappingRule("l", "श्र", "conjunct"));
        d.Add(new MappingRule("Ì", "त्र", "conjunct"));
        d.Add(new MappingRule("Í", "त्र्", "conjunct"));
        d.Add(new MappingRule("Îm", "त्त", "conjunct"));
        d.Add(new MappingRule("Î", "त्त्", "conjunct"));
        d.Add(new MappingRule("®", "्रु", "rakar"));
        d.Add(new MappingRule("¯", "्रू", "rakar"));
        d.Add(new MappingRule("é", "रु", "conjunct"));
        d.Add(new MappingRule("ê", "रू", "conjunct"));
        d.Add(new MappingRule("#", "ञ्च्", "conjunct"));
        d.Add(new MappingRule("‚", "ज्ज्", "conjunct"));
        d.Add(new MappingRule("ƒ", "च्च", "conjunct"));
        d.Add(new MappingRule("„", "ल्ल", "conjunct"));
        d.Add(new MappingRule("†", "ह्ण", "conjunct"));
        d.Add(new MappingRule("‡", "ह्ल", "conjunct"));
        d.Add(new MappingRule("ˆ", "ह्व", "conjunct"));
        d.Add(new MappingRule("‰", "्व", "conjunct"));
        d.Add(new MappingRule("’", "ङ्क", "conjunct"));
        d.Add(new MappingRule("“", "ङ्ख", "conjunct"));
        d.Add(new MappingRule("”", "ङ्ग", "conjunct"));
        d.Add(new MappingRule("•", "ङ्घ", "conjunct"));
        d.Add(new MappingRule("¬", "ङ्क्ष", "conjunct"));
        d.Add(new MappingRule("–", "ह्न", "conjunct"));
        d.Add(new MappingRule("—", "ड्ढ", "conjunct"));
        d.Add(new MappingRule("œ", "श्व", "conjunct"));
        d.Add(new MappingRule("³", "्न", "conjunct"));
        d.Add(new MappingRule("¶", "ङ्म", "conjunct"));
        d.Add(new MappingRule("¸", "क्क", "conjunct"));
        d.Add(new MappingRule("¹", "क्व", "conjunct"));
        d.Add(new MappingRule("º", "क्त", "conjunct"));
        d.Add(new MappingRule("¼", "ख्र", "conjunct"));
        d.Add(new MappingRule("Ã", "झ्र", "conjunct"));
        d.Add(new MappingRule("¾", "ग्न", "conjunct"));
        d.Add(new MappingRule("Å", "ट्ट", "conjunct"));
        d.Add(new MappingRule("Æ", "ट्ठ", "conjunct"));
        d.Add(new MappingRule("Ç", "ठ्ठ", "conjunct"));
        d.Add(new MappingRule("È", "ड्ड", "conjunct"));
        d.Add(new MappingRule("É", "ड्ढ", "conjunct"));
        d.Add(new MappingRule("Ð", "द्र", "conjunct"));
        d.Add(new MappingRule("Ñ", "दृ", "conjunct"));
        d.Add(new MappingRule("Ò", "द्ग", "conjunct"));
        d.Add(new MappingRule("Ó", "द्घ", "conjunct"));
        d.Add(new MappingRule("Ô", "द्द", "conjunct"));
        d.Add(new MappingRule("Õ", "द्ध", "conjunct"));
        d.Add(new MappingRule("Ö", "द्न", "conjunct"));
        d.Add(new MappingRule("×", "द्ब", "conjunct"));
        d.Add(new MappingRule("Ø", "द्भ", "conjunct"));
        d.Add(new MappingRule("Ù", "द्म", "conjunct"));
        d.Add(new MappingRule("Ú", "द्य", "conjunct"));
        d.Add(new MappingRule("Û", "द्व", "conjunct"));
        d.Add(new MappingRule("Þ", "न्न", "conjunct"));
        d.Add(new MappingRule("à", "प्र", "conjunct"));
        d.Add(new MappingRule("á", "प्त", "conjunct"));
        d.Add(new MappingRule("ï", "ष्ट", "conjunct"));
        d.Add(new MappingRule("ð", "ष्ठ", "conjunct"));
        d.Add(new MappingRule("ò", "स्र", "conjunct"));
        d.Add(new MappingRule("ó", "स्त्र", "conjunct"));
        d.Add(new MappingRule("õ", "ह्र", "conjunct"));
        d.Add(new MappingRule("ö", "हृ", "conjunct"));
        d.Add(new MappingRule("÷", "ह्म", "conjunct"));
        d.Add(new MappingRule("ø", "ह्य", "conjunct"));
        d.Add(new MappingRule("ü", "श्च", "conjunct"));
        d.Add(new MappingRule("ý", "श्न", "conjunct"));
        d.Add(new MappingRule("ç", "्य", "conjunct"));
        d.Add(new MappingRule("Œ", "्र", "rakar"));
        d.Add(new MappingRule("´", "्र", "rakar"));
        d.Add(new MappingRule("«", "्र", "rakar"));

        // Consonants & half-consonants
        d.Add(new MappingRule("Š", "क्", "half"));
        d.Add(new MappingRule("»", "ख्", "half"));
        d.Add(new MappingRule("½", "ग्", "half"));
        d.Add(new MappingRule("¿", "घ्", "half"));
        d.Add(new MappingRule("H", "क", "consonant"));
        d.Add(new MappingRule("I", "ख", "consonant"));
        d.Add(new MappingRule("J", "ग", "consonant"));
        d.Add(new MappingRule("K", "घ", "consonant"));
        d.Add(new MappingRule("L", "ङ", "consonant"));
        d.Add(new MappingRule("À", "च्", "half"));
        d.Add(new MappingRule("Á", "ज्", "half"));
        d.Add(new MappingRule("Â", "झ्", "half"));
        d.Add(new MappingRule("Ä", "ञ्", "half"));
        d.Add(new MappingRule("M", "च", "consonant"));
        d.Add(new MappingRule("N", "छ", "consonant"));
        d.Add(new MappingRule("O", "ज", "consonant"));
        d.Add(new MappingRule("P", "झ", "consonant"));
        d.Add(new MappingRule("Q", "ट", "consonant"));
        d.Add(new MappingRule("R", "ठ", "consonant"));
        d.Add(new MappingRule("S", "ड", "consonant"));
        d.Add(new MappingRule("T", "ढ", "consonant"));
        d.Add(new MappingRule("Ê", "ण्", "half"));
        d.Add(new MappingRule("U", "ण", "consonant"));
        d.Add(new MappingRule("Ë", "त्", "half"));
        d.Add(new MappingRule("Ï", "थ्", "half"));
        d.Add(new MappingRule("Ü", "ध्", "half"));
        d.Add(new MappingRule("Ý", "न्", "half"));
        d.Add(new MappingRule("V", "त", "consonant"));
        d.Add(new MappingRule("W", "थ", "consonant"));
        d.Add(new MappingRule("X", "द", "consonant"));
        d.Add(new MappingRule("Y", "ध", "consonant"));
        d.Add(new MappingRule("Z", "न", "consonant"));
        d.Add(new MappingRule("ß", "प्", "half"));
        d.Add(new MappingRule("â", "फ्", "half"));
        d.Add(new MappingRule("ã", "ब्", "half"));
        d.Add(new MappingRule("ä", "भ्", "half"));
        d.Add(new MappingRule("å", "म्", "half"));
        d.Add(new MappingRule("n", "प", "consonant"));
        d.Add(new MappingRule("\\", "फ", "consonant"));
        d.Add(new MappingRule("~", "ब", "consonant"));
        d.Add(new MappingRule("^", "भ", "consonant"));
        d.Add(new MappingRule("_", "म", "consonant"));
        d.Add(new MappingRule("æ", "य्", "half"));
        d.Add(new MappingRule("ë", "ल्", "half"));
        d.Add(new MappingRule("ì", "व्", "half"));
        d.Add(new MappingRule("í", "श्", "half"));
        d.Add(new MappingRule("û", "श्", "half"));
        d.Add(new MappingRule("î", "ष्", "half"));
        d.Add(new MappingRule("ù", "ळ्", "half"));
        d.Add(new MappingRule("ñ", "स्", "half"));
        d.Add(new MappingRule("ô", "ह्", "half"));
        d.Add(new MappingRule("`", "य", "consonant"));
        d.Add(new MappingRule("a", "र", "consonant"));
        d.Add(new MappingRule("b", "ल", "consonant"));
        d.Add(new MappingRule("c", "ल", "consonant"));
        d.Add(new MappingRule("d", "व", "consonant"));
        d.Add(new MappingRule("e", "श", "consonant"));
        d.Add(new MappingRule("f", "ष", "consonant"));
        d.Add(new MappingRule("g", "स", "consonant"));
        d.Add(new MappingRule("h", "ह", "consonant"));
        d.Add(new MappingRule("i", "ळ", "consonant"));

        // Matras, signs & punctuation
        d.Add(new MappingRule("mo", "ो", "matra"));
        d.Add(new MappingRule("m¡", "ौ", "matra"));
        d.Add(new MappingRule("m°", "ॉ", "matra"));
        d.Add(new MappingRule("m", "ा", "matra"));
        d.Add(new MappingRule("r", "ी", "matra"));
        d.Add(new MappingRule("s", "ी", "matra"));
        d.Add(new MappingRule("t", "ीं", "matra"));
        d.Add(new MappingRule("ww", "ु", "matra"));
        d.Add(new MappingRule("w", "ु", "matra"));
        d.Add(new MappingRule("x", "ु", "matra"));
        d.Add(new MappingRule("þ", "ु", "matra"));
        d.Add(new MappingRule("y", "ू", "matra"));
        d.Add(new MappingRule("z", "ू", "matra"));
        d.Add(new MappingRule("ÿ", "ू", "matra"));
        d.Add(new MappingRule("¥", "ृ", "matra"));
        d.Add(new MappingRule("¦", "ॄ", "matra"));
        d.Add(new MappingRule("|", "ें", "matra"));
        d.Add(new MappingRule("o", "े", "matra"));
        d.Add(new MappingRule("¡", "ै", "matra"));
        d.Add(new MappingRule("¢", "ैं", "matra"));
        d.Add(new MappingRule("°", "ॅ", "matra"));
        d.Add(new MappingRule("…", "ः", "sign"));
        d.Add(new MappingRule("§§", "ं", "sign"));
        d.Add(new MappingRule("§", "ं", "sign"));
        d.Add(new MappingRule("¨", "ं", "sign"));
        d.Add(new MappingRule("±", "ँ", "sign"));
        d.Add(new MappingRule("µ", "़", "nukta"));
        d.Add(new MappingRule("²", "्", "halant"));
        d.Add(new MappingRule("›", "ॐ", "symbol"));
        d.Add(new MappingRule("@", "ऽ", "sign"));
        d.Add(new MappingRule("&", "।", "punctuation"));
        d.Add(new MappingRule("\"", "‘", "punctuation"));
        d.Add(new MappingRule("'", "’", "punctuation"));

        // Encode rules (Canonical Unicode -> Shree Dev 0714)
        var e = profile.EncodeRules;
        e.Add(new MappingRule(iMarker, "{", "matra_prebase"));
        e.Add(new MappingRule(iaMarker, "q", "matra_prebase_anusvara"));
        e.Add(new MappingRule(rMarker, "©", "reph"));

        // Pre-matra positional ligatures (matra sits before right stem '$'/'>')
        e.Add(new MappingRule("के", "Ho$", "conjunct"));
        e.Add(new MappingRule("ङे", "Lo>", "conjunct"));
        e.Add(new MappingRule("छे", "No>", "conjunct"));
        e.Add(new MappingRule("टे", "Qo>", "conjunct"));
        e.Add(new MappingRule("ठे", "Ro>", "conjunct"));
        e.Add(new MappingRule("डे", "So>", "conjunct"));
        e.Add(new MappingRule("ढे", "To>", "conjunct"));
        e.Add(new MappingRule("ळे", "io>", "conjunct"));
        e.Add(new MappingRule("हे", "ho>", "conjunct"));
        e.Add(new MappingRule("ऊँ", "D±$", "vowel"));

        // Nukta
        e.Add(new MappingRule("क़", "µH$", "nukta"));
        e.Add(new MappingRule("ख़्", "™", "nukta"));
        e.Add(new MappingRule("ख़", "˜", "nukta"));
        e.Add(new MappingRule("ग़", "µJ", "nukta"));
        e.Add(new MappingRule("ज़्", "µÁ", "nukta"));
        e.Add(new MappingRule("ज़", "µO", "nukta"));
        e.Add(new MappingRule("ड़", "µS>", "nukta"));
        e.Add(new MappingRule("ढ़", "µT>", "nukta"));
        e.Add(new MappingRule("फ़", "µ\\$", "nukta"));

        // Conjuncts
        e.Add(new MappingRule("क्ष्", "ú", "conjunct"));
        e.Add(new MappingRule("क्ष", "j", "conjunct"));
        e.Add(new MappingRule("ज्ञ", "k", "conjunct"));
        e.Add(new MappingRule("श्र", "l", "conjunct"));
        e.Add(new MappingRule("त्र्", "Í", "conjunct"));
        e.Add(new MappingRule("त्र", "Ì", "conjunct"));
        e.Add(new MappingRule("त्त्", "Î", "conjunct"));
        e.Add(new MappingRule("त्त", "Îm", "conjunct"));
        e.Add(new MappingRule("ञ्च्", "#", "conjunct"));
        e.Add(new MappingRule("ज्ज्", "‚", "conjunct"));
        e.Add(new MappingRule("च्च", "ƒ", "conjunct"));
        e.Add(new MappingRule("ल्ल", "„", "conjunct"));
        e.Add(new MappingRule("ह्ण", "†", "conjunct"));
        e.Add(new MappingRule("ह्ल", "‡", "conjunct"));
        e.Add(new MappingRule("ह्व", "ˆ", "conjunct"));
        e.Add(new MappingRule("ङ्क", "’>", "conjunct"));
        e.Add(new MappingRule("ङ्ख", "“", "conjunct"));
        e.Add(new MappingRule("ङ्ग", "”", "conjunct"));
        e.Add(new MappingRule("ङ्घ", "•", "conjunct"));
        e.Add(new MappingRule("ङ्क्ष", "¬", "conjunct"));
        e.Add(new MappingRule("ङ्म", "¶", "conjunct"));
        e.Add(new MappingRule("क्त", "º$", "conjunct"));
        e.Add(new MappingRule("क्क", "¸$", "conjunct"));
        e.Add(new MappingRule("क्व", "¹", "conjunct"));
        e.Add(new MappingRule("ख्र", "¼", "conjunct"));
        e.Add(new MappingRule("झ्र", "Ã", "conjunct"));
        e.Add(new MappingRule("ग्न", "¾", "conjunct"));
        e.Add(new MappingRule("प्र", "à", "conjunct"));
        e.Add(new MappingRule("प्त", "á", "conjunct"));
        e.Add(new MappingRule("द्र", "Ð", "conjunct"));
        e.Add(new MappingRule("दृ", "Ñ", "conjunct"));
        e.Add(new MappingRule("द्ग", "Ò", "conjunct"));
        e.Add(new MappingRule("द्घ", "Ó", "conjunct"));
        e.Add(new MappingRule("द्द", "Ô", "conjunct"));
        e.Add(new MappingRule("द्ध", "Õ", "conjunct"));
        e.Add(new MappingRule("द्न", "Ö", "conjunct"));
        e.Add(new MappingRule("द्ब", "×", "conjunct"));
        e.Add(new MappingRule("द्भ", "Ø", "conjunct"));
        e.Add(new MappingRule("द्म", "Ù", "conjunct"));
        e.Add(new MappingRule("द्य", "Ú", "conjunct"));
        e.Add(new MappingRule("द्व", "Û", "conjunct"));
        e.Add(new MappingRule("न्न", "Þ", "conjunct"));
        e.Add(new MappingRule("ष्ट", "ï", "conjunct"));
        e.Add(new MappingRule("ष्ठ", "ð", "conjunct"));
        e.Add(new MappingRule("स्र", "ò", "conjunct"));
        e.Add(new MappingRule("स्त्र", "ó", "conjunct"));
        e.Add(new MappingRule("ह्र", "õ", "conjunct"));
        e.Add(new MappingRule("हृ", "ö", "conjunct"));
        e.Add(new MappingRule("ह्म", "÷", "conjunct"));
        e.Add(new MappingRule("ह्य", "ø", "conjunct"));
        e.Add(new MappingRule("ह्न", "–", "conjunct"));
        e.Add(new MappingRule("ट्ट", "Å", "conjunct"));
        e.Add(new MappingRule("ट्ठ", "Æ", "conjunct"));
        e.Add(new MappingRule("ठ्ठ", "Ç", "conjunct"));
        e.Add(new MappingRule("ड्ड", "È", "conjunct"));
        e.Add(new MappingRule("ड्ढ", "É", "conjunct"));
        e.Add(new MappingRule("श्व", "œ", "conjunct"));
        e.Add(new MappingRule("श्च", "ü", "conjunct"));
        e.Add(new MappingRule("श्न", "ý", "conjunct"));
        e.Add(new MappingRule("छ्र", "N—>", "rakar"));
        e.Add(new MappingRule("ट्र", "Q—>", "rakar"));
        e.Add(new MappingRule("ड्र", "S—>", "rakar"));
        e.Add(new MappingRule("ढ्र", "T—>", "rakar"));
        e.Add(new MappingRule("्य", "ç", "conjunct"));
        e.Add(new MappingRule("रु", "é", "conjunct"));
        e.Add(new MappingRule("रू", "ê", "conjunct"));
        e.Add(new MappingRule("्रु", "®", "rakar"));
        e.Add(new MappingRule("्रू", "¯", "rakar"));
        e.Add(new MappingRule("्र", "«", "rakar"));

        // Vowels
        e.Add(new MappingRule("औ", "Am¡", "vowel"));
        e.Add(new MappingRule("ओ", "Amo", "vowel"));
        e.Add(new MappingRule("ऑ", "Am°", "vowel"));
        e.Add(new MappingRule("आ", "Am", "vowel"));
        e.Add(new MappingRule("अ", "A", "vowel"));
        e.Add(new MappingRule("ई", "B©", "vowel"));
        e.Add(new MappingRule("इ", "B", "vowel"));
        e.Add(new MappingRule("उ", "C", "vowel"));
        e.Add(new MappingRule("ऊ", "D$", "vowel"));
        e.Add(new MappingRule("ऋ", "F", "vowel"));
        e.Add(new MappingRule("ॠ", "G", "vowel"));
        e.Add(new MappingRule("ऐ", "Eo", "vowel"));
        e.Add(new MappingRule("ए", "E", "vowel"));

        // Consonants & half-consonants
        e.Add(new MappingRule("क्", "Š", "half"));
        e.Add(new MappingRule("क", "H$", "consonant"));
        e.Add(new MappingRule("ख्", "»", "half"));
        e.Add(new MappingRule("ख", "I", "consonant"));
        e.Add(new MappingRule("ग्", "½", "half"));
        e.Add(new MappingRule("ग", "J", "consonant"));
        e.Add(new MappingRule("घ्", "¿", "half"));
        e.Add(new MappingRule("घ", "K", "consonant"));
        e.Add(new MappingRule("ङ", "L>", "consonant"));
        e.Add(new MappingRule("च्", "À", "half"));
        e.Add(new MappingRule("च", "M", "consonant"));
        e.Add(new MappingRule("छ", "N>", "consonant"));
        e.Add(new MappingRule("ज्", "Á", "half"));
        e.Add(new MappingRule("ज", "O", "consonant"));
        e.Add(new MappingRule("झ्", "Â", "half"));
        e.Add(new MappingRule("झ", "P", "consonant"));
        e.Add(new MappingRule("ञ्", "Ä", "half"));
        e.Add(new MappingRule("ट", "Q>", "consonant"));
        e.Add(new MappingRule("ठ", "R>", "consonant"));
        e.Add(new MappingRule("ड", "S>", "consonant"));
        e.Add(new MappingRule("ढ", "T>", "consonant"));
        e.Add(new MappingRule("ण्", "Ê", "half"));
        e.Add(new MappingRule("ण", "U", "consonant"));
        e.Add(new MappingRule("त्", "Ë", "half"));
        e.Add(new MappingRule("त", "V", "consonant"));
        e.Add(new MappingRule("थ्", "Ï", "half"));
        e.Add(new MappingRule("थ", "W", "consonant"));
        e.Add(new MappingRule("द", "X", "consonant"));
        e.Add(new MappingRule("ध्", "Ü", "half"));
        e.Add(new MappingRule("ध", "Y", "consonant"));
        e.Add(new MappingRule("न्", "Ý", "half"));
        e.Add(new MappingRule("न", "Z", "consonant"));
        e.Add(new MappingRule("प्", "ß", "half"));
        e.Add(new MappingRule("प", "n", "consonant"));
        e.Add(new MappingRule("फ्", "â", "half"));
        e.Add(new MappingRule("फ", "\\$", "consonant"));
        e.Add(new MappingRule("ब्", "ã", "half"));
        e.Add(new MappingRule("ब", "~", "consonant"));
        e.Add(new MappingRule("भ्", "ä", "half"));
        e.Add(new MappingRule("भ", "^", "consonant"));
        e.Add(new MappingRule("म्", "å", "half"));
        e.Add(new MappingRule("म", "_", "consonant"));
        e.Add(new MappingRule("य्", "æ", "half"));
        e.Add(new MappingRule("य", "`", "consonant"));
        e.Add(new MappingRule("र", "a", "consonant"));
        e.Add(new MappingRule("ल्", "ë", "half"));
        e.Add(new MappingRule("ल", "b", "consonant"));
        e.Add(new MappingRule("ळ्", "ù", "half"));
        e.Add(new MappingRule("ळ", "i>", "consonant"));
        e.Add(new MappingRule("व्", "ì", "half"));
        e.Add(new MappingRule("व", "d", "consonant"));
        e.Add(new MappingRule("श्", "í", "half"));
        e.Add(new MappingRule("श", "e", "consonant"));
        e.Add(new MappingRule("ष्", "î", "half"));
        e.Add(new MappingRule("ष", "f", "consonant"));
        e.Add(new MappingRule("स्", "ñ", "half"));
        e.Add(new MappingRule("स", "g", "consonant"));
        e.Add(new MappingRule("ह्", "ô", "half"));
        e.Add(new MappingRule("ह", "h>", "consonant"));

        // Matras, signs, digits & punctuation
        e.Add(new MappingRule("ो", "mo", "matra"));
        e.Add(new MappingRule("ौ", "m¡", "matra"));
        e.Add(new MappingRule("ॉ", "m°", "matra"));
        e.Add(new MappingRule("ा", "m", "matra"));
        e.Add(new MappingRule("ी", "r", "matra"));
        e.Add(new MappingRule("ु", "w", "matra"));
        e.Add(new MappingRule("ू", "y", "matra"));
        e.Add(new MappingRule("ृ", "¥", "matra"));
        e.Add(new MappingRule("ॄ", "¦", "matra"));
        e.Add(new MappingRule("े", "o", "matra"));
        e.Add(new MappingRule("ै", "¡", "matra"));
        e.Add(new MappingRule("ॅ", "°", "matra"));
        e.Add(new MappingRule("ं", "§", "sign"));
        e.Add(new MappingRule("ँ", "±", "sign"));
        e.Add(new MappingRule("ः", "…", "sign"));
        e.Add(new MappingRule("़", "µ", "nukta"));
        e.Add(new MappingRule("्", "²", "halant"));
        e.Add(new MappingRule("ॐ", "›", "symbol"));
        e.Add(new MappingRule("ऽ", "@", "sign"));
        e.Add(new MappingRule("।", "&", "punctuation"));
        e.Add(new MappingRule("॥", "&&", "punctuation"));
        e.Add(new MappingRule("०", "0", "digit"));
        e.Add(new MappingRule("१", "1", "digit"));
        e.Add(new MappingRule("२", "2", "digit"));
        e.Add(new MappingRule("३", "3", "digit"));
        e.Add(new MappingRule("४", "4", "digit"));
        e.Add(new MappingRule("५", "5", "digit"));
        e.Add(new MappingRule("६", "6", "digit"));
        e.Add(new MappingRule("७", "7", "digit"));
        e.Add(new MappingRule("८", "8", "digit"));
        e.Add(new MappingRule("९", "9", "digit"));

        profile.SignatureTokens.AddRange(new[] { "Am", "Amo", "Am¡", "B©", "{H", "H$", "mo", "g", "~", "©", "§", "m" });
        foreach (var r in d)
        {
            foreach (var ch in r.Source) profile.KnownEncodedCharacters.Add(ch);
        }
        profile.KnownEncodedCharacters.Add('—');
        profile.KnownEncodedCharacters.Add('\u00AD');
        foreach (var ch in "0123456789 \t\r\n") profile.KnownEncodedCharacters.Add(ch);

        return profile;
    }
}
