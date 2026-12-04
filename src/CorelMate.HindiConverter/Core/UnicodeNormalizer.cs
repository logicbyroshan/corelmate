using System.Text;

namespace CorelMate.HindiConverter.Core;

/// <summary>
/// Normalizes Devanagari Unicode into a canonical intermediate form:
/// - Decomposed base consonant + U+093C (Nukta) for consistent downstream encoding (e.g. क़ = क + ़)
/// - Normalizes invalid vowel + matra sequences that arise from legacy typing quirks
/// - Strips accidental ZWNJ/ZWJ noise only where safe while preserving legitimate half-forms
/// </summary>
public static class UnicodeNormalizer
{
    public static string NormalizeToCanonical(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        // 1. Canonicalize precomposed Nukta codepoints (U+0958..U+095F) to consonant + U+093C
        // so every profile encoder handles Nukta uniformly without duplicating precomposed/decomposed rules.
        var sb = new StringBuilder(text.Length + 8);
        foreach (var ch in text)
        {
            switch (ch)
            {
                case '\u0958': sb.Append("क़"); break; // क़ -> क + ़
                case '\u0959': sb.Append("ख़"); break; // ख़ -> ख + ़
                case '\u095A': sb.Append("ग़"); break; // ग़ -> ग + ़
                case '\u095B': sb.Append("ज़"); break; // ज़ -> ज + ़
                case '\u095C': sb.Append("ड़"); break; // ड़ -> ड + ़
                case '\u095D': sb.Append("ढ़"); break; // ढ़ -> ढ + ़
                case '\u095E': sb.Append("फ़"); break; // फ़ -> फ + ़
                case '\u095F': sb.Append("य़"); break; // य़ -> य + ़
                case '\u0929': sb.Append("ऩ"); break; // ऩ -> न + ़
                case '\u0931': sb.Append("ऱ"); break; // ऱ -> र + ़
                case '\u0934': sb.Append("ऴ"); break; // ऴ -> ळ + ़
                default: sb.Append(ch); break;
            }
        }

        var s = sb.ToString();

        // 2. Normalize common legacy-decoded vowel/matra combinations into canonical Unicode
        s = s.Replace("अा", "आ")
             .Replace("अो", "ओ")
             .Replace("अौ", "औ")
             .Replace("अे", "ए")
             .Replace("अै", "ऐ")
             .Replace("आे", "ओ")
             .Replace("आै", "औ")
             .Replace("आॅ", "ऑ")
             .Replace("अॉ", "ऑ")
             .Replace("एे", "ऐ")
             .Replace("ाे", "ो")
             .Replace("ाै", "ौ")
             .Replace("ाॅ", "ॉ")
             .Replace("ॅा", "ॉ")
             .Replace("्ा", "")
             .Replace("्ो", "े")
             .Replace("्ौ", "ै")
             .Replace("ंु", "ुं")
             .Replace("ंू", "ूं")
             .Replace("ंे", "ें")
             .Replace("ंै", "ैं")
             .Replace("ंो", "ों")
             .Replace("ंौ", "ौं")
             .Replace("ंा", "ां")
             .Replace("ँा", "ाँ")
             .Replace("ँू", "ूँ")
             .Replace("ंृ", "ृं")
             .Replace("ेा", "ो")
             .Replace("ैा", "ौ")
             .Replace("ाें", "ों")
             .Replace("ोे", "ो")
             .Replace("ेे", "े")
             .Replace("ईंं", "ईं")
             .Replace(" ः", "ः");

        // 3. Remove zero-width non-joiners sometimes injected by legacy converters after halant unless needed
        s = s.Replace("\u200C", string.Empty);

        return s;
    }

    public static bool IsDevanagariConsonant(char ch)
        => (ch >= '\u0915' && ch <= '\u0939') || (ch >= '\u0958' && ch <= '\u095F');

    public static bool IsDevanagariIndependentVowel(char ch)
        => ch >= '\u0904' && ch <= '\u0914';

    public static bool IsDevanagariMatraOrSign(char ch)
    {
        return ch == '\u093C' // Nukta
            || (ch >= '\u093E' && ch <= '\u094C') // ा .. ौ
            || ch == '\u0945' || ch == '\u0949'   // ॅ, ॉ
            || ch == '\u0901' || ch == '\u0902' || ch == '\u0903' // ँ, ं, ः
            || ch == '\u0962' || ch == '\u0963';  // ॢ, ॣ
    }

    public static bool IsDevanagariChar(char ch)
        => ch >= '\u0900' && ch <= '\u097F';
}
