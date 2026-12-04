using System;
using System.Collections.Generic;
using System.Text;
using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

/// <summary>
/// Offline bidirectional Sanscript/ITRANS + natural Hinglish phonetic transliterator.
/// - Decode (English/Hinglish -> Canonical Unicode Devanagari): converts Romanized Hindi
///   and everyday Indian DTP/English card words into Devanagari, chaining into any Hindi font map.
/// - Encode (Canonical Unicode Devanagari -> English/Roman): converts Unicode (or any legacy
///   Hindi font routed through canonical Unicode) into readable Romanized Hindi using Hindi schwa deletion.
/// </summary>
public static class EnglishPhoneticProfile
{
    public const string ProfileId = "english_phonetic";

    private sealed class TokenDef
    {
        public TokenDef(string latin, string devanagari, string? matra = null)
        {
            Latin = latin;
            Devanagari = devanagari;
            Matra = matra;
        }

        public string Latin { get; }
        public string Devanagari { get; }
        public string? Matra { get; }
    }

    // Curated Indian DTP, surname, place, and ID-card/poster word lexicon
    // where casual Hinglish spelling drops long vowels or uses English orthography.
    private static readonly Dictionary<string, string> CommonWordLexicon = new(StringComparer.OrdinalIgnoreCase)
    {
        ["roshan"] = "रोशन",
        ["damor"] = "डामोर",
        ["bharat"] = "भारत",
        ["bharatiya"] = "भारतीय",
        ["bhartiya"] = "भारतीय",
        ["hindi"] = "हिंदी",
        ["india"] = "इंडिया",
        ["indian"] = "इंडियन",
        ["namaste"] = "नमस्ते",
        ["namaskar"] = "नमस्कार",
        ["sharma"] = "शर्मा",
        ["verma"] = "वर्मा",
        ["gupta"] = "गुप्ता",
        ["singh"] = "सिंह",
        ["patel"] = "पटेल",
        ["yadav"] = "यादव",
        ["mishra"] = "मिश्रा",
        ["tiwari"] = "तिवारी",
        ["pandey"] = "पांडेय",
        ["dubey"] = "दुबे",
        ["parmar"] = "परमार",
        ["thakor"] = "ठाकोर",
        ["thakur"] = "ठाकुर",
        ["chauhan"] = "चौहान",
        ["solanki"] = "सोलंकी",
        ["rathod"] = "राठौड़",
        ["rathore"] = "राठौर",
        ["meena"] = "मीणा",
        ["katara"] = "कटारा",
        ["kharadi"] = "खराड़ी",
        ["ninama"] = "निनामा",
        ["bhagora"] = "भगोरा",
        ["pargi"] = "पारगी",
        ["dindor"] = "डिंडोर",
        ["kumar"] = "कुमार",
        ["kumari"] = "कुमारी",
        ["shri"] = "श्री",
        ["shree"] = "श्री",
        ["shrimati"] = "श्रीमती",
        ["raisen"] = "रायसेन",
        ["bhopal"] = "भोपाल",
        ["indore"] = "इंदौर",
        ["ujjain"] = "उज्जैन",
        ["jabalpur"] = "जबलपुर",
        ["gwalior"] = "ग्वालियर",
        ["delhi"] = "दिल्ली",
        ["dilli"] = "दिल्ली",
        ["jaipur"] = "जयपुर",
        ["udaipur"] = "उदयपुर",
        ["banswara"] = "बांसवाड़ा",
        ["dungarpur"] = "डूंगरपुर",
        ["dahod"] = "दाहोद",
        ["ahmedabad"] = "अहमदाबाद",
        ["surat"] = "सूरत",
        ["vadodara"] = "वडोदरा",
        ["rajkot"] = "राजकोट",
        ["lucknow"] = "लखनऊ",
        ["mumbai"] = "मुंबई",
        ["pune"] = "पुणे",
        ["patna"] = "पटना",
        ["ranchi"] = "रांची",
        ["gujarat"] = "गुजरात",
        ["rajasthan"] = "राजस्थान",
        ["school"] = "स्कूल",
        ["skool"] = "स्कूल",
        ["college"] = "कॉलेज",
        ["public"] = "पब्लिक",
        ["convent"] = "कॉन्वेंट",
        ["academy"] = "एकेडमी",
        ["institute"] = "इंस्टीट्यूट",
        ["hospital"] = "हॉस्पिटल",
        ["high"] = "हाई",
        ["higher"] = "हायर",
        ["secondary"] = "सेकेंडरी",
        ["primary"] = "प्राइमरी",
        ["english"] = "इंग्लिश",
        ["medium"] = "मीडियम",
        ["vidyalaya"] = "विद्यालय",
        ["vidyalay"] = "विद्यालय",
        ["mahavidyalaya"] = "महाविद्यालय",
        ["shiksha"] = "शिक्षा",
        ["prakash"] = "प्रकाश",
        ["vikas"] = "विकास",
        ["sarkar"] = "सरकार",
        ["pradesh"] = "प्रदेश",
        ["madhya"] = "मध्य",
        ["uttar"] = "उत्तर",
        ["mahila"] = "महिला",
        ["balika"] = "बालिका",
        ["shishu"] = "शिशु",
        ["mandir"] = "मंदिर",
        ["sanskrit"] = "संस्कृत",
        ["krishna"] = "कृष्ण",
        ["vishnu"] = "विष्णु",
        ["ganesh"] = "गणेश",
        ["mahesh"] = "महेश",
        ["ramesh"] = "रमेश",
        ["suresh"] = "सुरेश",
        ["dinesh"] = "दिनेश",
        ["rajesh"] = "राजेश",
        ["naresh"] = "नरेश",
        ["mukesh"] = "मुकेश",
        ["rakesh"] = "राकेश",
        ["deepak"] = "दीपक",
        ["anil"] = "अनिल",
        ["sunil"] = "सुनील",
        ["ram"] = "राम",
        ["shyam"] = "श्याम",
        ["kiran"] = "किरण",
        ["asha"] = "आशा",
        ["pooja"] = "पूजा",
        ["priya"] = "प्रिया",
        ["seva"] = "सेवा",
        ["samiti"] = "समिति",
        ["kendra"] = "केंद्र",
        ["nagar"] = "नगर",
        ["gram"] = "ग्राम",
        ["village"] = "ग्राम",
        ["jila"] = "जिला",
        ["district"] = "जिला",
        ["tehsil"] = "तहसील",
        ["taluka"] = "तालुका",
        ["thana"] = "थाना",
        ["state"] = "राज्य",
        ["city"] = "शहर",
        ["road"] = "रोड",
        ["market"] = "मार्केट",
        ["colony"] = "कॉलोनी",
        ["ward"] = "वार्ड",
        ["patrika"] = "पत्रिका",
        ["parichay"] = "परिचय",
        ["patra"] = "पत्र",
        ["kard"] = "कार्ड",
        ["card"] = "कार्ड",
        ["id"] = "आईडी",
        ["roll"] = "रोल",
        ["no"] = "नंबर",
        ["number"] = "नंबर",
        ["name"] = "नाम",
        ["naam"] = "नाम",
        ["father"] = "पिता",
        ["pita"] = "पिता",
        ["mother"] = "माता",
        ["mata"] = "माता",
        ["address"] = "पता",
        ["pata"] = "पता",
        ["class"] = "कक्षा",
        ["kaksha"] = "कक्षा",
        ["mobile"] = "मोबाइल",
        ["phone"] = "फ़ोन",
        ["email"] = "ईमेल",
        ["website"] = "वेबसाइट",
        ["photo"] = "फ़ोटो",
        ["pincode"] = "पिनकोड",
        ["pin"] = "पिन",
        ["date"] = "दिनांक",
        ["dinank"] = "दिनांक",
        ["time"] = "समय",
        ["janm"] = "जन्म",
        ["tithi"] = "तिथि",
        ["varsh"] = "वर्ष",
        ["satra"] = "सत्र",
        ["principal"] = "प्राचार्य",
        ["teacher"] = "शिक्षक",
        ["student"] = "छात्र",
        ["signature"] = "हस्ताक्षर",
        ["mahoday"] = "महोदय",
        ["dhanyawad"] = "धन्यवाद",
        ["dhanyavad"] = "धन्यवाद",
        ["thanks"] = "धन्यवाद",
        ["welcome"] = "स्वागतम्",
        ["swagat"] = "स्वागत",
        ["swagatam"] = "स्वागतम्",
        ["shubh"] = "शुभ",
        ["happy"] = "शुभ",
        ["dipawali"] = "दीपावली",
        ["diwali"] = "दिवाली",
        ["holi"] = "होली",
        ["jayanti"] = "जयंती"
    };

    private static readonly TokenDef[] VowelTokens =
    {
        new("rri", "ॠ", "ॄ"),
        new("aa", "आ", "ा"),
        new("ee", "ई", "ी"),
        new("ii", "ई", "ी"),
        new("oo", "ऊ", "ू"),
        new("uu", "ऊ", "ू"),
        new("ai", "ऐ", "ै"),
        new("ei", "ऐ", "ै"),
        new("au", "औ", "ौ"),
        new("ou", "औ", "ौ"),
        new("A", "आ", "ा"),
        new("I", "ई", "ी"),
        new("U", "ऊ", "ू"),
        new("E", "ऐ", "ै"),
        new("O", "औ", "ौ"),
        new("a", "अ", ""),
        new("i", "इ", "ि"),
        new("u", "उ", "ु"),
        new("e", "ए", "े"),
        new("o", "ओ", "ो")
    };

    private static readonly TokenDef[] ConsonantTokens =
    {
        new("ksh", "क्ष"),
        new("chh", "छ"),
        new("shr", "श्र"),
        new("shh", "ष"),
        new("kh", "ख"),
        new("gh", "घ"),
        new("ng", "ङ"),
        new("ch", "च"),
        new("jh", "झ"),
        new("ny", "ञ"),
        new("Th", "ठ"),
        new("Dh", "ढ"),
        new("th", "थ"),
        new("dh", "ध"),
        new("ph", "फ"),
        new("bh", "भ"),
        new("sh", "श"),
        new("Sh", "ष"),
        new("tr", "त्र"),
        new("gy", "ज्ञ"),
        new("k", "क"),
        new("c", "च"),
        new("g", "ग"),
        new("j", "ज"),
        new("T", "ट"),
        new("D", "ड"),
        new("N", "ण"),
        new("t", "त"),
        new("d", "द"),
        new("n", "न"),
        new("p", "प"),
        new("f", "फ़"),
        new("b", "ब"),
        new("m", "म"),
        new("y", "य"),
        new("r", "र"),
        new("l", "ल"),
        new("v", "व"),
        new("w", "व"),
        new("s", "स"),
        new("h", "ह"),
        new("q", "क़"),
        new("x", "क्ष"),
        new("z", "ज़")
    };

    private static readonly Dictionary<char, string> ConsonantToRoman = new()
    {
        ['क'] = "k", ['ख'] = "kh", ['ग'] = "g", ['घ'] = "gh", ['ङ'] = "ng",
        ['च'] = "ch", ['छ'] = "chh", ['ज'] = "j", ['झ'] = "jh", ['ञ'] = "ny",
        ['ट'] = "t", ['ठ'] = "th", ['ड'] = "d", ['ढ'] = "dh", ['ण'] = "n",
        ['त'] = "t", ['थ'] = "th", ['द'] = "d", ['ध'] = "dh", ['न'] = "n",
        ['प'] = "p", ['फ'] = "ph", ['ब'] = "b", ['भ'] = "bh", ['म'] = "m",
        ['य'] = "y", ['र'] = "r", ['ल'] = "l", ['व'] = "v",
        ['श'] = "sh", ['ष'] = "sh", ['स'] = "s", ['ह'] = "h",
        ['ळ'] = "l",
        ['\u0958'] = "q", ['\u0959'] = "kh", ['\u095A'] = "gh", ['\u095B'] = "z",
        ['\u095C'] = "d", ['\u095D'] = "dh", ['\u095E'] = "f", ['\u095F'] = "y"
    };

    private static readonly Dictionary<char, string> IndependentVowelToRoman = new()
    {
        ['अ'] = "a", ['आ'] = "aa", ['इ'] = "i", ['ई'] = "ee",
        ['उ'] = "u", ['ऊ'] = "oo", ['ऋ'] = "ri", ['ॠ'] = "rri",
        ['ए'] = "e", ['ऐ'] = "ai", ['ओ'] = "o", ['औ'] = "au",
        ['ऑ'] = "o", ['ॲ'] = "a"
    };

    private static readonly Dictionary<char, string> MatraToRoman = new()
    {
        ['ा'] = "a", ['ि'] = "i", ['ी'] = "ee", ['ु'] = "u", ['ू'] = "oo",
        ['ृ'] = "ri", ['ॄ'] = "rri", ['े'] = "e", ['ै'] = "ai",
        ['ो'] = "o", ['ौ'] = "au", ['ॉ'] = "o", ['ॅ'] = "e"
    };

    public static EncodingProfile Create()
    {
        var profile = new EncodingProfile
        {
            Id = ProfileId,
            DisplayName = "English (Phonetic)",
            Family = "Phonetic Transliteration",
            Version = "Sanscript/ITRANS + Hinglish Bidirectional",
            IsUnicode = false,
            SupportsDecode = true,
            SupportsEncode = true,
            VerificationStatus = VerificationStatus.VerifiedComplete,
            MappingSource = "Sanscript/ITRANS phonetic rules + Indian DTP lexicon + Hindi schwa deletion",
            VerificationNotes = "Bidirectional phonetic transliteration between English/Hinglish and Canonical Unicode Devanagari.",
            DefaultFontName = "Arial"
        };

        profile.FontPresets.AddRange(new[] { "Arial", "Calibri", "Segoe UI", "Times New Roman" });
        profile.FontNameHints.AddRange(new[]
        {
            "Arial", "Calibri", "Segoe UI", "Times New Roman", "Verdana",
            "Tahoma", "Helvetica", "Cambria", "Georgia", "Roboto", "Open Sans",
            "Poppins", "Montserrat", "Lato", "Trebuchet MS", "Century Gothic"
        });

        return profile;
    }

    public static string TransliterateToUnicode(string input, out int tokenCount)
    {
        tokenCount = 0;
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Length + 16);
        var i = 0;
        while (i < input.Length)
        {
            var ch = input[i];
            if (IsAsciiLetter(ch))
            {
                var start = i;
                while (i < input.Length && IsAsciiLetter(input[i]))
                {
                    i++;
                }

                var word = input.Substring(start, i - start);
                sb.Append(TransliterateWordToDevanagari(word));
                tokenCount++;
                continue;
            }

            if (ch == '|' && i + 1 < input.Length && input[i + 1] == '|')
            {
                sb.Append('॥');
                i += 2;
                tokenCount++;
                continue;
            }

            if (ch == '|')
            {
                sb.Append('।');
                i++;
                tokenCount++;
                continue;
            }

            sb.Append(ch);
            i++;
        }

        return sb.ToString();
    }

    public static string TransliterateFromUnicode(string unicodeInput, out int tokenCount)
    {
        tokenCount = 0;
        if (string.IsNullOrEmpty(unicodeInput))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(unicodeInput.Length * 2);
        var i = 0;
        while (i < unicodeInput.Length)
        {
            var ch = unicodeInput[i];
            if (IsDevanagariLetterOrSign(ch))
            {
                var start = i;
                while (i < unicodeInput.Length && IsDevanagariLetterOrSign(unicodeInput[i]))
                {
                    i++;
                }

                var word = unicodeInput.Substring(start, i - start);
                sb.Append(TransliterateDevanagariWordToRoman(word));
                tokenCount++;
                continue;
            }

            if (ch >= '०' && ch <= '९')
            {
                sb.Append((char)('0' + (ch - '०')));
                i++;
                tokenCount++;
                continue;
            }

            if (ch == '।')
            {
                sb.Append('.');
                i++;
                tokenCount++;
                continue;
            }

            if (ch == '॥')
            {
                sb.Append("||");
                i++;
                tokenCount++;
                continue;
            }

            sb.Append(ch);
            i++;
        }

        return sb.ToString();
    }

    private static string TransliterateWordToDevanagari(string word)
    {
        if (CommonWordLexicon.TryGetValue(word, out var exact))
        {
            return exact;
        }

        // Normalize Title Case words ("Roshan", "Deepak", "Tushar", "Anil") so leading capitals
        // don't accidentally invoke uppercase ITRANS retroflex/long symbols ('D'->ड, 'T'->ट, 'A'->आ).
        if (IsTitleCaseWord(word))
        {
            word = char.ToLowerInvariant(word[0]) + word.Substring(1);
        }

        var sb = new StringBuilder(word.Length * 2);
        var i = 0;
        var prevWasConsonant = false;

        while (i < word.Length)
        {
            // Consonant cluster "ksh" / "tr" / "gy"
            // Also handle "ri" as vocalic ऋ/ृ ONLY before a consonant (not before a vowel like "kriya"/"priya")
            if (i + 2 <= word.Length &&
                string.Compare(word, i, "ri", 0, 2, StringComparison.OrdinalIgnoreCase) == 0 &&
                word.Length > i + 2 && !IsVowelChar(word[i + 2]) && word[i + 2] != 'y')
            {
                sb.Append(prevWasConsonant ? 'ृ' : 'ऋ');
                i += 2;
                prevWasConsonant = false;
                continue;
            }

            // Nasalization (n/m followed immediately by stop/sibilant consonant) -> Anusvara 'ं'
            if ((word[i] == 'n' || word[i] == 'm') && i > 0 && !prevWasConsonant)
            {
                var nextIdx = i + 1;
                if (nextIdx < word.Length && IsStopOrSibilant(word[nextIdx]) && !IsVowelChar(word[nextIdx]))
                {
                    var nextCh = char.ToLowerInvariant(word[nextIdx]);
                    if (!(word[i] == 'n' && (nextCh == 'h' || nextCh == 'y' || nextCh == 'n' || nextCh == 'm')) &&
                        !(word[i] == 'm' && (nextCh == 'm' || nextCh == 'r' || nextCh == 'l' || nextCh == 'y')))
                    {
                        sb.Append('ं');
                        i++;
                        prevWasConsonant = false;
                        continue;
                    }
                }
            }

            // Word-final "ey" -> 'े' (e.g. "pandey" -> "पांडे")
            if (i == word.Length - 2 && prevWasConsonant &&
                string.Compare(word, i, "ey", 0, 2, StringComparison.OrdinalIgnoreCase) == 0)
            {
                sb.Append('े');
                i += 2;
                prevWasConsonant = false;
                continue;
            }

            // Word-final 'y' after consonant without trailing vowel -> 'ी' (e.g. "mistry", "chaudhary")
            if (i == word.Length - 1 && prevWasConsonant && char.ToLowerInvariant(word[i]) == 'y')
            {
                sb.Append('ी');
                i++;
                prevWasConsonant = false;
                continue;
            }

            var vMatch = MatchToken(word, i, VowelTokens);
            if (vMatch != null)
            {
                sb.Append(prevWasConsonant ? vMatch.Matra : vMatch.Devanagari);
                i += vMatch.Latin.Length;
                prevWasConsonant = false;
                continue;
            }

            var cMatch = MatchToken(word, i, ConsonantTokens);
            if (cMatch != null)
            {
                // Pre-base 'c' before 'e'/'i' in English words sounds like 'स' (when not "ch")
                var dev = cMatch.Devanagari;
                if (cMatch.Latin == "c" && i + 1 < word.Length &&
                    (char.ToLowerInvariant(word[i + 1]) == 'e' || char.ToLowerInvariant(word[i + 1]) == 'i'))
                {
                    dev = "स";
                }
                else if (cMatch.Latin == "c" && (i == word.Length - 1 || !IsVowelChar(word[i + 1])))
                {
                    dev = "क";
                }

                if (prevWasConsonant)
                {
                    sb.Append('्');
                }

                sb.Append(dev);
                i += cMatch.Latin.Length;
                prevWasConsonant = true;
                continue;
            }

            prevWasConsonant = false;
            sb.Append(word[i]);
            i++;
        }

        return sb.ToString();
    }

    private static string TransliterateDevanagariWordToRoman(string word)
    {
        // Step 1: Parse Devanagari word into consonant/vowel clusters to apply Hindi schwa-deletion accurately
        var units = new List<(string BaseRoman, bool IsConsonant, bool HasHalant, bool PrecededByHalant, string MatraRoman, string AfterSigns)>();
        var idx = 0;
        var prevHadHalant = false;

        while (idx < word.Length)
        {
            var ch = word[idx];

            // Check special conjuncts first (क्ष, त्र, ज्ञ, श्र)
            if (idx + 2 < word.Length && word[idx + 1] == '्')
            {
                string? special = null;
                if (ch == 'क' && word[idx + 2] == 'ष') special = "ksh";
                else if (ch == 'त' && word[idx + 2] == 'र') special = "tr";
                else if (ch == 'ज' && word[idx + 2] == 'ञ') special = "gy";
                else if (ch == 'श' && word[idx + 2] == 'र') special = "shr";

                if (special != null)
                {
                    idx += 3;
                    if (idx < word.Length && word[idx] == '़') idx++;
                    var hasHalant = false;
                    var matra = string.Empty;
                    if (idx < word.Length && word[idx] == '्') { hasHalant = true; idx++; }
                    else if (idx < word.Length && MatraToRoman.TryGetValue(word[idx], out var m)) { matra = m; idx++; }
                    var signs = ConsumeNasalSigns(word, ref idx, special);
                    units.Add((special, true, hasHalant, prevHadHalant, matra, signs));
                    prevHadHalant = hasHalant;
                    continue;
                }
            }

            if (IndependentVowelToRoman.TryGetValue(ch, out var indV))
            {
                idx++;
                var signs = ConsumeNasalSigns(word, ref idx, string.Empty);
                units.Add((indV, false, false, false, string.Empty, signs));
                prevHadHalant = false;
                continue;
            }

            // Consonant + optional Nukta '़'
            string? consRoman = null;
            if (idx + 1 < word.Length && word[idx + 1] == '़')
            {
                var composite = word.Substring(idx, 2);
                consRoman = ch switch
                {
                    'क' => "q",
                    'ख' => "kh",
                    'ग' => "gh",
                    'ज' => "z",
                    'ड' => "d",
                    'ढ' => "dh",
                    'फ' => "f",
                    'य' => "y",
                    _ => null
                };
                if (consRoman != null) idx += 2;
            }

            if (consRoman == null && ConsonantToRoman.TryGetValue(ch, out var mappedCons))
            {
                consRoman = mappedCons;
                idx++;
            }

            if (consRoman != null)
            {
                var hasHalant = false;
                var matra = string.Empty;
                if (idx < word.Length && word[idx] == '्')
                {
                    hasHalant = true;
                    idx++;
                }
                else if (idx < word.Length && MatraToRoman.TryGetValue(word[idx], out var m))
                {
                    matra = m;
                    idx++;
                }

                var signs = ConsumeNasalSigns(word, ref idx, consRoman);
                units.Add((consRoman, true, hasHalant, prevHadHalant, matra, signs));
                prevHadHalant = hasHalant;
                continue;
            }

            // Standalone modifier or unknown sign
            if (ch == 'ं' || ch == 'ँ')
            {
                units.Add(("n", false, false, false, string.Empty, string.Empty));
            }
            else if (ch == 'ः')
            {
                units.Add(("h", false, false, false, string.Empty, string.Empty));
            }
            idx++;
            prevHadHalant = false;
        }

        // Step 2: Emit Romanized word with Hindi Schwa Deletion
        var sb = new StringBuilder(units.Count * 3);
        for (var u = 0; u < units.Count; u++)
        {
            var unit = units[u];
            if (!unit.IsConsonant)
            {
                sb.Append(unit.BaseRoman).Append(unit.AfterSigns);
                continue;
            }

            sb.Append(unit.BaseRoman);
            if (unit.HasHalant)
            {
                sb.Append(unit.AfterSigns);
                continue;
            }

            if (!string.IsNullOrEmpty(unit.MatraRoman))
            {
                // Natural Hinglish: word-final long 'ी' is usually written 'i' (kumari, didi, shrimati) unless monosyllable (ji -> ji, sri -> sri)
                var m = unit.MatraRoman;
                if (u == units.Count - 1 && m == "ee" && string.IsNullOrEmpty(unit.AfterSigns))
                {
                    m = "i";
                }
                sb.Append(m).Append(unit.AfterSigns);
                continue;
            }

            // Bare consonant with inherent schwa 'a': apply Hindi schwa-deletion rule
            var isLast = u == units.Count - 1;
            var keepSchwa = true;

            if (isLast)
            {
                // Drop word-final schwa unless following a halant conjunct (satya, priya, prakash? no, prakash ends in single consonant -> drops)
                keepSchwa = unit.PrecededByHalant && units.Count > 1;
            }
            else if (u > 0 && !unit.PrecededByHalant && string.IsNullOrEmpty(unit.AfterSigns))
            {
                // Word-medial open bare syllable drops schwa ONLY if preceding unit had a vowel
                // and next unit has an explicit long matra or consonant (e.g., sarkar, kamla, pariksha, dhadkan)
                var prevHadVowel = !units[u - 1].IsConsonant || !units[u - 1].HasHalant;
                var next = units[u + 1];
                var nextHasExplicitVowelOrStops = !next.IsConsonant || !string.IsNullOrEmpty(next.MatraRoman) || u + 1 < units.Count - 1;
                if (prevHadVowel && next.IsConsonant && !next.HasHalant && nextHasExplicitVowelOrStops && units.Count >= 4)
                {
                    keepSchwa = false;
                }
            }

            if (keepSchwa)
            {
                sb.Append('a');
            }
            sb.Append(unit.AfterSigns);
        }

        return sb.ToString();
    }

    private static string ConsumeNasalSigns(string word, ref int idx, string consHint)
    {
        var sb = new StringBuilder();
        while (idx < word.Length)
        {
            var c = word[idx];
            if (c == 'ं' || c == 'ँ')
            {
                // Use 'm' before labial stop/nasal or word-end anusvara when appropriate; default 'n'
                var nextChar = idx + 1 < word.Length ? word[idx + 1] : '\0';
                var isLabialNext = nextChar == 'प' || nextChar == 'फ' || nextChar == 'ब' || nextChar == 'भ' || nextChar == 'म';
                sb.Append(isLabialNext ? 'm' : 'n');
                idx++;
            }
            else if (c == 'ः')
            {
                sb.Append('h');
                idx++;
            }
            else
            {
                break;
            }
        }
        return sb.ToString();
    }

    private static TokenDef? MatchToken(string text, int index, TokenDef[] tokens)
    {
        for (var t = 0; t < tokens.Length; t++)
        {
            var tok = tokens[t];
            var len = tok.Latin.Length;
            if (index + len > text.Length) continue;
            if (string.CompareOrdinal(text, index, tok.Latin, 0, len) == 0)
            {
                return tok;
            }
        }

        for (var t = 0; t < tokens.Length; t++)
        {
            var tok = tokens[t];
            var len = tok.Latin.Length;
            if (index + len > text.Length) continue;
            if (string.Compare(text, index, tok.Latin, 0, len, StringComparison.OrdinalIgnoreCase) == 0)
            {
                return tok;
            }
        }

        return null;
    }

    private static bool IsTitleCaseWord(string word)
    {
        if (word.Length < 2 || !char.IsUpper(word[0])) return false;
        for (var i = 1; i < word.Length; i++)
        {
            if (char.IsUpper(word[i])) return false;
        }
        return true;
    }

    private static bool IsDevanagariLetterOrSign(char ch)
        => (ch >= '\u0900' && ch <= '\u094F') || (ch >= '\u0958' && ch <= '\u0963') || (ch >= '\u0970' && ch <= '\u097F');

    private static bool IsAsciiLetter(char ch)
        => (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z');

    private static bool IsVowelChar(char ch)
    {
        var l = char.ToLowerInvariant(ch);
        return l == 'a' || l == 'e' || l == 'i' || l == 'o' || l == 'u';
    }

    private static bool IsStopOrSibilant(char ch)
    {
        var l = char.ToLowerInvariant(ch);
        return l == 'k' || l == 'g' || l == 'c' || l == 'j' || l == 't' || l == 'd' ||
               l == 'p' || l == 'b' || l == 's' || l == 'z';
    }
}
