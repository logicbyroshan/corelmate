using System;
using System.Text;

namespace CorelMate.HindiConverter.Core;

/// <summary>
/// Handles Devanagari visual-to-logical (decode) and logical-to-visual (encode) reordering:
/// 1. Short-i matra (ि, U+093F): appears visually BEFORE a consonant/conjunct cluster in legacy fonts,
///    but logically AFTER the cluster in Unicode Devanagari.
/// 2. Reph (र् + consonant cluster): appears logically BEFORE the consonant in Unicode,
///    but visually AFTER the consonant + following matras in legacy fonts.
/// </summary>
public static class MatraReordering
{
    public const string InternalShortIMarker = "\uE001";
    public const string InternalShortIAnusvaraMarker = "\uE002";
    public const string InternalRephMarker = "\uE003";

    private const char Halant = '\u094D';
    private const char Nukta = '\u093C';

    /// <summary>
    /// Converts visual pre-base short-i markers and post-cluster reph markers into canonical logical Unicode order.
    /// </summary>
    public static string ReorderVisualToLogical(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var s = text;

        // 1. Move visual pre-base short-i (+ optional anusvara) to right after the consonant/conjunct cluster
        s = MovePreBaseShortIToLogical(s, InternalShortIMarker[0], "ि");
        s = MovePreBaseShortIToLogical(s, InternalShortIAnusvaraMarker[0], "िं");

        // 2. Fix any 'ि्C' or 'िं्C' artifacts across conjunct boundaries
        s = FixShortIBeforeHalant(s, "ि");
        s = FixShortIBeforeHalant(s, "िं");

        // 3. Move visual post-cluster Reph marker to logical 'र्' before the consonant/conjunct base
        s = MovePostClusterRephToLogical(s, InternalRephMarker[0]);

        return s;
    }

    /// <summary>
    /// Converts logical Unicode short-i (ि) and Reph (र्) into visual legacy marker positions
    /// prior to final destination table encoding.
    /// </summary>
    public static string ReorderLogicalToVisual(string unicodeText, ReorderingConfig config)
    {
        if (string.IsNullOrEmpty(unicodeText))
        {
            return string.Empty;
        }

        var s = unicodeText;

        if (config.UsesPreBaseShortI)
        {
            s = MoveLogicalShortIToPreBase(s, InternalShortIMarker[0]);
        }

        if (config.UsesPostClusterReph)
        {
            s = MoveLogicalRephToPostCluster(s, InternalRephMarker[0]);
        }

        return s;
    }

    private static string MovePreBaseShortIToLogical(string input, char marker, string logicalReplacement)
    {
        var sb = new StringBuilder(input.Length + 8);
        var i = 0;
        while (i < input.Length)
        {
            if (input[i] != marker)
            {
                sb.Append(input[i]);
                i++;
                continue;
            }

            // Look ahead over a full consonant cluster: (C [Nukta] Halant)* C [Nukta]
            var clusterStart = i + 1;
            if (clusterStart >= input.Length)
            {
                // Orphaned marker at end of text -> emit logical matra (ValidationEngine will flag it)
                sb.Append(logicalReplacement);
                i++;
                continue;
            }

            var pos = clusterStart;
            // If immediately preceded by a standalone reph marker before the cluster, skip past it
            var hasLeadingReph = false;
            if (pos + 1 < input.Length && input[pos] == 'र' && input[pos + 1] == Halant)
            {
                hasLeadingReph = true;
                pos += 2;
            }

            var clusterEnd = ScanConsonantClusterEnd(input, pos);
            if (clusterEnd > pos)
            {
                if (hasLeadingReph)
                {
                    sb.Append("र्");
                }

                sb.Append(input, pos, clusterEnd - pos);
                sb.Append(logicalReplacement);
                i = clusterEnd;
            }
            else
            {
                // Non-consonant after marker -> place after next single char if Devanagari, else keep
                var nextChar = input[clusterStart];
                if (UnicodeNormalizer.IsDevanagariChar(nextChar))
                {
                    sb.Append(nextChar);
                    sb.Append(logicalReplacement);
                    i = clusterStart + 1;
                }
                else
                {
                    sb.Append(logicalReplacement);
                    i++;
                }
            }
        }

        return sb.ToString();
    }

    private static string FixShortIBeforeHalant(string input, string matra)
    {
        var pattern = matra + Halant;
        var idx = input.IndexOf(pattern, StringComparison.Ordinal);
        var guard = 0;
        while (idx != -1 && guard < input.Length * 2)
        {
            guard++;
            var nextConsPos = idx + pattern.Length;
            if (nextConsPos >= input.Length)
            {
                break;
            }

            var end = ScanConsonantClusterEnd(input, nextConsPos);
            if (end <= nextConsPos)
            {
                end = nextConsPos + 1;
            }

            var moved = input.Substring(nextConsPos, end - nextConsPos);
            input = input.Substring(0, idx) + Halant + moved + matra + input.Substring(end);
            idx = input.IndexOf(pattern, idx + 1, StringComparison.Ordinal);
        }

        return input;
    }

    private static string MovePostClusterRephToLogical(string input, char rephMarker)
    {
        var sb = new StringBuilder(input);
        var idx = IndexOfChar(sb, rephMarker, 0);
        var guard = 0;

        while (idx >= 0 && guard < input.Length * 2)
        {
            guard++;
            if (idx == 0)
            {
                sb.Remove(0, 1);
                sb.Insert(0, "र्");
                idx = IndexOfChar(sb, rephMarker, 2);
                continue;
            }

            // Walk backward past matras, signs, and nukta
            var pos = idx - 1;
            while (pos >= 0 && IsBackwardSkippableForReph(sb[pos]))
            {
                pos--;
            }

            // Now pos should point to the main consonant (or independent vowel like ई -> इ + reph)
            if (pos >= 0 && (UnicodeNormalizer.IsDevanagariConsonant(sb[pos]) || UnicodeNormalizer.IsDevanagariIndependentVowel(sb[pos])))
            {
                // Walk further back over any preceding half-consonants (C [Nukta] Halant)
                while (pos >= 2 && sb[pos - 1] == Halant)
                {
                    var prev = pos - 2;
                    if (prev >= 1 && sb[prev] == Nukta && UnicodeNormalizer.IsDevanagariConsonant(sb[prev - 1]))
                    {
                        pos = prev - 1;
                    }
                    else if (UnicodeNormalizer.IsDevanagariConsonant(sb[prev]))
                    {
                        pos = prev;
                    }
                    else
                    {
                        break;
                    }
                }

                sb.Remove(idx, 1);
                sb.Insert(pos, "र्");
                idx = IndexOfChar(sb, rephMarker, idx + 1);
            }
            else
            {
                sb.Remove(idx, 1);
                sb.Insert(idx, "र्");
                idx = IndexOfChar(sb, rephMarker, idx + 2);
            }
        }

        return sb.ToString();
    }

    private static string MoveLogicalShortIToPreBase(string input, char marker)
    {
        var sb = new StringBuilder(input);
        var idx = IndexOfChar(sb, 'ि', 0);
        var guard = 0;

        while (idx >= 0 && guard < input.Length * 2)
        {
            guard++;
            if (idx == 0)
            {
                sb[0] = marker;
                idx = IndexOfChar(sb, 'ि', 1);
                continue;
            }

            var pos = idx - 1;
            if (pos >= 1 && sb[pos] == Nukta && UnicodeNormalizer.IsDevanagariConsonant(sb[pos - 1]))
            {
                pos--;
            }

            if (UnicodeNormalizer.IsDevanagariConsonant(sb[pos]))
            {
                // Walk back over half-consonants in conjunct, stopping before Reph ('र्')
                while (pos >= 2 && sb[pos - 1] == Halant)
                {
                    var prev = pos - 2;
                    // Do NOT cross over Reph ('र्') because in legacy fonts Reph sits on the base, not before 'f'
                    if (sb[prev] == 'र' && (prev == 0 || sb[prev - 1] != Halant))
                    {
                        break;
                    }

                    if (prev >= 1 && sb[prev] == Nukta && UnicodeNormalizer.IsDevanagariConsonant(sb[prev - 1]))
                    {
                        pos = prev - 1;
                    }
                    else if (UnicodeNormalizer.IsDevanagariConsonant(sb[prev]))
                    {
                        pos = prev;
                    }
                    else
                    {
                        break;
                    }
                }

                sb.Remove(idx, 1);
                sb.Insert(pos, marker);
                idx = IndexOfChar(sb, 'ि', idx + 1);
            }
            else
            {
                sb[idx] = marker;
                idx = IndexOfChar(sb, 'ि', idx + 1);
            }
        }

        return sb.ToString();
    }

    private static string MoveLogicalRephToPostCluster(string input, char rephMarker)
    {
        var sb = new StringBuilder(input);
        var i = 0;
        var guard = 0;

        while (i + 2 < sb.Length && guard < input.Length * 2)
        {
            guard++;
            if (sb[i] == 'र' && sb[i + 1] == Halant)
            {
                // Only treat as Reph if NOT preceded by Halant (otherwise it's Rakar like प्र + ् + ... or त्र्)
                // and followed by a consonant (not ZWNJ/ZWJ/space)
                var precededByHalant = i > 0 && sb[i - 1] == Halant;
                var nextChar = sb[i + 2];
                if (!precededByHalant && (UnicodeNormalizer.IsDevanagariConsonant(nextChar) || nextChar == InternalShortIMarker[0]))
                {
                    var pos = i + 2;
                    if (sb[pos] == InternalShortIMarker[0])
                    {
                        pos++;
                    }

                    // Scan consonant cluster forward
                    var end = ScanConsonantClusterEnd(sb.ToString(), pos);
                    if (end > pos)
                    {
                        // Also advance over trailing matras/signs (ा, ी, ु, ू, ृ, े, ै, ो, ौ, ॉ, ॅ, ं, ँ, ः)
                        while (end < sb.Length && IsForwardMatraForReph(sb[end]))
                        {
                            end++;
                        }

                        // Remove 'र्' at i, insert rephMarker at end - 2
                        sb.Remove(i, 2);
                        sb.Insert(end - 2, rephMarker);
                        i = end - 1;
                        continue;
                    }
                }
            }

            i++;
        }

        return sb.ToString();
    }

    private static int ScanConsonantClusterEnd(string text, int start)
    {
        var pos = start;
        if (pos >= text.Length || !UnicodeNormalizer.IsDevanagariConsonant(text[pos]))
        {
            return start;
        }

        pos++;
        if (pos < text.Length && text[pos] == Nukta)
        {
            pos++;
        }

        while (pos + 1 < text.Length && text[pos] == Halant && UnicodeNormalizer.IsDevanagariConsonant(text[pos + 1]))
        {
            pos += 2;
            if (pos < text.Length && text[pos] == Nukta)
            {
                pos++;
            }
        }

        return pos;
    }

    private static bool IsBackwardSkippableForReph(char ch)
    {
        return UnicodeNormalizer.IsDevanagariMatraOrSign(ch)
            || ch == InternalShortIMarker[0]
            || ch == InternalShortIAnusvaraMarker[0];
    }

    private static bool IsForwardMatraForReph(char ch)
    {
        return (ch >= '\u093E' && ch <= '\u094C')
            || ch == '\u0945' || ch == '\u0949'
            || ch == '\u0901' || ch == '\u0902' || ch == '\u0903';
    }

    private static int IndexOfChar(StringBuilder sb, char target, int startIndex)
    {
        for (var i = Math.Max(0, startIndex); i < sb.Length; i++)
        {
            if (sb[i] == target)
            {
                return i;
            }
        }

        return -1;
    }
}
