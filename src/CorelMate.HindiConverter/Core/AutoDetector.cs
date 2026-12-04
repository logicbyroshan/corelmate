using System;
using System.Collections.Generic;
using System.Linq;

namespace CorelMate.HindiConverter.Core;

public sealed class AutoDetector
{
    private readonly EncodingRegistry _registry;

    public AutoDetector(EncodingRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public DetectionResult Detect(string inputText, string? fontNameHint = null)
    {
        var result = new DetectionResult();
        if (string.IsNullOrWhiteSpace(inputText) && string.IsNullOrWhiteSpace(fontNameHint))
        {
            result.Summary = "No text provided for detection.";
            return result;
        }

        // 1. Check direct font-name match from CorelDRAW object metadata first (highest reliability)
        if (!string.IsNullOrWhiteSpace(fontNameHint))
        {
            var byFont = _registry.FindByFontName(fontNameHint!);
            if (byFont != null)
            {
                // If CorelDRAW font is Latin/English (e.g. Arial) but text actually has Devanagari Unicode, let Unicode rule win
                var hasUnicodeDev = !string.IsNullOrEmpty(inputText) && inputText.Any(UnicodeNormalizer.IsDevanagariChar);
                if (!(byFont.Id == Profiles.EnglishPhoneticProfile.ProfileId && hasUnicodeDev))
                {
                    result.Candidates.Add(new DetectionCandidate(
                        byFont.Id,
                        byFont.DisplayName,
                        0.96,
                        $"Matched CorelDRAW font '{fontNameHint}'"));
                    result.RecommendedProfileId = byFont.Id;
                    result.RecommendedDisplayName = byFont.DisplayName;
                    result.Confidence = 0.96;
                    result.IsAmbiguous = false;
                    result.Summary = $"Detected {byFont.DisplayName} (via '{fontNameHint}').";
                    return result;
                }
            }
        }

        var text = inputText ?? string.Empty;

        // 2. Check Symbol PUA (0xF020..0xF0FF)
        var puaCount = text.Count(c => c >= '\uF020' && c <= '\uF0FF');
        if (puaCount > 0)
        {
            result.Candidates.Add(new DetectionCandidate(
                "abbasi_symbol_pua",
                "Abbasi (Symbol PUA Variant — Unverified)",
                0.85,
                $"Contains {puaCount} Windows Symbol PUA codepoint(s) (U+F020–U+F0FF)"));
            result.RecommendedProfileId = "abbasi_symbol_pua";
            result.RecommendedDisplayName = "Abbasi (Symbol PUA Variant — Unverified)";
            result.Confidence = 0.85;
            result.IsAmbiguous = true;
            result.Summary = "Detected Windows Symbol PUA characters (unverified legacy variant). Please confirm the exact source font.";
            return result;
        }

        // 3. Check Unicode Devanagari (U+0900..U+097F)
        var nonSpace = text.Where(c => !char.IsWhiteSpace(c)).ToList();
        if (nonSpace.Count == 0)
        {
            result.Summary = "Input contains only whitespace.";
            return result;
        }

        var devCount = nonSpace.Count(UnicodeNormalizer.IsDevanagariChar);
        var devRatio = (double)devCount / nonSpace.Count;
        if (devRatio >= 0.25)
        {
            var conf = Math.Min(0.99, 0.80 + devRatio * 0.19);
            var uniProfile = _registry.GetById("unicode_devanagari");
            var name = uniProfile?.DisplayName ?? "Unicode Devanagari";
            result.Candidates.Add(new DetectionCandidate(
                "unicode_devanagari",
                name,
                conf,
                $"{devCount} of {nonSpace.Count} non-space characters are Unicode Devanagari (U+0900–U+097F)"));
            result.RecommendedProfileId = "unicode_devanagari";
            result.RecommendedDisplayName = name;
            result.Confidence = conf;
            result.IsAmbiguous = false;
            result.Summary = $"Detected {name} ({Math.Round(conf * 100)}% confidence).";
            return result;
        }

        // 4. Score legacy profiles using distinctive tokens & character distributions (skip english_phonetic unless selected or matched by font)
        var scored = new List<DetectionCandidate>();
        foreach (var profile in _registry.GetAllProfiles().Where(p => !p.IsUnicode && p.SupportsDecode && p.Id != Profiles.EnglishPhoneticProfile.ProfileId))
        {
            var score = ScoreLegacyProfile(text, profile, out var reason);
            if (score > 0.10)
            {
                scored.Add(new DetectionCandidate(profile.Id, profile.DisplayName, score, reason));
            }
        }

        scored.Sort((a, b) => b.Confidence.CompareTo(a.Confidence));
        foreach (var c in scored.Take(4))
        {
            result.Candidates.Add(c);
        }

        if (result.Candidates.Count == 0)
        {
            result.IsAmbiguous = true;
            result.Summary = "Could not confidently identify a legacy Hindi encoding. Please select the source format manually.";
            return result;
        }

        var top = result.Candidates[0];
        result.RecommendedProfileId = top.ProfileId;
        result.RecommendedDisplayName = top.DisplayName;
        result.Confidence = top.Confidence;

        // Legacy encodings frequently overlap (e.g. Kruti Dev 010, DevLys 010, Abbasi Standard).
        // Mark ambiguous whenever a runner-up is within 12% confidence or top confidence < 75%.
        var runnerUpClose = result.Candidates.Count > 1 && (top.Confidence - result.Candidates[1].Confidence) < 0.12;
        result.IsAmbiguous = runnerUpClose || top.Confidence < 0.75;

        result.Summary = result.IsAmbiguous
            ? $"Multiple legacy encodings are plausible (top: {top.DisplayName} at {Math.Round(top.Confidence * 100)}%). Confirm the exact source font before applying."
            : $"Detected {top.DisplayName} ({Math.Round(top.Confidence * 100)}% confidence).";

        return result;
    }

    private static double ScoreLegacyProfile(string text, EncodingProfile profile, out string reason)
    {
        var sigHits = 0;
        var matchedSigs = new List<string>();
        foreach (var sig in profile.SignatureTokens)
        {
            if (text.Contains(sig))
            {
                sigHits++;
                if (matchedSigs.Count < 4) matchedSigs.Add(sig);
            }
        }

        // Chanakya has very distinctive high-bit CP1252 consonants (·, ¹, », Ì, Î, Ù, Â, Õ, ×, Ø, Ú, Ü, ß, æ, ç, è)
        // Shree Dev 0714 has distinctive H$, Am, Amo, {H, ©, §, ~, ^, _
        // Shree Lipi Classic has distinctive Am{, E{, ·, [, ], ©, §
        // Kruti Dev 010 / DevLys 010 / Abbasi Standard share d, k, f, h, q, w, s, S, A, vk, vks, esa, dh, dk
        var nonSpace = text.Count(c => !char.IsWhiteSpace(c));
        var knownHits = profile.KnownEncodedCharacters.Count > 0
            ? text.Count(c => !char.IsWhiteSpace(c) && profile.KnownEncodedCharacters.Contains(c))
            : 0;
        var coverage = nonSpace > 0 ? (double)knownHits / nonSpace : 0.0;

        // Profile-specific strong discriminators
        double bonus = 0;
        if (profile.Id == "chanakya")
        {
            var highCons = text.Count(c => "·¹»ÌÎÙÂÕ×ØÚÜßæçèéêðñôõ¥".IndexOf(c) >= 0);
            if (highCons >= 2) bonus += Math.Min(0.45, highCons * 0.09);
            else bonus -= 0.25;
        }
        else if (profile.Id == "shreedev_0714")
        {
            var shreeHits = CountOccurrences(text, "Am") + CountOccurrences(text, "H$") + CountOccurrences(text, "©") + CountOccurrences(text, "§") + CountOccurrences(text, "{");
            if (shreeHits >= 1) bonus += Math.Min(0.35, shreeHits * 0.12);
        }
        else if (profile.Id == "shreelipi_classic")
        {
            var slHits = CountOccurrences(text, "Am{") + CountOccurrences(text, "E{") + CountOccurrences(text, "·") + CountOccurrences(text, "©") + CountOccurrences(text, "§");
            if (slHits >= 1) bonus += Math.Min(0.32, slHits * 0.12);
        }
        else if (profile.Id == "krutidev_010")
        {
            // Kruti Dev 010 specific alt-codes (0x82..0x9F, 0xF6, 0xF9) distinguish it from Abbasi
            var kdAlt = text.Count(c => "‚ƒ„…†‡ˆ‰Š‹Œ–—˜™".IndexOf(c) >= 0);
            if (kdAlt > 0) bonus += 0.20;
            bonus += 0.04; // Slight baseline tie-breaker as canonical Remington reference
        }
        else if (profile.Id == "devlys_010")
        {
            bonus += 0.02; // Shares exact 190-codepoint table with Kruti Dev 010 -> intentionally triggers ambiguity flag
        }
        else if (profile.Id == "abbasi_standard")
        {
            // Shares ASCII with Kruti Dev but lacks 0x82..0x9F
            var kdAlt = text.Count(c => "‚ƒ„…†‡ˆ‰Š‹Œ–—˜™".IndexOf(c) >= 0);
            if (kdAlt > 0) bonus -= 0.30;
        }
        else if (profile.Id == "abbasi_akshar")
        {
            var kdAlt = text.Count(c => "‚ƒ„…†‡ˆ‰Š‹Œ–—˜™".IndexOf(c) >= 0);
            if (kdAlt > 0) bonus -= 0.35;
        }

        var rawScore = Math.Min(0.50, sigHits * 0.11) + (coverage * 0.25) + bonus;
        var clamped = Math.Max(0.0, Math.Min(0.95, rawScore));

        reason = matchedSigs.Count > 0
            ? $"Matched signature tokens: {string.Join(", ", matchedSigs)}"
            : $"Character set coverage: {Math.Round(coverage * 100)}%";
        return clamped;
    }

    private static int CountOccurrences(string text, string token)
    {
        var count = 0;
        var idx = 0;
        while ((idx = text.IndexOf(token, idx, StringComparison.Ordinal)) >= 0)
        {
            count++;
            idx += token.Length;
        }
        return count;
    }
}
