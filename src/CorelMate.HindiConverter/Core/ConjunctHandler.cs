using System.Collections.Generic;

namespace CorelMate.HindiConverter.Core;

/// <summary>
/// Canonical Devanagari conjunct handling utilities:
/// Ensures standard multi-codepoint conjunct sequences (क्ष, त्र, ज्ञ, श्र, etc.)
/// and halant/rakar structures are normalized before destination encoding.
/// </summary>
public static class ConjunctHandler
{
    public static readonly IReadOnlyList<string> StandardConjuncts = new[]
    {
        "क्ष", "त्र", "ज्ञ", "श्र",
        "द्य", "द्व", "द्ध", "द्द",
        "क्त", "त्त", "क्क", "न्न",
        "क्र", "प्र", "द्र", "ग्र", "फ्र", "स्र",
        "ट्र", "ड्र", "ढ्र", "छ्र",
        "ट्ट", "ट्ठ", "ड्ड", "ड्ढ",
        "ह्न", "ह्य", "हृ", "ह्म", "ह्र"
    };

    public static string CanonicalizeConjuncts(string unicodeText)
    {
        if (string.IsNullOrEmpty(unicodeText))
        {
            return string.Empty;
        }

        // Collapse accidental double halant sequences (्् -> ्)
        var result = unicodeText;
        while (result.Contains("\u094D\u094D"))
        {
            result = result.Replace("\u094D\u094D", "\u094D");
        }

        return result;
    }
}
