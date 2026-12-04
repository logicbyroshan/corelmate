using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

/// <summary>
/// Verified Chanakya (Standard / Summit / Rajbhasha Chanakya) encoding profile.
/// Cross-verified against canonical Chanakya conversion specification including
/// the four CP1252 C1 half-consonant slots (\u0081=ख्, \u008D=फ्, \u008F=भ्, \u0090=म्),
/// pre-base short-i ('ç'), and post-cluster reph ('ü').
/// </summary>
public static class ChanakyaProfile
{
    public const string ProfileId = "chanakya";

    public static EncodingProfile Create()
    {
        var profile = new EncodingProfile
        {
            Id = ProfileId,
            DisplayName = "Chanakya",
            Family = "Chanakya",
            Version = "Standard Chanakya (ANSI/CP1252)",
            IsUnicode = false,
            SupportsDecode = true,
            SupportsEncode = true,
            VerificationStatus = VerificationStatus.VerifiedComplete,
            MappingSource = "Verified against canonical Chanakya mapping table (including CP1252 C1 half-consonants 0x81/0x8D/0x8F/0x90)",
            VerificationNotes = "Full bidirectional coverage for standard Chanakya encoding; distinct from Kruti Dev and Abbasi Chanakya New.",
            DefaultFontName = "Chanakya",
            Reordering = new ReorderingConfig
            {
                UsesPreBaseShortI = true,
                ShortITokens = new[] { "ç" },
                ShortIWithAnusvaraTokens = System.Array.Empty<string>(),
                EncodedShortIToken = "ç",
                UsesPostClusterReph = true,
                RephTokens = new[] { "ü" },
                EncodedRephToken = "ü"
            }
        };

        profile.FontPresets.AddRange(new[] { "Chanakya", "Chanakya Regular", "Chanakya Bold" });
        profile.FontNameHints.AddRange(new[] { "Chanakya", "Walkman-Chanakya" });

        // Pre-reordering expansions verified in Chanakya
        profile.Reordering.PreReorderingExpansions.AddRange(new[]
        {
            new MappingRule("¢ð", "ð¢", "order_fix"),
            new MappingRule("´ð", "ð´", "order_fix"),
            new MappingRule("ð¸", "¸ð", "order_fix"),
            new MappingRule("üð´", "ðü¢", "reph_e_bindu"),
            new MappingRule("Z", "ü¢", "reph_anusvara")
        });

        var d = profile.DecodeRules;
        var iMarker = MatraReordering.InternalShortIMarker;
        var rMarker = MatraReordering.InternalRephMarker;

        // Visual reordering markers
        d.Add(new MappingRule("ç", iMarker, "matra_prebase"));
        d.Add(new MappingRule("ü", rMarker, "reph"));

        // Strip Chanakya kerning/filler markers
        d.Add(new MappingRule("¤", "", "joiner"));
        d.Add(new MappingRule("U", "", "joiner"));

        // Independent vowels
        d.Add(new MappingRule("¥æò", "ऑ", "vowel"));
        d.Add(new MappingRule("¥ô", "ओ", "vowel"));
        d.Add(new MappingRule("¥æð", "ओ", "vowel"));
        d.Add(new MappingRule("¥õ", "औ", "vowel"));
        d.Add(new MappingRule("¥æñ", "औ", "vowel"));
        d.Add(new MappingRule("¥æ", "आ", "vowel"));
        d.Add(new MappingRule("¥", "अ", "vowel"));
        d.Add(new MappingRule("§Z", "ईं", "vowel"));
        d.Add(new MappingRule("§ü", "ई", "vowel"));
        d.Add(new MappingRule("§", "इ", "vowel"));
        d.Add(new MappingRule("©", "उ", "vowel"));
        d.Add(new MappingRule("ª", "ऊ", "vowel"));
        d.Add(new MappingRule("«", "ऋ", "vowel"));
        d.Add(new MappingRule("¬", "ॠ", "vowel"));
        d.Add(new MappingRule("­", "ऌ", "vowel"));
        d.Add(new MappingRule("°ð", "ऐ", "vowel"));
        d.Add(new MappingRule("°", "ए", "vowel"));

        // Nukta consonants (both pre- and post-nukta glyph orders)
        d.Add(new MappingRule("¸\u008D", "फ़्", "nukta"));
        d.Add(new MappingRule("\u008D¸", "फ़्", "nukta"));
        d.Add(new MappingRule("¸·", "क़", "nukta"));
        d.Add(new MappingRule("·¸", "क़", "nukta"));
        d.Add(new MappingRule("¸¹", "ख़", "nukta"));
        d.Add(new MappingRule("¹¸", "ख़", "nukta"));
        d.Add(new MappingRule("¸»", "ग़", "nukta"));
        d.Add(new MappingRule("»¸", "ग़", "nukta"));
        d.Add(new MappingRule("¸Á", "ज़", "nukta"));
        d.Add(new MappingRule("Á¸", "ज़", "nukta"));
        d.Add(new MappingRule("Ê", "ज़्", "nukta"));
        d.Add(new MappingRule("¸Ç", "ड़", "nukta"));
        d.Add(new MappingRule("Ç¸", "ड़", "nukta"));
        d.Add(new MappingRule("¸É", "ढ़", "nukta"));
        d.Add(new MappingRule("É¸", "ढ़", "nukta"));
        d.Add(new MappingRule("¸È", "फ़", "nukta"));
        d.Add(new MappingRule("È¸", "फ़", "nukta"));
        d.Add(new MappingRule("¸Ø", "य़", "nukta"));
        d.Add(new MappingRule("Ø¸", "य़", "nukta"));
        d.Add(new MappingRule("¸Ú", "ऱ", "nukta"));
        d.Add(new MappingRule("Ú¸", "ऱ", "nukta"));
        d.Add(new MappingRule("¸Ù", "ऩ", "nukta"));
        d.Add(new MappingRule("Ù¸", "ऩ", "nukta"));

        // Conjuncts & special ligatures
        d.Add(new MappingRule("ÿæ", "क्ष", "conjunct"));
        d.Add(new MappingRule("ÿ", "क्ष्", "conjunct"));
        d.Add(new MappingRule("˜æ", "त्र", "conjunct"));
        d.Add(new MappingRule("˜", "त्र्", "conjunct"));
        d.Add(new MappingRule("™æ", "ज्ञ", "conjunct"));
        d.Add(new MappingRule("™", "ज्ञ्", "conjunct"));
        d.Add(new MappingRule("Ÿæ", "श्र", "conjunct"));
        d.Add(new MappingRule("Ÿ", "श्र्", "conjunct"));
        d.Add(new MappingRule("Åþ", "ट्र", "rakar"));
        d.Add(new MappingRule("Çþ", "ड्र", "rakar"));
        d.Add(new MappingRule("Éþ", "ढ्र", "rakar"));
        d.Add(new MappingRule("Cþ", "ष्ट्र", "conjunct"));
        d.Add(new MappingRule("A", "्र", "rakar"));
        d.Add(new MappingRule("B", "क्च", "conjunct"));
        d.Add(new MappingRule("C", "ष्ट", "conjunct"));
        d.Add(new MappingRule("D", "ष्ठ", "conjunct"));
        d.Add(new MappingRule("E", "श्व", "conjunct"));
        d.Add(new MappingRule("F", "स्न", "conjunct"));
        d.Add(new MappingRule("G", "त्र", "conjunct"));
        d.Add(new MappingRule("H", "॥", "punctuation"));
        d.Add(new MappingRule("I", "ढ्ढ", "conjunct"));
        d.Add(new MappingRule("J", "छ्व", "conjunct"));
        d.Add(new MappingRule("K", "्य", "conjunct"));
        d.Add(new MappingRule("L", "रु", "conjunct"));
        d.Add(new MappingRule("M", "रू", "conjunct"));
        d.Add(new MappingRule("N", "हृ", "conjunct"));
        d.Add(new MappingRule("O", "ह्र", "conjunct"));
        d.Add(new MappingRule("P", "क्क", "conjunct"));
        d.Add(new MappingRule("Q", "क्त", "conjunct"));
        d.Add(new MappingRule("R", "क्र", "conjunct"));
        d.Add(new MappingRule("T", "ञ्ज", "conjunct"));
        d.Add(new MappingRule("V", "ङ्क", "conjunct"));
        d.Add(new MappingRule("W", "ङ्ख", "conjunct"));
        d.Add(new MappingRule("X", "ङ्ग", "conjunct"));
        d.Add(new MappingRule("Y", "ङ्घ", "conjunct"));
        d.Add(new MappingRule("`", "क्व", "conjunct"));
        d.Add(new MappingRule("a", "ड्ड", "conjunct"));
        d.Add(new MappingRule("b", "ड्ढ", "conjunct"));
        d.Add(new MappingRule("d", "स्र", "conjunct"));
        d.Add(new MappingRule("e", "द्ग", "conjunct"));
        d.Add(new MappingRule("f", "द्घ", "conjunct"));
        d.Add(new MappingRule("g", "द्द", "conjunct"));
        d.Add(new MappingRule("h", "द्ध", "conjunct"));
        d.Add(new MappingRule("i", "द्ब", "conjunct"));
        d.Add(new MappingRule("j", "द्भ", "conjunct"));
        d.Add(new MappingRule("k", "द्म", "conjunct"));
        d.Add(new MappingRule("l", "द्य", "conjunct"));
        d.Add(new MappingRule("m", "द्व", "conjunct"));
        d.Add(new MappingRule("n", "ठ्ठ", "conjunct"));
        d.Add(new MappingRule("p", "श्च", "conjunct"));
        d.Add(new MappingRule("q", "ह्न", "conjunct"));
        d.Add(new MappingRule("r", "ह्म", "conjunct"));
        d.Add(new MappingRule("s", "ह्य", "conjunct"));
        d.Add(new MappingRule("t", "ह्ल", "conjunct"));
        d.Add(new MappingRule("u", "ह्व", "conjunct"));
        d.Add(new MappingRule("žæ", "त्त", "conjunct"));
        d.Add(new MappingRule("ž", "त्त्", "conjunct"));
        d.Add(new MappingRule("#", "प्त", "conjunct"));
        d.Add(new MappingRule("%", "त्न", "conjunct"));
        d.Add(new MappingRule("@", "ञ्च", "conjunct"));
        d.Add(new MappingRule("„", "ल्ल", "conjunct"));
        d.Add(new MappingRule("¦", "ष्ट्व", "conjunct"));
        d.Add(new MappingRule("¨", "ङ्क्ष", "conjunct"));
        d.Add(new MappingRule("¯", "ख्न", "conjunct"));
        d.Add(new MappingRule("µ", "द्ब्र", "conjunct"));
        d.Add(new MappingRule("º", "ख्र", "conjunct"));
        d.Add(new MappingRule("^", "ट्ट", "conjunct"));
        d.Add(new MappingRule("_", "ट्ठ", "conjunct"));
        d.Add(new MappingRule("ý", "्र", "rakar"));
        d.Add(new MappingRule("þ", "्र", "rakar"));

        // Consonants & half-consonants (with verified C1 bytes 0x81, 0x8D, 0x8F, 0x90)
        d.Add(new MappingRule("€", "क्", "half"));
        d.Add(new MappingRule("·", "क", "consonant"));
        d.Add(new MappingRule("\u0081", "ख्", "half"));
        d.Add(new MappingRule("¹", "ख", "consonant"));
        d.Add(new MappingRule("‚", "ग्", "half"));
        d.Add(new MappingRule("»", "ग", "consonant"));
        d.Add(new MappingRule("ƒæ", "घ", "consonant"));
        d.Add(new MappingRule("ƒ", "घ्", "half"));
        d.Add(new MappingRule("¾", "ङ", "consonant"));
        d.Add(new MappingRule("“", "च्च्", "conjunct"));
        d.Add(new MappingRule("‘", "च्", "half"));
        d.Add(new MappingRule("¿", "च", "consonant"));
        d.Add(new MappingRule("À", "छ", "consonant"));
        d.Add(new MappingRule("”", "ज्ज्", "conjunct"));
        d.Add(new MappingRule("…", "ज्", "half"));
        d.Add(new MappingRule("’", "ज्", "half"));
        d.Add(new MappingRule("Á", "ज", "consonant"));
        d.Add(new MappingRule("Ûæ", "झ", "consonant"));
        d.Add(new MappingRule("Û", "झ्", "half"));
        d.Add(new MappingRule("†æ", "ञ", "consonant"));
        d.Add(new MappingRule("†", "ञ्", "half"));
        d.Add(new MappingRule("Å", "ट", "consonant"));
        d.Add(new MappingRule("Æ", "ठ", "consonant"));
        d.Add(new MappingRule("Ç", "ड", "consonant"));
        d.Add(new MappingRule("É", "ढ", "consonant"));
        d.Add(new MappingRule("‡æ", "ण", "consonant"));
        d.Add(new MappingRule("‡", "ण्", "half"));
        d.Add(new MappingRule("ˆ", "त्", "half"));
        d.Add(new MappingRule("Ì", "त", "consonant"));
        d.Add(new MappingRule("‰", "थ्", "half"));
        d.Add(new MappingRule("Í", "थ", "consonant"));
        d.Add(new MappingRule("Î", "द", "consonant"));
        d.Add(new MappingRule("¼", "द", "consonant"));
        d.Add(new MappingRule("Š", "ध्", "half"));
        d.Add(new MappingRule("Ï", "ध", "consonant"));
        d.Add(new MappingRule("óæ", "न्न", "conjunct"));
        d.Add(new MappingRule("ó", "न्न्", "conjunct"));
        d.Add(new MappingRule("‹æ", "न", "consonant"));
        d.Add(new MappingRule("Ù", "न", "consonant"));
        d.Add(new MappingRule("‹", "न्", "half"));
        d.Add(new MappingRule("Œ", "प्", "half"));
        d.Add(new MappingRule("Â", "प", "consonant"));
        d.Add(new MappingRule("\u008D", "फ्", "half"));
        d.Add(new MappingRule("È", "फ", "consonant"));
        d.Add(new MappingRule("Ž", "ब्", "half"));
        d.Add(new MappingRule("Õ", "ब", "consonant"));
        d.Add(new MappingRule("\u008F", "भ्", "half"));
        d.Add(new MappingRule("Ö", "भ", "consonant"));
        d.Add(new MappingRule("\u0090", "म्", "half"));
        d.Add(new MappingRule("×", "म", "consonant"));
        d.Add(new MappingRule("Ä", "य्", "half"));
        d.Add(new MappingRule("Ø", "य", "consonant"));
        d.Add(new MappingRule("Ú", "र", "consonant"));
        d.Add(new MappingRule("Ë", "ल्", "half"));
        d.Add(new MappingRule("Ü", "ल", "consonant"));
        d.Add(new MappingRule("¶", "ल", "consonant"));
        d.Add(new MappingRule("Ý", "ळ", "consonant"));
        d.Add(new MappingRule("Ã", "व्", "half"));
        d.Add(new MappingRule("ß", "व", "consonant"));
        d.Add(new MappingRule("àæ", "श", "consonant"));
        d.Add(new MappingRule("³æ", "श", "consonant"));
        d.Add(new MappingRule("o", "श", "consonant"));
        d.Add(new MappingRule("³", "श्", "half"));
        d.Add(new MappingRule("à", "श्", "half"));
        d.Add(new MappingRule("c", "ष्", "half"));
        d.Add(new MappingRule("á", "ष", "consonant"));
        d.Add(new MappingRule("S", "स्", "half"));
        d.Add(new MappingRule("â", "स", "consonant"));
        d.Add(new MappingRule("ã", "ह", "consonant"));
        d.Add(new MappingRule("±", "ह्", "half"));

        // Matras, signs & punctuation
        d.Add(new MappingRule("æò", "ॉ", "matra"));
        d.Add(new MappingRule("æñ", "ौ", "matra"));
        d.Add(new MappingRule("æ", "ा", "matra"));
        d.Add(new MappingRule("è", "ी", "matra"));
        d.Add(new MappingRule("é", "ु", "matra"));
        d.Add(new MappingRule("ä", "ु", "matra"));
        d.Add(new MappingRule("ê", "ू", "matra"));
        d.Add(new MappingRule("å", "ू", "matra"));
        d.Add(new MappingRule("ë", "ृ", "matra"));
        d.Add(new MappingRule("ì", "ॄ", "matra"));
        d.Add(new MappingRule("í", "ॢ", "matra"));
        d.Add(new MappingRule("Ô", "े", "matra"));
        d.Add(new MappingRule("ð", "े", "matra"));
        d.Add(new MappingRule("ñ", "ै", "matra"));
        d.Add(new MappingRule("ô", "ो", "matra"));
        d.Add(new MappingRule("õ", "ौ", "matra"));
        d.Add(new MappingRule("¢", "ं", "sign"));
        d.Add(new MappingRule("´", "ं", "sign"));
        d.Add(new MappingRule("¡", "ँ", "sign"));
        d.Add(new MappingRule("Ñ", "ः", "sign"));
        d.Add(new MappingRule("¸", "़", "nukta"));
        d.Add(new MappingRule("ò", "ॅ", "matra"));
        d.Add(new MappingRule("ù", "ऽ", "sign"));
        d.Add(new MappingRule("÷", "्", "halant"));
        d.Add(new MappingRule("Ð", "।", "punctuation"));
        d.Add(new MappingRule("Ò", "'", "punctuation"));
        d.Add(new MappingRule("Ó", "'", "punctuation"));

        // Chanakya Devanagari digits (0..9 -> ०..९) and ASCII digits (®,v..~ -> 0..9)
        d.Add(new MappingRule("0", "०", "digit"));
        d.Add(new MappingRule("1", "१", "digit"));
        d.Add(new MappingRule("2", "२", "digit"));
        d.Add(new MappingRule("3", "३", "digit"));
        d.Add(new MappingRule("4", "४", "digit"));
        d.Add(new MappingRule("5", "५", "digit"));
        d.Add(new MappingRule("6", "६", "digit"));
        d.Add(new MappingRule("7", "७", "digit"));
        d.Add(new MappingRule("8", "८", "digit"));
        d.Add(new MappingRule("9", "९", "digit"));
        d.Add(new MappingRule("®", "0", "digit"));
        d.Add(new MappingRule("v", "1", "digit"));
        d.Add(new MappingRule("w", "2", "digit"));
        d.Add(new MappingRule("x", "3", "digit"));
        d.Add(new MappingRule("y", "4", "digit"));
        d.Add(new MappingRule("z", "5", "digit"));
        d.Add(new MappingRule("{", "6", "digit"));
        d.Add(new MappingRule("|", "7", "digit"));
        d.Add(new MappingRule("}", "8", "digit"));
        d.Add(new MappingRule("~", "9", "digit"));

        // Encode rules (Canonical Unicode -> Chanakya)
        var e = profile.EncodeRules;
        e.Add(new MappingRule(iMarker, "ç", "matra_prebase"));
        e.Add(new MappingRule(rMarker, "ü", "reph"));

        // Nukta
        e.Add(new MappingRule("क़", "·¸¤", "nukta"));
        e.Add(new MappingRule("ख़", "¹¸", "nukta"));
        e.Add(new MappingRule("ग़", "»¸", "nukta"));
        e.Add(new MappingRule("ज़्", "Ê", "nukta"));
        e.Add(new MappingRule("ज़", "Á¸", "nukta"));
        e.Add(new MappingRule("ड़", "Ç¸", "nukta"));
        e.Add(new MappingRule("ढ़", "É¸", "nukta"));
        e.Add(new MappingRule("फ़्", "\u008D¸", "nukta"));
        e.Add(new MappingRule("फ़", "È¸", "nukta"));
        e.Add(new MappingRule("य़", "Ø¸", "nukta"));
        e.Add(new MappingRule("ऱ", "Ú¸", "nukta"));
        e.Add(new MappingRule("ऩ", "Ù¸", "nukta"));

        // Conjuncts
        e.Add(new MappingRule("क्ष्", "ÿ", "conjunct"));
        e.Add(new MappingRule("क्ष", "ÿæ", "conjunct"));
        e.Add(new MappingRule("त्र्", "˜", "conjunct"));
        e.Add(new MappingRule("त्र", "˜æ", "conjunct"));
        e.Add(new MappingRule("ज्ञ्", "™", "conjunct"));
        e.Add(new MappingRule("ज्ञ", "™æ", "conjunct"));
        e.Add(new MappingRule("श्र्", "Ÿ", "conjunct"));
        e.Add(new MappingRule("श्र", "Ÿæ", "conjunct"));
        e.Add(new MappingRule("ट्र", "Åþ", "rakar"));
        e.Add(new MappingRule("ड्र", "Çþ", "rakar"));
        e.Add(new MappingRule("ढ्र", "Éþ", "rakar"));
        e.Add(new MappingRule("ष्ट्र", "Cþ", "conjunct"));
        e.Add(new MappingRule("ष्ट", "C", "conjunct"));
        e.Add(new MappingRule("ष्ठ", "D", "conjunct"));
        e.Add(new MappingRule("श्व", "E", "conjunct"));
        e.Add(new MappingRule("स्न", "F", "conjunct"));
        e.Add(new MappingRule("रु", "L¤", "conjunct"));
        e.Add(new MappingRule("रू", "M¤", "conjunct"));
        e.Add(new MappingRule("हृ", "N", "conjunct"));
        e.Add(new MappingRule("ह्र", "O", "conjunct"));
        e.Add(new MappingRule("क्क", "P¤", "conjunct"));
        e.Add(new MappingRule("क्त", "Q¤", "conjunct"));
        e.Add(new MappingRule("क्र", "R¤", "conjunct"));
        e.Add(new MappingRule("ट्ट", "^", "conjunct"));
        e.Add(new MappingRule("ट्ठ", "_", "conjunct"));
        e.Add(new MappingRule("ड्ड", "a", "conjunct"));
        e.Add(new MappingRule("ड्ढ", "b", "conjunct"));
        e.Add(new MappingRule("स्र", "d", "conjunct"));
        e.Add(new MappingRule("द्द", "g", "conjunct"));
        e.Add(new MappingRule("द्ध", "h", "conjunct"));
        e.Add(new MappingRule("द्य", "l", "conjunct"));
        e.Add(new MappingRule("द्व", "m", "conjunct"));
        e.Add(new MappingRule("श्च", "p", "conjunct"));
        e.Add(new MappingRule("ह्न", "q", "conjunct"));
        e.Add(new MappingRule("ह्म", "r", "conjunct"));
        e.Add(new MappingRule("ह्य", "s", "conjunct"));
        e.Add(new MappingRule("ह्ल", "t", "conjunct"));
        e.Add(new MappingRule("ह्व", "u", "conjunct"));
        e.Add(new MappingRule("त्त", "žæ", "conjunct"));
        e.Add(new MappingRule("त्त्", "ž", "conjunct"));
        e.Add(new MappingRule("प्त", "#", "conjunct"));
        e.Add(new MappingRule("त्न", "%", "conjunct"));
        e.Add(new MappingRule("ञ्च", "@", "conjunct"));
        e.Add(new MappingRule("ल्ल", "ËÜ", "conjunct"));
        e.Add(new MappingRule("न्न", "óæ", "conjunct"));
        e.Add(new MappingRule("न्न्", "ó", "conjunct"));
        e.Add(new MappingRule("्र", "ý", "rakar"));

        // Vowels
        e.Add(new MappingRule("औ", "¥õ", "vowel"));
        e.Add(new MappingRule("ओ", "¥ô", "vowel"));
        e.Add(new MappingRule("ऑ", "¥æò", "vowel"));
        e.Add(new MappingRule("आ", "¥æ", "vowel"));
        e.Add(new MappingRule("अ", "¥", "vowel"));
        e.Add(new MappingRule("ईं", "§Z", "vowel"));
        e.Add(new MappingRule("ई", "§ü", "vowel"));
        e.Add(new MappingRule("इ", "§", "vowel"));
        e.Add(new MappingRule("उ", "©", "vowel"));
        e.Add(new MappingRule("ऊ", "ª¤", "vowel"));
        e.Add(new MappingRule("ऋ", "«", "vowel"));
        e.Add(new MappingRule("ॠ", "¬", "vowel"));
        e.Add(new MappingRule("ऌ", "­", "vowel"));
        e.Add(new MappingRule("ऐ", "°ð", "vowel"));
        e.Add(new MappingRule("ए", "°", "vowel"));

        // Consonants & half-consonants
        e.Add(new MappingRule("क्", "€U", "half"));
        e.Add(new MappingRule("क", "·¤", "consonant"));
        e.Add(new MappingRule("ख्", "\u0081", "half"));
        e.Add(new MappingRule("ख", "¹", "consonant"));
        e.Add(new MappingRule("ग्", "‚", "half"));
        e.Add(new MappingRule("ग", "»", "consonant"));
        e.Add(new MappingRule("घ्", "ƒ", "half"));
        e.Add(new MappingRule("घ", "ƒæ", "consonant"));
        e.Add(new MappingRule("ङ", "¾", "consonant"));
        e.Add(new MappingRule("च्च्", "“", "conjunct"));
        e.Add(new MappingRule("च्", "‘", "half"));
        e.Add(new MappingRule("च", "¿", "consonant"));
        e.Add(new MappingRule("छ", "À", "consonant"));
        e.Add(new MappingRule("ज्ज्", "”", "conjunct"));
        e.Add(new MappingRule("ज्", "’", "half"));
        e.Add(new MappingRule("ज", "Á", "consonant"));
        e.Add(new MappingRule("झ्", "Û", "half"));
        e.Add(new MappingRule("झ", "Ûæ", "consonant"));
        e.Add(new MappingRule("ञ्", "†", "half"));
        e.Add(new MappingRule("ञ", "†æ", "consonant"));
        e.Add(new MappingRule("ट", "ÅU", "consonant"));
        e.Add(new MappingRule("ठ", "Æ", "consonant"));
        e.Add(new MappingRule("ड", "Ç", "consonant"));
        e.Add(new MappingRule("ढ", "É", "consonant"));
        e.Add(new MappingRule("ण्", "‡", "half"));
        e.Add(new MappingRule("ण", "‡æ", "consonant"));
        e.Add(new MappingRule("त्", "ˆ", "half"));
        e.Add(new MappingRule("त", "Ì", "consonant"));
        e.Add(new MappingRule("थ्", "‰", "half"));
        e.Add(new MappingRule("थ", "Í", "consonant"));
        e.Add(new MappingRule("द", "Î", "consonant"));
        e.Add(new MappingRule("ध्", "Š", "half"));
        e.Add(new MappingRule("ध", "Ï", "consonant"));
        e.Add(new MappingRule("न्", "‹", "half"));
        e.Add(new MappingRule("न", "Ù", "consonant"));
        e.Add(new MappingRule("प्", "Œ", "half"));
        e.Add(new MappingRule("प", "Â", "consonant"));
        e.Add(new MappingRule("फ्", "\u008D", "half"));
        e.Add(new MappingRule("फ", "È", "consonant"));
        e.Add(new MappingRule("ब्", "Ž", "half"));
        e.Add(new MappingRule("ब", "Õ", "consonant"));
        e.Add(new MappingRule("भ्", "\u008F", "half"));
        e.Add(new MappingRule("भ", "Ö", "consonant"));
        e.Add(new MappingRule("म्", "\u0090", "half"));
        e.Add(new MappingRule("म", "×", "consonant"));
        e.Add(new MappingRule("य्", "Ä", "half"));
        e.Add(new MappingRule("य", "Ø", "consonant"));
        e.Add(new MappingRule("र", "ÚU", "consonant"));
        e.Add(new MappingRule("ल्", "Ë", "half"));
        e.Add(new MappingRule("ल", "Ü", "consonant"));
        e.Add(new MappingRule("ळ", "Ý", "consonant"));
        e.Add(new MappingRule("व्", "Ã", "half"));
        e.Add(new MappingRule("व", "ß", "consonant"));
        e.Add(new MappingRule("श्", "à", "half"));
        e.Add(new MappingRule("श", "àæ", "consonant"));
        e.Add(new MappingRule("ष्", "c", "half"));
        e.Add(new MappingRule("ष", "á", "consonant"));
        e.Add(new MappingRule("स्", "S", "half"));
        e.Add(new MappingRule("स", "â", "consonant"));
        e.Add(new MappingRule("ह्", "±", "half"));
        e.Add(new MappingRule("ह", "ã", "consonant"));

        // Matras, signs, digits & punctuation
        e.Add(new MappingRule("ॉ", "æò", "matra"));
        e.Add(new MappingRule("ा", "æ", "matra"));
        e.Add(new MappingRule("ी", "è", "matra"));
        e.Add(new MappingRule("ु", "é", "matra"));
        e.Add(new MappingRule("ू", "ê", "matra"));
        e.Add(new MappingRule("ृ", "ë", "matra"));
        e.Add(new MappingRule("ॄ", "ì", "matra"));
        e.Add(new MappingRule("ॢ", "í", "matra"));
        e.Add(new MappingRule("े", "ð", "matra"));
        e.Add(new MappingRule("ै", "ñ", "matra"));
        e.Add(new MappingRule("ो", "ô", "matra"));
        e.Add(new MappingRule("ौ", "õ", "matra"));
        e.Add(new MappingRule("ं", "¢", "sign"));
        e.Add(new MappingRule("ँ", "¡", "sign"));
        e.Add(new MappingRule("ः", "Ñ", "sign"));
        e.Add(new MappingRule("़", "¸", "nukta"));
        e.Add(new MappingRule("ॅ", "ò", "matra"));
        e.Add(new MappingRule("ऽ", "ù", "sign"));
        e.Add(new MappingRule("्", "÷", "halant"));
        e.Add(new MappingRule("।", "Ð", "punctuation"));
        e.Add(new MappingRule("॥", "H", "punctuation"));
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
        e.Add(new MappingRule("0", "®", "digit"));
        e.Add(new MappingRule("1", "v", "digit"));
        e.Add(new MappingRule("2", "w", "digit"));
        e.Add(new MappingRule("3", "x", "digit"));
        e.Add(new MappingRule("4", "y", "digit"));
        e.Add(new MappingRule("5", "z", "digit"));
        e.Add(new MappingRule("6", "{", "digit"));
        e.Add(new MappingRule("7", "|", "digit"));
        e.Add(new MappingRule("8", "}", "digit"));
        e.Add(new MappingRule("9", "~", "digit"));

        profile.SignatureTokens.AddRange(new[] { "·¤", "ÚU", "¥æ", "¥ô", "Ì", "Ù", "Â", "Õ", "×", "æ", "ç", "è", "ð", "Ð" });
        foreach (var r in d)
        {
            foreach (var ch in r.Source) profile.KnownEncodedCharacters.Add(ch);
        }
        foreach (var ch in " \t\r\n") profile.KnownEncodedCharacters.Add(ch);

        return profile;
    }
}
