using System;
using System.Collections.Generic;
using System.Text;
using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

/// <summary>
/// Offline bidirectional Sanscript/ITRANS + natural Hinglish phonetic transliterator
/// with Google Input Tools–style multi-candidate generation for interactive word correction.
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

    // Curated Indian DTP, first-name, surname, place, and ID-card/poster word lexicon
    private static readonly Dictionary<string, string> CommonWordLexicon = new(StringComparer.OrdinalIgnoreCase)
    {
        ["roshan"] = "रोशन", ["damor"] = "डामोर", ["bharat"] = "भारत", ["bharatiya"] = "भारतीय",
        ["bhartiya"] = "भारतीय", ["bharati"] = "भारती", ["bharti"] = "भारती", ["hindi"] = "हिंदी",
        ["india"] = "इंडिया", ["indian"] = "इंडियन", ["namaste"] = "नमस्ते", ["namaskar"] = "नमस्कार",
        ["sharma"] = "शर्मा", ["verma"] = "वर्मा", ["gupta"] = "गुप्ता", ["singh"] = "सिंह",
        ["patel"] = "पटेल", ["patil"] = "पाटील", ["patidar"] = "पाटीदार", ["yadav"] = "यादव",
        ["mishra"] = "मिश्रा", ["tiwari"] = "तिवारी", ["pandey"] = "पांडेय", ["dubey"] = "दुबे",
        ["parmar"] = "परमार", ["thakor"] = "ठाकोर", ["thakur"] = "ठाकुर", ["chauhan"] = "चौहान",
        ["solanki"] = "सोलंकी", ["rathod"] = "राठौड़", ["rathore"] = "राठौर", ["meena"] = "मीणा",
        ["katara"] = "कटारा", ["kharadi"] = "खराड़ी", ["ninama"] = "निनामा", ["bhagora"] = "भगोरा",
        ["pargi"] = "पारगी", ["dindor"] = "डिंडोर", ["kumar"] = "कुमार", ["kumari"] = "कुमारी",
        ["rajkumar"] = "राजकुमार", ["shri"] = "श्री", ["shree"] = "श्री", ["shrimati"] = "श्रीमती",
        ["raisen"] = "रायसेन", ["bhopal"] = "भोपाल", ["indore"] = "इंदौर", ["ujjain"] = "उज्जैन",
        ["jabalpur"] = "जबलपुर", ["gwalior"] = "ग्वालियर", ["delhi"] = "दिल्ली", ["dilli"] = "दिल्ली",
        ["jaipur"] = "जयपुर", ["udaipur"] = "उदयपुर", ["banswara"] = "बांसवाड़ा", ["dungarpur"] = "डूंगरपुर",
        ["dahod"] = "दाहोद", ["ahmedabad"] = "अहमदाबाद", ["surat"] = "सूरत", ["vadodara"] = "वडोदरा",
        ["rajkot"] = "राजकोट", ["lucknow"] = "लखनऊ", ["mumbai"] = "मुंबई", ["pune"] = "पुणे",
        ["patna"] = "पटना", ["ranchi"] = "रांची", ["gujarat"] = "गुजरात", ["rajasthan"] = "राजस्थान",
        ["maharashtra"] = "महाराष्ट्र", ["madhya"] = "मध्य", ["uttar"] = "उत्तर", ["pradesh"] = "प्रदेश",
        ["school"] = "स्कूल", ["skool"] = "स्कूल", ["college"] = "कॉलेज", ["public"] = "पब्लिक",
        ["convent"] = "कॉन्वेंट", ["academy"] = "एकेडमी", ["institute"] = "इंस्टीट्यूट", ["hospital"] = "हॉस्पिटल",
        ["high"] = "हाई", ["higher"] = "हायर", ["secondary"] = "सेकेंडरी", ["primary"] = "प्राइमरी",
        ["english"] = "इंग्लिश", ["medium"] = "मीडियम", ["vidyalaya"] = "विद्यालय", ["vidyalay"] = "विद्यालय",
        ["mahavidyalaya"] = "महाविद्यालय", ["shiksha"] = "शिक्षा", ["prakash"] = "प्रकाश", ["vikas"] = "विकास",
        ["sarkar"] = "सरकार", ["mahila"] = "महिला", ["balika"] = "बालिका", ["shishu"] = "शिशु",
        ["mandir"] = "मंदिर", ["sanskrit"] = "संस्कृत", ["krishna"] = "कृष्ण", ["vishnu"] = "विष्णु",
        ["ganesh"] = "गणेश", ["mahesh"] = "महेश", ["ramesh"] = "रमेश", ["suresh"] = "सुरेश",
        ["dinesh"] = "दिनेश", ["rajesh"] = "राजेश", ["naresh"] = "नरेश", ["mukesh"] = "मुकेश",
        ["rakesh"] = "राकेश", ["manish"] = "मनीष", ["harish"] = "हरीश", ["deepak"] = "दीपक",
        ["sandeep"] = "संदीप", ["kuldeep"] = "कुलदीप", ["vishal"] = "विशाल", ["rahul"] = "राहुल",
        ["kunal"] = "कुणाल", ["karan"] = "करण", ["tarun"] = "तरुण", ["varun"] = "वरुण",
        ["anil"] = "अनिल", ["sunil"] = "सुनील", ["ram"] = "राम", ["shyam"] = "श्याम",
        ["raju"] = "राजू", ["ramu"] = "रामू", ["kalu"] = "कालू", ["bablu"] = "बबलू",
        ["chhotu"] = "छोटू", ["mintu"] = "मिंटू", ["pintu"] = "पिंटू", ["banti"] = "बंटी",
        ["kavita"] = "कविता", ["mamta"] = "ममता", ["babita"] = "बबीता", ["sunita"] = "सुनीता",
        ["anita"] = "अनीता", ["sarita"] = "सरिता", ["geeta"] = "गीता", ["seema"] = "सीमा",
        ["reema"] = "रीमा", ["neelam"] = "नीलम", ["poonam"] = "पूनम", ["sonam"] = "सोनम",
        ["monika"] = "मोनिका", ["priyanka"] = "प्रियंका", ["kajal"] = "काजल", ["payal"] = "पायल",
        ["komal"] = "कोमल", ["sheetal"] = "शीतल", ["kalpana"] = "कल्पना", ["vandana"] = "वंदना",
        ["archana"] = "अर्चना", ["bhavna"] = "भावना", ["sapna"] = "सपना", ["swati"] = "स्वाति",
        ["preeti"] = "प्रीति", ["arti"] = "आरती", ["aarti"] = "आरती", ["shanti"] = "शांति",
        ["kiran"] = "किरण", ["asha"] = "आशा", ["pooja"] = "पूजा", ["priya"] = "प्रिया",
        ["devi"] = "देवी", ["lakshmi"] = "लक्ष्मी", ["laxmi"] = "लक्ष्मी", ["saraswati"] = "सरस्वती",
        ["parvati"] = "पार्वती", ["durga"] = "दुर्गा", ["kali"] = "काली", ["ganpati"] = "गणपति",
        ["hanuman"] = "हनुमान", ["mahadev"] = "महादेव", ["prajapati"] = "प्रजापति", ["kumawat"] = "कुमावत",
        ["vishwakarma"] = "विश्वकर्मा", ["malviya"] = "मालवीय", ["banjara"] = "बंजारा",
        ["tripathi"] = "त्रिपाठी", ["chaturvedi"] = "चतुर्वेदी", ["pandit"] = "पंडित", ["dwivedi"] = "द्विवेदी",
        ["pathak"] = "पाठक", ["joshi"] = "जोशी", ["bhatt"] = "भट्ट", ["kulkarni"] = "कुलकर्णी",
        ["deshmukh"] = "देशमुख", ["sahu"] = "साहू", ["jaiswal"] = "जायसवाल", ["agrawal"] = "अग्रवाल",
        ["agarwal"] = "अग्रवाल", ["mahajan"] = "महाजन", ["chopra"] = "चोपड़ा", ["malhotra"] = "मल्होत्रा",
        ["khanna"] = "खन्ना", ["mehta"] = "मेहता", ["desai"] = "देसाई", ["modi"] = "मोदी",
        ["gandhi"] = "गांधी", ["nehru"] = "नेहरू", ["ambedkar"] = "अंबेडकर", ["subhash"] = "सुभाष",
        ["azad"] = "आज़ाद", ["seva"] = "सेवा", ["samiti"] = "समिति", ["kendra"] = "केंद्र",
        ["nagar"] = "नगर", ["gram"] = "ग्राम", ["village"] = "ग्राम", ["jila"] = "जिला",
        ["district"] = "जिला", ["tehsil"] = "तहसील", ["taluka"] = "तालुका", ["thana"] = "थाना",
        ["state"] = "राज्य", ["city"] = "शहर", ["road"] = "रोड", ["market"] = "मार्केट",
        ["colony"] = "कॉलोनी", ["ward"] = "वार्ड", ["patrika"] = "पत्रिका", ["parichay"] = "परिचय",
        ["patra"] = "पत्र", ["kard"] = "कार्ड", ["card"] = "कार्ड", ["id"] = "आईडी",
        ["roll"] = "रोल", ["no"] = "नंबर", ["number"] = "नंबर", ["name"] = "नाम", ["naam"] = "नाम",
        ["father"] = "पिता", ["pita"] = "पिता", ["mother"] = "माता", ["mata"] = "माता",
        ["address"] = "पता", ["pata"] = "पता", ["class"] = "कक्षा", ["kaksha"] = "कक्षा",
        ["mobile"] = "मोबाइल", ["phone"] = "फ़ोन", ["email"] = "ईमेल", ["website"] = "वेबसाइट",
        ["photo"] = "फ़ोटो", ["pincode"] = "पिनकोड", ["pin"] = "पिन", ["date"] = "दिनांक",
        ["dinank"] = "दिनांक", ["time"] = "समय", ["janm"] = "जन्म", ["tithi"] = "तिथि",
        ["varsh"] = "वर्ष", ["satra"] = "सत्र", ["principal"] = "प्राचार्य", ["teacher"] = "शिक्षक",
        ["student"] = "छात्र", ["signature"] = "हस्ताक्षर", ["mahoday"] = "महोदय",
        ["dhanyawad"] = "धन्यवाद", ["dhanyavad"] = "धन्यवाद", ["thanks"] = "धन्यवाद",
        ["welcome"] = "स्वागतम्", ["swagat"] = "स्वागत", ["swagatam"] = "स्वागतम्",
        ["shubh"] = "शुभ", ["happy"] = "शुभ", ["dipawali"] = "दीपावली", ["diwali"] = "दिवाली",
        ["holi"] = "होली", ["jayanti"] = "जयंती"
    };

    // Curated alternative spellings (Google Input Tools–style top suggestions)
    private static readonly Dictionary<string, string[]> KnownAlternatives = new(StringComparer.OrdinalIgnoreCase)
    {
        ["hindi"] = new[] { "हिंदी", "हिन्दी" },
        ["damor"] = new[] { "डामोर", "दमोर", "दामोर", "डमोर" },
        ["roshan"] = new[] { "रोशन", "रौशन" },
        ["kiran"] = new[] { "किरण", "किरन", "कीरन" },
        ["manish"] = new[] { "मनीष", "मनिष", "मनीश" },
        ["harish"] = new[] { "हरीश", "हरिश", "हरीष" },
        ["ramesh"] = new[] { "रमेश", "रमेष" },
        ["meena"] = new[] { "मीणा", "मीना" },
        ["rathod"] = new[] { "राठौड़", "राठोड", "राठौड" },
        ["thakor"] = new[] { "ठाकोर", "ठाकौर", "थकोर", "ठाकुर" },
        ["parmar"] = new[] { "परमार", "परमर" },
        ["chauhan"] = new[] { "चौहान", "चोहान", "चौहन" },
        ["patel"] = new[] { "पटेल", "पाटेल" },
        ["patil"] = new[] { "पाटील", "पटिल", "पाटिल" },
        ["patidar"] = new[] { "पाटीदार", "पातिदार", "पटिदार" },
        ["kal"] = new[] { "कल", "काल" },
        ["kam"] = new[] { "कम", "काम" },
        ["nam"] = new[] { "नाम", "नम" },
        ["ram"] = new[] { "राम", "रम" },
        ["bharati"] = new[] { "भारती", "भरती" },
        ["shri"] = new[] { "श्री", "श्रि" },
        ["shree"] = new[] { "श्री", "श्रे" },
        ["mandir"] = new[] { "मंदिर", "मन्दिर" },
        ["sanjay"] = new[] { "संजय", "सञ्जय" },
        ["soni"] = new[] { "सोनी", "सोनि", "सोणी" }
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

    private static readonly (char Source, char Target)[] VariantCharPairs =
    {
        ('द', 'ड'), ('ड', 'द'),
        ('त', 'ट'), ('ट', 'त'),
        ('थ', 'ठ'), ('ठ', 'थ'),
        ('ध', 'ढ'), ('ढ', 'ध'),
        ('न', 'ण'), ('ण', 'न'),
        ('श', 'ष'), ('ष', 'श'), ('श', 'स'), ('स', 'श'),
        ('ि', 'ी'), ('ी', 'ि'),
        ('ु', 'ू'), ('ू', 'ु'),
        ('े', 'ै'), ('ै', 'े'),
        ('ो', 'ौ'), ('ौ', 'ो')
    };

    private static readonly (string From, string To)[] VariantStringReplacements =
    {
        ("ड़", "द"), ("द", "ड़"),
        ("ड", "ड़"), ("ड़", "ड"),
        ("फ़", "फ"), ("फ", "फ़"),
        ("ज़", "ज"), ("ज", "ज़"),
        ("ं", "न्"), ("ं", "म्"),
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
            VerificationNotes = "Bidirectional phonetic transliteration with multi-candidate suggestions.",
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

    public static string TransliterateToUnicode(
        string input,
        out int tokenCount,
        IDictionary<string, string>? wordOverrides = null)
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
                if (wordOverrides != null && wordOverrides.TryGetValue(word, out var custom) && !string.IsNullOrWhiteSpace(custom))
                {
                    sb.Append(custom);
                }
                else
                {
                    sb.Append(TransliterateWordToDevanagari(word));
                }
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

    /// <summary>
    /// Generates ranked Google Input Tools–style Unicode Hindi suggestions for a single English/Hinglish word.
    /// </summary>
    public static IReadOnlyList<string> GetCandidatesForWord(
        string englishWord,
        IDictionary<string, string>? wordOverrides = null,
        int maxResults = 6)
    {
        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        void AddUnique(string candidate)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && results.Count < maxResults && seen.Add(candidate))
            {
                results.Add(candidate);
            }
        }

        if (string.IsNullOrWhiteSpace(englishWord))
        {
            return results;
        }

        var trimmed = englishWord.Trim();
        if (wordOverrides != null && wordOverrides.TryGetValue(trimmed, out var overrideWord))
        {
            AddUnique(overrideWord);
        }

        var primary = TransliterateWordToDevanagari(trimmed);
        AddUnique(primary);

        if (KnownAlternatives.TryGetValue(trimmed, out var curated))
        {
            foreach (var alt in curated)
            {
                AddUnique(alt);
            }
        }

        // Generate systematic phonetic variants directly from English spelling
        var lower = IsTitleCaseWord(trimmed)
            ? char.ToLowerInvariant(trimmed[0]) + trimmed.Substring(1)
            : trimmed;

        // 1. Toggle ending vowel length (-a vs -aa, -i vs -ee, -u vs -oo)
        if (lower.EndsWith("a", StringComparison.Ordinal) && !lower.EndsWith("aa", StringComparison.Ordinal) && lower.Length > 2)
        {
            AddUnique(TransliterateWordCore(lower.Substring(0, lower.Length - 1) + "aa", preferLongFinalA: true));
            AddUnique(TransliterateWordCore(lower, preferLongFinalA: false));
        }
        else if (lower.EndsWith("i", StringComparison.Ordinal) && !lower.EndsWith("ai", StringComparison.Ordinal) && lower.Length > 2)
        {
            AddUnique(TransliterateWordCore(lower.Substring(0, lower.Length - 1) + "ee"));
            AddUnique(TransliterateWordCore(lower, preferLongFinalI: false));
        }
        else if (lower.EndsWith("u", StringComparison.Ordinal) && lower.Length > 2)
        {
            AddUnique(TransliterateWordCore(lower.Substring(0, lower.Length - 1) + "oo"));
            AddUnique(TransliterateWordCore(lower, preferLongFinalU: false));
        }

        // 2. Retroflex/Dental substitutions (D/T/N/Th/Dh/Sh) and first-vowel lengthening (e.g. a->aa after first consonant)
        foreach (var swapped in GenerateLatinVariants(lower))
        {
            AddUnique(TransliterateWordCore(swapped));
            if (results.Count >= maxResults) break;
        }

        // 3. Devanagari character/matra alternatives around primary output
        if (results.Count < maxResults)
        {
            foreach (var devVar in GenerateDevanagariVariants(primary))
            {
                AddUnique(devVar);
                if (results.Count >= maxResults) break;
            }
        }

        return results;
    }

    public static IReadOnlyList<string> GetUnicodeWordVariants(string unicodeWord, int maxResults = 6)
    {
        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(unicodeWord)) return results;

        var trimmed = unicodeWord.Trim();
        if (seen.Add(trimmed)) results.Add(trimmed);

        foreach (var v in GenerateDevanagariVariants(trimmed))
        {
            if (seen.Add(v))
            {
                results.Add(v);
                if (results.Count >= maxResults) break;
            }
        }

        return results;
    }

    private static IEnumerable<string> GenerateLatinVariants(string word)
    {
        // Dental <-> Retroflex single-step swaps on word letters
        for (var i = 0; i < word.Length; i++)
        {
            var c = word[i];
            if (c == 'd') yield return word.Substring(0, i) + 'D' + word.Substring(i + 1);
            else if (c == 't') yield return word.Substring(0, i) + 'T' + word.Substring(i + 1);
            else if (c == 'n') yield return word.Substring(0, i) + 'N' + word.Substring(i + 1);
            else if (c == 'D') yield return word.Substring(0, i) + 'd' + word.Substring(i + 1);
            else if (c == 'T') yield return word.Substring(0, i) + 't' + word.Substring(i + 1);
        }

        // Lengthen 'a' -> 'aa', 'i' -> 'ee', 'u' -> 'oo' inside word
        for (var i = 1; i < word.Length; i++)
        {
            var c = word[i];
            if (c == 'a' && !IsVowelChar(word[i - 1]) && (i + 1 >= word.Length || word[i + 1] != 'a'))
            {
                yield return word.Substring(0, i) + "aa" + word.Substring(i + 1);
            }
            else if (c == 'i' && !IsVowelChar(word[i - 1]) && (i + 1 >= word.Length || word[i + 1] != 'i'))
            {
                yield return word.Substring(0, i) + "ee" + word.Substring(i + 1);
            }
            else if (c == 'u' && !IsVowelChar(word[i - 1]) && (i + 1 >= word.Length || word[i + 1] != 'u'))
            {
                yield return word.Substring(0, i) + "oo" + word.Substring(i + 1);
            }
        }

        // Toggle 'sh' <-> 'Sh'
        if (word.Contains("sh"))
        {
            yield return word.Replace("sh", "Sh");
        }
        if (word.EndsWith("ai", StringComparison.Ordinal) && word.Length > 3)
        {
            yield return word.Substring(0, word.Length - 2) + "aai";
        }
    }

    private static IEnumerable<string> GenerateDevanagariVariants(string devWord)
    {
        // Ending aa/bare alternation
        if (devWord.EndsWith("ा", StringComparison.Ordinal) && devWord.Length > 2)
        {
            yield return devWord.Substring(0, devWord.Length - 1);
        }
        else if (devWord.Length >= 2 && IsConsonantChar(devWord[devWord.Length - 1]))
        {
            yield return devWord + "ा";
        }

        for (var i = 0; i < devWord.Length; i++)
        {
            var ch = devWord[i];
            foreach (var pair in VariantCharPairs)
            {
                if (ch == pair.Source)
                {
                    yield return devWord.Substring(0, i) + pair.Target + devWord.Substring(i + 1);
                }
            }
        }

        foreach (var pair in VariantStringReplacements)
        {
            var idx = devWord.IndexOf(pair.From, StringComparison.Ordinal);
            if (idx >= 0)
            {
                yield return devWord.Substring(0, idx) + pair.To + devWord.Substring(idx + pair.From.Length);
            }
        }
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

        if (IsTitleCaseWord(word))
        {
            word = char.ToLowerInvariant(word[0]) + word.Substring(1);
        }

        return TransliterateWordCore(word);
    }

    private static string TransliterateWordCore(
        string word,
        bool preferLongFinalA = true,
        bool preferLongFinalI = true,
        bool preferLongFinalU = true)
    {
        var sb = new StringBuilder(word.Length * 2);
        var i = 0;
        var prevWasConsonant = false;

        while (i < word.Length)
        {
            // Vocalic 'ri' -> ऋ / ृ ONLY when word-initial before consonant or directly after consonant (NEVER after a vowel like 'harish' or 'sarita')
            if (i + 2 < word.Length &&
                string.Compare(word, i, "ri", 0, 2, StringComparison.OrdinalIgnoreCase) == 0 &&
                (prevWasConsonant || i == 0) &&
                !IsVowelChar(word[i + 2]) &&
                word[i + 2] != 'y')
            {
                sb.Append(prevWasConsonant ? 'ृ' : 'ऋ');
                i += 2;
                prevWasConsonant = false;
                continue;
            }

            // Nasalization: 'n' before non-nasal stop/sibilant -> Anusvara 'ं'; 'm' -> 'ं' ONLY before 'b'/'p' labials (except word-start/mamta)
            if ((word[i] == 'n' || word[i] == 'm') && i > 0 && !prevWasConsonant)
            {
                var nextIdx = i + 1;
                if (nextIdx < word.Length && !IsVowelChar(word[nextIdx]))
                {
                    var nextCh = char.ToLowerInvariant(word[nextIdx]);
                    var useAnusvaraForN = word[i] == 'n' && IsStopOrSibilant(nextCh) &&
                                          nextCh != 'h' && nextCh != 'y' && nextCh != 'n' && nextCh != 'm';
                    var useAnusvaraForM = word[i] == 'm' && (nextCh == 'b' || nextCh == 'p') && i >= 2;
                    if (useAnusvaraForN || useAnusvaraForM)
                    {
                        sb.Append('ं');
                        i++;
                        prevWasConsonant = false;
                        continue;
                    }
                }
            }

            // Word-final "-ai" after a consonant in multi-syllable words ("desai", "sagai") -> ाई (except short monosyllables like "hai", "mai")
            if (i == word.Length - 2 && prevWasConsonant && word.Length >= 4 &&
                string.Compare(word, i, "ai", 0, 2, StringComparison.OrdinalIgnoreCase) == 0)
            {
                sb.Append("ाई");
                i += 2;
                prevWasConsonant = false;
                continue;
            }

            // Word-final "ey" -> 'े' (e.g. "pandey" -> "पांडे", "dubey" -> "दुबे")
            if (i == word.Length - 2 && prevWasConsonant &&
                string.Compare(word, i, "ey", 0, 2, StringComparison.OrdinalIgnoreCase) == 0)
            {
                sb.Append('े');
                i += 2;
                prevWasConsonant = false;
                continue;
            }

            // Word-final 'y' after consonant -> 'ी' (e.g. "chaudhary", "mistry")
            if (i == word.Length - 1 && prevWasConsonant && char.ToLowerInvariant(word[i]) == 'y')
            {
                sb.Append('ी');
                i++;
                prevWasConsonant = false;
                continue;
            }

            // Word-final single 'a' in multi-syllable feminine/DTP words ("kavita", "mamta", "sunita", "durga", "mehta") -> ा when preferLongFinalA
            if (preferLongFinalA && i == word.Length - 1 && prevWasConsonant && word[i] == 'a' && word.Length >= 4)
            {
                var prevC = i >= 1 ? char.ToLowerInvariant(word[i - 1]) : '\0';
                // Words ending in "-ya", "-va", "-wa", "-ndra" frequently represent conjunct implicit -a ("divya", "devendra")
                var likelyImplicit = (i >= 2 && prevC == 'y' && !IsVowelChar(word[i - 2])) ||
                                     (i >= 3 && word.EndsWith("ndra", StringComparison.OrdinalIgnoreCase));
                if (!likelyImplicit)
                {
                    sb.Append('ा');
                    i++;
                    prevWasConsonant = false;
                    continue;
                }
            }

            // Word-final single 'i' -> 'ी' vs 'ि' in multi-syllable words ("devi", "modi", "joshi")
            if (preferLongFinalI && i == word.Length - 1 && prevWasConsonant && word[i] == 'i' && word.Length >= 4)
            {
                sb.Append('ी');
                i++;
                prevWasConsonant = false;
                continue;
            }

            // Word-final single 'u' -> 'ू' vs 'ु' in multi-syllable words ("raju", "bablu", "sahu", "nehru")
            if (preferLongFinalU && i == word.Length - 1 && prevWasConsonant && word[i] == 'u' && word.Length >= 4)
            {
                sb.Append('ू');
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
        var units = new List<(string BaseRoman, bool IsConsonant, bool HasHalant, bool PrecededByHalant, string MatraRoman, string AfterSigns)>();
        var idx = 0;
        var prevHadHalant = false;

        while (idx < word.Length)
        {
            var ch = word[idx];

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
                    var signs = ConsumeNasalSigns(word, ref idx);
                    units.Add((special, true, hasHalant, prevHadHalant, matra, signs));
                    prevHadHalant = hasHalant;
                    continue;
                }
            }

            if (IndependentVowelToRoman.TryGetValue(ch, out var indV))
            {
                idx++;
                var signs = ConsumeNasalSigns(word, ref idx);
                units.Add((indV, false, false, false, string.Empty, signs));
                prevHadHalant = false;
                continue;
            }

            string? consRoman = null;
            if (idx + 1 < word.Length && word[idx + 1] == '़')
            {
                consRoman = ch switch
                {
                    'क' => "q", 'ख' => "kh", 'ग' => "gh", 'ज' => "z",
                    'ड' => "d", 'ढ' => "dh", 'फ' => "f", 'य' => "y",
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

                var signs = ConsumeNasalSigns(word, ref idx);
                units.Add((consRoman, true, hasHalant, prevHadHalant, matra, signs));
                prevHadHalant = hasHalant;
                continue;
            }

            if (ch == 'ं' || ch == 'ँ') units.Add(("n", false, false, false, string.Empty, string.Empty));
            else if (ch == 'ः') units.Add(("h", false, false, false, string.Empty, string.Empty));
            idx++;
            prevHadHalant = false;
        }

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
                var m = unit.MatraRoman;
                if (u == units.Count - 1 && m == "ee" && string.IsNullOrEmpty(unit.AfterSigns))
                {
                    m = "i";
                }
                sb.Append(m).Append(unit.AfterSigns);
                continue;
            }

            var isLast = u == units.Count - 1;
            var keepSchwa = true;

            if (isLast)
            {
                keepSchwa = unit.PrecededByHalant && units.Count > 1;
            }
            else if (u > 0 && !unit.PrecededByHalant && string.IsNullOrEmpty(unit.AfterSigns))
            {
                var prevHadVowel = !units[u - 1].IsConsonant || !units[u - 1].HasHalant;
                var next = units[u + 1];
                var nextHasExplicitVowelOrStops = !next.IsConsonant || !string.IsNullOrEmpty(next.MatraRoman) || u + 1 < units.Count - 1;
                if (prevHadVowel && next.IsConsonant && !next.HasHalant && nextHasExplicitVowelOrStops && units.Count >= 4)
                {
                    keepSchwa = false;
                }
            }

            if (keepSchwa) sb.Append('a');
            sb.Append(unit.AfterSigns);
        }

        return sb.ToString();
    }

    private static string ConsumeNasalSigns(string word, ref int idx)
    {
        var sb = new StringBuilder();
        while (idx < word.Length)
        {
            var c = word[idx];
            if (c == 'ं' || c == 'ँ')
            {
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

    private static bool IsConsonantChar(char ch)
        => ch >= 'क' && ch <= 'ह';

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
