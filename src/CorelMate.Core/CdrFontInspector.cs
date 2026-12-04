using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace CorelMate.Core;

public sealed class CdrFontInspectResult
{
    public bool FileExists { get; set; }
    public bool IsZipContainer { get; set; }
    public List<string> FontsUsed { get; } = new List<string>();
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Pure helper to inspect closed .cdr ZIP archives for font references and
/// normalize CorelDRAW font names into Google Fonts family candidates.
/// </summary>
public static class CdrFontInspector
{
    private static readonly Regex CdssFontPropertyRegex = new Regex(
        "\"font\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly string[] StyleSuffixTokens =
    {
        "UltraLight", "Ultra Light",
        "ExtraLight", "Extra Light",
        "ExtraBold", "Extra Bold",
        "UltraBold", "Ultra Bold",
        "SemiBold", "Semi Bold",
        "DemiBold", "Demi Bold",
        "Condensed", "Expanded", "Extended", "Narrow",
        "Regular", "Normal", "Medium", "Light", "Thin", "Hairline",
        "Black", "Heavy", "Book", "Roman",
        "Italic", "Oblique", "Bold",
        "Std", "Pro", "MT", "PS", "LT"
    };

    public static CdrFontInspectResult InspectCdrFile(string cdrPath)
    {
        var result = new CdrFontInspectResult();
        if (string.IsNullOrWhiteSpace(cdrPath) || !File.Exists(cdrPath))
        {
            result.Message = "File not found.";
            return result;
        }

        result.FileExists = true;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using (var zip = ZipFile.OpenRead(cdrPath))
            {
                result.IsZipContainer = true;

                var metadataEntry = zip.GetEntry("META-INF/metadata.xml");
                if (metadataEntry != null)
                {
                    using (var reader = new StreamReader(metadataEntry.Open(), Encoding.UTF8, true))
                    {
                        foreach (var font in ExtractFontsFromMetadataXml(reader.ReadToEnd()))
                        {
                            AddDistinctFont(font, result.FontsUsed, seen);
                        }
                    }
                }

                var cdssEntry = zip.GetEntry("styles/document.cdss");
                if (cdssEntry != null)
                {
                    using (var reader = new StreamReader(cdssEntry.Open(), Encoding.UTF8, true))
                    {
                        foreach (var font in ExtractFontsFromDocumentCdss(reader.ReadToEnd()))
                        {
                            AddDistinctFont(font, result.FontsUsed, seen);
                        }
                    }
                }
            }

            result.Message = result.FontsUsed.Count == 0
                ? "No external font references detected inside .cdr metadata."
                : $"Found {result.FontsUsed.Count} font reference(s) before opening.";
            return result;
        }
        catch (InvalidDataException)
        {
            result.IsZipContainer = false;
            result.Message = "Legacy binary .cdr format (pre-X4); fonts can still be scanned or curved after open.";
            return result;
        }
        catch (Exception ex)
        {
            result.Message = $"Pre-open inspect failed: {ex.Message}";
            return result;
        }
    }

    public static List<string> ExtractFontsFromMetadataXml(string xmlContent)
    {
        var fonts = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            return fonts;
        }

        try
        {
            var doc = new XmlDocument { XmlResolver = null };
            doc.LoadXml(xmlContent);

            var liNodes = doc.SelectNodes("//*[local-name()='FontsUsed']//*[local-name()='li']");
            if (liNodes != null)
            {
                foreach (XmlNode node in liNodes)
                {
                    AddDistinctFont(node.InnerText, fonts, seen);
                }
            }
        }
        catch
        {
        }

        return fonts;
    }

    public static List<string> ExtractFontsFromDocumentCdss(string jsonContent)
    {
        var fonts = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(jsonContent))
        {
            return fonts;
        }

        var matches = CdssFontPropertyRegex.Matches(jsonContent);
        foreach (Match m in matches)
        {
            if (m.Groups.Count < 2) continue;
            var raw = UnescapeBasicJsonString(m.Groups[1].Value);
            AddDistinctFont(raw, fonts, seen);
        }

        return fonts;
    }

    /// <summary>
    /// Generates ordered Google Font family search candidates from a raw CorelDRAW font name
    /// (for example "Poppins-SemiBoldItalic" -> "Poppins-SemiBoldItalic", "Poppins SemiBold", "Poppins").
    /// </summary>
    public static List<string> BuildGoogleFontQueryCandidates(string rawFontName)
    {
        var candidates = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cleaned = CleanFontName(rawFontName);
        if (string.IsNullOrEmpty(cleaned))
        {
            return candidates;
        }

        AddDistinctFont(cleaned, candidates, seen);

        var normalizedSeparators = Regex.Replace(cleaned, "[_-]+", " ").Trim();
        AddDistinctFont(normalizedSeparators, candidates, seen);

        // Iteratively peel weight/style suffixes from the right.
        var current = normalizedSeparators;
        for (var pass = 0; pass < 4; pass++)
        {
            var next = StripSingleTrailingStyleToken(current);
            if (string.IsNullOrEmpty(next) || string.Equals(next, current, StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            AddDistinctFont(next, candidates, seen);
            current = next;
        }

        // Split CamelCase tokens when font names arrive compacted (e.g. "OpenSans" -> "Open Sans").
        var snapshotCount = candidates.Count;
        for (var i = 0; i < snapshotCount; i++)
        {
            var item = candidates[i];
            if (item.IndexOf(' ') < 0)
            {
                var spaced = Regex.Replace(item, "([a-z0-9])([A-Z])", "$1 $2").Trim();
                AddDistinctFont(spaced, candidates, seen);
            }
        }

        return candidates;
    }

    private static string StripSingleTrailingStyleToken(string value)
    {
        var trimmed = Regex.Replace(value, "\\s+", " ").Trim();
        foreach (var token in StyleSuffixTokens)
        {
            if (trimmed.Length > token.Length + 1 &&
                trimmed.EndsWith(token, StringComparison.OrdinalIgnoreCase))
            {
                var prefix = trimmed.Substring(0, trimmed.Length - token.Length);
                var boundaryChar = prefix[prefix.Length - 1];
                var firstTokenChar = trimmed[trimmed.Length - token.Length];
                var isDelimiterBoundary = boundaryChar == ' ' || boundaryChar == '-' || boundaryChar == '_';
                var isCamelCaseBoundary = char.IsLower(boundaryChar) && char.IsUpper(firstTokenChar);
                if (isDelimiterBoundary || isCamelCaseBoundary)
                {
                    return prefix.TrimEnd(' ', '-', '_');
                }
            }
        }

        return trimmed;
    }

    private static string CleanFontName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var trimmed = value!.Trim();
        // Strip leading '@' sometimes emitted by vertical Asian fonts in Corel metadata.
        while (trimmed.StartsWith("@", StringComparison.Ordinal))
        {
            trimmed = trimmed.Substring(1).Trim();
        }
        return Regex.Replace(trimmed, "\\s+", " ");
    }

    private static string UnescapeBasicJsonString(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        return raw
            .Replace("\\\"", "\"")
            .Replace("\\\\", "\\")
            .Replace("\\/", "/");
    }

    private static void AddDistinctFont(string? fontName, List<string> target, HashSet<string> seen)
    {
        var clean = CleanFontName(fontName);
        if (string.IsNullOrWhiteSpace(clean)) return;
        if (seen.Add(clean))
        {
            target.Add(clean);
        }
    }
}
