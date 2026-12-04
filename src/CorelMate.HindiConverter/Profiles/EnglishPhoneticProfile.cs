using System;
using System.Collections.Generic;
using System.Text;
using CorelMate.HindiConverter.Core;

namespace CorelMate.HindiConverter.Profiles;

/// <summary>
/// Offline English/Hinglish phonetic-to-Devanagari transliterator.
/// Allows typing or loading Romanized Hindi / English text (e.g. "namaste bharat", "sharma", "school")
/// and converting it into Canonical Unicode Devanagari, which can then be encoded into ANY
/// verified destination Hindi font (Unicode, Kruti Dev 010, DevLys 010, Shree Dev 0714, Chanakya, Abbasi).
/// </summary>
public static class EnglishPhoneticProfile
{
    public const string ProfileId = "english_phonetic";

    private sealed class TokenDef
    {
        public TokenDef(string latin, string devanagari, string? matra = null, bool isVowel = false, bool isConsonant = false)
        {
            Latin = latin;
            Devanagari = devanagari;
            Matra = matra;
            IsVowel = isVowel;
            IsConsonant = isConsonant;
        }

        public string Latin { get; }
        public string Devanagari { get; }
        public string? Matra { get; }
        public bool IsVowel { get; }
        public bool IsConsonant { get; }
    }

    // Common Hindi & Indian DTP words where everyday Hinglish drops long-aa markers or doubles
    private static readonly Dictionary<string, string> CommonWordLexicon = new(StringComparer.OrdinalIgnoreCase)
    {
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
        ["kumar"] = "कुमार",
        ["kumari"] = "कुमारी",
        ["roshan"] = "रोशन",
        ["raisen"] = "रायसेन",
        ["bhopal"] = "भोपाल",
        ["indore"] = "इंदौर",
        ["delhi"] = "दिल्ली",
        ["dilli"] = "दिल्ली",
        ["jaipur"] = "जयपुर",
        ["lucknow"] = "लखनऊ",
        ["mumbai"] = "मुंबई",
        ["pune"] = "पुणे",
        ["school"] = "स्कूल",
        ["skool"] = "स्कूल",
        ["public"] = "पब्लिक",
        ["convent"] = "कॉन्वेंट",
        ["academy"] = "एकेडमी",
        ["high"] = "हाई",
        ["higher"] = "हायर",
        ["secondary"] = "सेकेंडरी",
        ["primary"] = "प्राइमरी",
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
        ["naresh"] = "नरेस",
        ["ram"] = "राम",
        ["shyam"] = "श्याम",
        ["kiran"] = "किरण",
        ["asha"] = "आशा",
        ["seva"] = "सेवा",
        ["samiti"] = "समिति",
        ["kendra"] = "केंद्र",
        ["nagar"] = "नगर",
        ["gram"] = "ग्राम",
        ["jila"] = "जिला",
        ["tehsil"] = "तहसील",
        ["thana"] = "थाना",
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
        ["pita"] = "पिता",
        ["mata"] = "माता",
        ["pata"] = "पता",
        ["class"] = "कक्षा",
        ["kaksha"] = "कक्षा",
        ["mobile"] = "मोबाइल",
        ["phone"] = "फ़ोन",
        ["date"] = "दिनांक",
        ["dinank"] = "दिनांक",
        ["janm"] = "जन्म",
        ["tithi"] = "तिथि",
        ["varsh"] = "वर्ष",
        ["satra"] = "सत्र",
        ["mahoday"] = "महोदय",
        ["dhanyawad"] = "धन्यवाद",
        ["dhanyavad"] = "धन्यवाद",
        ["swagatam"] = "स्वागतम",
        ["shubh"] = "शुभ",
        ["dipawali"] = "दीपावली",
        ["diwali"] = "दिवाली",
        ["holi"] = "होली",
        ["jayanti"] = "जयंती"
    };

    private static readonly TokenDef[] VowelTokens =
    {
        new("rri", "ॠ", "ॄ", isVowel: true),
        new("aa", "आ", "ा", isVowel: true),
        new("ee", "ई", "ी", isVowel: true),
        new("ii", "ई", "ी", isVowel: true),
        new("oo", "ऊ", "ू", isVowel: true),
        new("uu", "ऊ", "ू", isVowel: true),
        new("ai", "ऐ", "ै", isVowel: true),
        new("ei", "ऐ", "ै", isVowel: true),
        new("au", "औ", "ौ", isVowel: true),
        new("ou", "औ", "ौ", isVowel: true),
        new("ri", "ऋ", "ृ", isVowel: true),
        new("A", "आ", "ा", isVowel: true),
        new("I", "ई", "ी", isVowel: true),
        new("U", "ऊ", "ू", isVowel: true),
        new("E", "ऐ", "ै", isVowel: true),
        new("O", "औ", "ौ", isVowel: true),
        new("a", "अ", "", isVowel: true),
        new("i", "इ", "ि", isVowel: true),
        new("u", "उ", "ु", isVowel: true),
        new("e", "ए", "े", isVowel: true),
        new("o", "ओ", "ो", isVowel: true)
    };

    private static readonly TokenDef[] ConsonantTokens =
    {
        new("ksh", "क्ष", isConsonant: true),
        new("chh", "छ", isConsonant: true),
        new("shr", "श्र", isConsonant: true),
        new("shh", "ष", isConsonant: true),
        new("kh", "ख", isConsonant: true),
        new("gh", "घ", isConsonant: true),
        new("ng", "ङ", isConsonant: true),
        new("ch", "च", isConsonant: true),
        new("jh", "झ", isConsonant: true),
        new("ny", "ञ", isConsonant: true),
        new("Th", "ठ", isConsonant: true),
        new("Dh", "ढ", isConsonant: true),
        new("th", "थ", isConsonant: true),
        new("dh", "ध", isConsonant: true),
        new("ph", "फ", isConsonant: true),
        new("bh", "भ", isConsonant: true),
        new("sh", "श", isConsonant: true),
        new("Sh", "ष", isConsonant: true),
        new("tr", "त्र", isConsonant: true),
        new("gy", "ज्ञ", isConsonant: true),
        new("k", "क", isConsonant: true),
        new("c", "च", isConsonant: true),
        new("g", "ग", isConsonant: true),
        new("j", "ज", isConsonant: true),
        new("T", "ट", isConsonant: true),
        new("D", "ड", isConsonant: true),
        new("N", "ण", isConsonant: true),
        new("t", "त", isConsonant: true),
        new("d", "द", isConsonant: true),
        new("n", "न", isConsonant: true),
        new("p", "प", isConsonant: true),
        new("f", "फ़", isConsonant: true),
        new("b", "ब", isConsonant: true),
        new("m", "म", isConsonant: true),
        new("y", "य", isConsonant: true),
        new("r", "र", isConsonant: true),
        new("l", "ल", isConsonant: true),
        new("v", "व", isConsonant: true),
        new("w", "व", isConsonant: true),
        new("s", "स", isConsonant: true),
        new("h", "ह", isConsonant: true),
        new("q", "क़", isConsonant: true),
        new("x", "क्ष", isConsonant: true),
        new("z", "ज़", isConsonant: true)
    };

    public static EncodingProfile Create()
    {
        var profile = new EncodingProfile
        {
            Id = ProfileId,
            DisplayName = "English (Type in Hindi)",
            Family = "Phonetic Transliteration",
            Version = "Offline Phonetic / Hinglish → Devanagari",
            IsUnicode = false,
            SupportsDecode = true,
            SupportsEncode = false,
            VerificationStatus = VerificationStatus.VerifiedComplete,
            MappingSource = "Built-in phonetic Hindi transliteration engine + curated CorelDRAW DTP word lexicon",
            VerificationNotes = "Converts English / Hinglish phonetic words (e.g. 'namaste bharat') into Canonical Unicode Devanagari for any target font.",
            DefaultFontName = "Arial"
        };

        profile.FontPresets.AddRange(new[] { "Arial", "Calibri", "Segoe UI", "Times New Roman" });
        profile.FontNameHints.AddRange(new[]
        {
            "Arial",
            "Calibri",
            "Segoe UI",
            "Times New Roman",
            "Verdana",
            "Tahoma",
            "Helvetica",
            "Cambria",
            "Georgia",
            "Roboto",
            "Open Sans",
            "Poppins",
            "Montserrat",
            "Lato",
            "Trebuchet MS",
            "Century Gothic",
            "Impact",
            "Comic Sans MS"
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
                sb.Append(TransliterateWord(word));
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

    private static string TransliterateWord(string word)
    {
        if (CommonWordLexicon.TryGetValue(word, out var exact))
        {
            return exact;
        }

        var sb = new StringBuilder(word.Length * 2);
        var i = 0;
        var prevWasConsonant = false;

        while (i < word.Length)
        {
            // Handle nasalization (n/m followed immediately by another consonant) -> Anusvara 'ं'
            if ((word[i] == 'n' || word[i] == 'm') && i > 0 && !prevWasConsonant)
            {
                var nextIdx = i + 1;
                if (nextIdx < word.Length && IsStopOrSibilant(word[nextIdx]) && !IsVowelChar(word[nextIdx]))
                {
                    // Avoid turning 'nh', 'ny', 'nm', 'nr', 'nl', 'nw' or 'mr' into anusvara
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

            var vMatch = MatchToken(word, i, VowelTokens);
            if (vMatch != null)
            {
                if (prevWasConsonant)
                {
                    sb.Append(vMatch.Matra);
                }
                else
                {
                    sb.Append(vMatch.Devanagari);
                }

                i += vMatch.Latin.Length;
                prevWasConsonant = false;
                continue;
            }

            var cMatch = MatchToken(word, i, ConsonantTokens);
            if (cMatch != null)
            {
                if (prevWasConsonant)
                {
                    sb.Append('्');
                }

                sb.Append(cMatch.Devanagari);
                i += cMatch.Latin.Length;
                prevWasConsonant = true;
                continue;
            }

            // Fallback: preserve unknown Latin char verbatim
            if (prevWasConsonant)
            {
                prevWasConsonant = false;
            }
            sb.Append(word[i]);
            i++;
        }

        // In Hindi, an open consonant at word end keeps implicit 'a' (no trailing halant)
        // e.g. 'kamal' -> कमल, 'bharat' -> भारत, 'raman' -> रमन
        return sb.ToString();
    }

    private static TokenDef? MatchToken(string text, int index, TokenDef[] tokens)
    {
        for (var t = 0; t < tokens.Length; t++)
        {
            var tok = tokens[t];
            var len = tok.Latin.Length;
            if (index + len > text.Length) continue;

            // Case-sensitive match first (distinguishes 'T'/'t', 'D'/'d', 'A'/'a', 'N'/'n'),
            // then case-insensitive fallback for capitalized normal words like "Namaste" / "Bharat"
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
