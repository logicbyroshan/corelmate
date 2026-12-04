using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CorelMate.Core;

public sealed class GoogleFontFileRef
{
    public string FileName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

/// <summary>
/// Dependency-free parser for Google Fonts public keyless JSON and CSS responses.
/// </summary>
public static class GoogleFontsCatalogParser
{
    private static readonly Regex FileRefObjectRegex = new Regex(
        "\\{(?:[^{}]|\\{[^{}]*\\})*?\"filename\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"(?:[^{}]|\\{[^{}]*\\})*?\"url\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"(?:[^{}]|\\{[^{}]*\\})*?\\}|\\{(?:[^{}]|\\{[^{}]*\\})*?\"url\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"(?:[^{}]|\\{[^{}]*\\})*?\"filename\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"(?:[^{}]|\\{[^{}]*\\})*?\\}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly Regex Css2UrlRegex = new Regex(
        "url\\((https://fonts\\.gstatic\\.com/[^)\\s'\"]+\\.(?:ttf|otf))\\)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex MetadataFamilyRegex = new Regex(
        "\"family\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string StripXssiPrefix(string rawText)
    {
        if (string.IsNullOrEmpty(rawText)) return string.Empty;
        var trimmed = rawText.TrimStart();
        if (trimmed.StartsWith(")]}'", StringComparison.Ordinal))
        {
            return trimmed.Substring(4).TrimStart('\r', '\n', ' ');
        }
        return rawText;
    }

    public static List<GoogleFontFileRef> ParseDownloadListJson(string rawResponse)
    {
        var list = new List<GoogleFontFileRef>();
        if (string.IsNullOrWhiteSpace(rawResponse)) return list;

        var json = StripXssiPrefix(rawResponse);
        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match m in FileRefObjectRegex.Matches(json))
        {
            var fileName = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[4].Value;
            var url = m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value;

            fileName = UnescapeJson(fileName);
            url = UnescapeJson(url);

            if (!IsSupportedFontUrl(url)) continue;
            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = ExtractFileNameFromUrl(url);
            }

            // Skip variable axes / ZIP / readme entries unless TTF/OTF font binary
            if (!IsSupportedFontFileName(fileName) && !IsSupportedFontFileName(ExtractFileNameFromUrl(url)))
            {
                continue;
            }

            if (seenUrls.Add(url))
            {
                list.Add(new GoogleFontFileRef
                {
                    FileName = NormalizeFontFileName(fileName, url),
                    Url = url
                });
            }
        }

        return list;
    }

    public static List<GoogleFontFileRef> ParseCss2FontFaceUrls(string cssText, string familyName)
    {
        var list = new List<GoogleFontFileRef>();
        if (string.IsNullOrWhiteSpace(cssText)) return list;

        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var safeStem = Regex.Replace(familyName ?? "GoogleFont", "[^A-Za-z0-9._-]+", "_").Trim('_');
        if (string.IsNullOrEmpty(safeStem)) safeStem = "GoogleFont";

        var idx = 0;
        foreach (Match m in Css2UrlRegex.Matches(cssText))
        {
            var url = m.Groups[1].Value;
            if (!IsSupportedFontUrl(url) || !seenUrls.Add(url)) continue;

            idx++;
            var ext = url.EndsWith(".otf", StringComparison.OrdinalIgnoreCase) ? ".otf" : ".ttf";
            list.Add(new GoogleFontFileRef
            {
                FileName = $"{safeStem}_{idx}{ext}",
                Url = url
            });
        }

        return list;
    }

    public static HashSet<string> ParseMetadataCatalogFamilies(string rawResponse)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(rawResponse)) return set;

        var json = StripXssiPrefix(rawResponse);
        foreach (Match m in MetadataFamilyRegex.Matches(json))
        {
            var fam = UnescapeJson(m.Groups[1].Value).Trim();
            if (!string.IsNullOrEmpty(fam))
            {
                set.Add(fam);
            }
        }

        return set;
    }

    public static bool IsSupportedFontUrl(string url)
        => !string.IsNullOrWhiteSpace(url) &&
           url.StartsWith("https://fonts.gstatic.com/", StringComparison.OrdinalIgnoreCase);

    private static bool IsSupportedFontFileName(string fileName)
        => !string.IsNullOrWhiteSpace(fileName) &&
           (fileName.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".otf", StringComparison.OrdinalIgnoreCase));

    private static string NormalizeFontFileName(string rawName, string url)
    {
        var baseName = PathSanitize(System.IO.Path.GetFileName(rawName));
        if (!IsSupportedFontFileName(baseName))
        {
            baseName = PathSanitize(ExtractFileNameFromUrl(url));
        }
        return baseName;
    }

    private static string ExtractFileNameFromUrl(string url)
    {
        var clean = url.Split('?')[0];
        var slash = clean.LastIndexOf('/');
        return slash >= 0 && slash < clean.Length - 1 ? clean.Substring(slash + 1) : "font.ttf";
    }

    private static string PathSanitize(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "font.ttf";
        return Regex.Replace(name, "[<>:\"/\\\\|?*]+", "_");
    }

    private static string UnescapeJson(string s)
        => string.IsNullOrEmpty(s)
            ? string.Empty
            : s.Replace("\\\"", "\"").Replace("\\\\", "\\").Replace("\\/", "/");
}
