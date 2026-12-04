using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CorelMate.HindiConverter.Core;

public sealed class MappingPassResult
{
    public string Output { get; set; } = string.Empty;
    public int MappedTokenCount { get; set; }
    public int AmbiguousCount { get; set; }
    public List<string> UnmappedTokens { get; } = new();
}

/// <summary>
/// Single-pass longest-match character/token mapper with loss tracking.
/// Because matched outputs are appended to a separate buffer rather than mutating the
/// source string in place, already-converted characters are never corrupted by later rules.
/// </summary>
public static class CharacterMapper
{
    public static MappingPassResult ApplySinglePass(
        string input,
        IReadOnlyList<MappingRule> rules,
        HashSet<char>? unsupportedChars,
        bool flagUnmappedDevanagari,
        bool flagUnmappedHighLegacy)
    {
        var result = new MappingPassResult();
        if (string.IsNullOrEmpty(input))
        {
            result.Output = string.Empty;
            return result;
        }

        // Index rules by first character, sorted descending by source length for greedy longest-match
        var buckets = new Dictionary<char, List<MappingRule>>();
        foreach (var rule in rules)
        {
            if (string.IsNullOrEmpty(rule.Source))
            {
                continue;
            }

            var first = rule.Source[0];
            if (!buckets.TryGetValue(first, out var list))
            {
                list = new List<MappingRule>();
                buckets[first] = list;
            }

            list.Add(rule);
        }

        foreach (var kvp in buckets)
        {
            kvp.Value.Sort((a, b) => b.Source.Length.CompareTo(a.Source.Length));
        }

        var sb = new StringBuilder(input.Length + 16);
        var i = 0;
        while (i < input.Length)
        {
            var ch = input[i];
            MappingRule? matched = null;

            if (buckets.TryGetValue(ch, out var candidates))
            {
                for (var c = 0; c < candidates.Count; c++)
                {
                    var candidate = candidates[c];
                    if (i + candidate.Source.Length <= input.Length &&
                        string.CompareOrdinal(input, i, candidate.Source, 0, candidate.Source.Length) == 0)
                    {
                        matched = candidate;
                        break;
                    }
                }
            }

            if (matched != null)
            {
                sb.Append(matched.Target);
                result.MappedTokenCount++;
                if (matched.IsAmbiguous)
                {
                    result.AmbiguousCount++;
                }

                i += matched.Source.Length;
                continue;
            }

            // Preserve unmatched character verbatim (never silently discard)
            sb.Append(ch);

            var isUnsupported = unsupportedChars != null && unsupportedChars.Contains(ch);
            var isPrivateUseSymbol = ch >= '\uF020' && ch <= '\uF0FF';
            var isUnmappedDev = flagUnmappedDevanagari && UnicodeNormalizer.IsDevanagariChar(ch);
            var isUnmappedLegacyHigh = flagUnmappedHighLegacy && ch > 0x7E && !UnicodeNormalizer.IsDevanagariChar(ch) && !IsInternalMarker(ch);

            if (isUnsupported || isPrivateUseSymbol || isUnmappedDev || isUnmappedLegacyHigh)
            {
                var tokenDesc = $"'{ch}' (U+{(int)ch:X4})";
                if (!result.UnmappedTokens.Contains(tokenDesc))
                {
                    result.UnmappedTokens.Add(tokenDesc);
                }
            }

            i++;
        }

        result.Output = sb.ToString();
        return result;
    }

    private static bool IsInternalMarker(char ch)
        => ch == MatraReordering.InternalShortIMarker[0]
        || ch == MatraReordering.InternalShortIAnusvaraMarker[0]
        || ch == MatraReordering.InternalRephMarker[0];
}
