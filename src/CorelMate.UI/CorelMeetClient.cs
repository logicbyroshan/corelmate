using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CorelMate.Core;
using CorelMate.HindiConverter.Core;
using CorelMate.HindiConverter.Profiles;

namespace CorelMate.UI;

internal sealed class CorelMeetInspectResult
{
    public bool Ok { get; set; }
    public List<string> Headers { get; } = new();
    public List<string> Kinds { get; } = new();
    public List<List<string>> Rows { get; } = new();
    public int RowCount { get; set; }
    public string Error { get; set; } = string.Empty;
}

internal sealed class CorelMeetMergeRequest
{
    public string TemplateJsonPath { get; set; } = string.Empty;
    public string BackgroundCdrPath { get; set; } = string.Empty;
    public int SourcePageIndex { get; set; } = 1;
    public string DataPath { get; set; } = string.Empty;
    public List<string> InlineHeaders { get; set; } = new();
    public List<List<string>> InlineRows { get; set; } = new();
    public Dictionary<string, string> FieldColumnOverrides { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string PhotosDir { get; set; } = string.Empty;
    public string PhotoScale { get; set; } = "fill";
    public int PhotoAnchor { get; set; } = 4;
    public int TargetCdrVersion { get; set; } = 27;
    public bool EmptyBackground { get; set; }
    public string TextAlignOverride { get; set; } = string.Empty;
    public string OutputCdrPath { get; set; } = string.Empty;
}

internal sealed class CorelMeetMergeResult
{
    public bool Ok { get; set; }
    public string OutputCdrPath { get; set; } = string.Empty;
    public int PagesCreated { get; set; }
    public int RecordsMerged { get; set; }
    public int TargetCdrVersion { get; set; }
    public List<string> Warnings { get; } = new();
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Localhost HTTP+JSON client and background daemon manager for CorelMeet (corelmeet.exe).
/// </summary>
internal static class CorelMeetClient
{
    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        c.DefaultRequestHeaders.ExpectContinue = false;
        return c;
    }

    private static readonly Regex UrlRegex = new("\"url\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.Compiled);
    private static readonly Regex PidRegex = new("\"pid\"\\s*:\\s*(\\d+)", RegexOptions.Compiled);
    private static Regex IntFieldRegexFactory(string field) => new($"\"{field}\"\\s*:\\s*(\\d+)");

    public static string GetServerJsonPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CorelMeet",
        "server.json");

    public static string? FindExecutablePath()
    {
        var candidates = new List<string>();
        try
        {
            var asmDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (!string.IsNullOrWhiteSpace(asmDir))
            {
                candidates.Add(Path.Combine(asmDir, "corelmeet.exe"));
            }
        }
        catch
        {
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        candidates.Add(Path.Combine(localAppData, "CorelMeet", "corelmeet.exe"));
        candidates.Add(Path.Combine(localAppData, "CorelMate", "corelmeet.exe"));

        // Walk up from assembly directory for workspace dev builds (CorelMeet\target\release\corelmeet.exe)
        try
        {
            var probe = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            for (var i = 0; i < 6 && !string.IsNullOrWhiteSpace(probe); i++)
            {
                var parent = Directory.GetParent(probe)?.FullName;
                if (string.IsNullOrWhiteSpace(parent)) break;
                candidates.Add(Path.Combine(parent, "CorelMeet", "target", "release", "corelmeet.exe"));
                candidates.Add(Path.Combine(parent, "CorelMeet", "target", "debug", "corelmeet.exe"));
                probe = parent;
            }
        }
        catch
        {
        }

        foreach (var path in candidates)
        {
            if (File.Exists(path)) return path;
        }
        return null;
    }

    public static bool TryGetRunningUrl(out string url, out int pid)
    {
        url = string.Empty;
        pid = 0;
        var statePath = GetServerJsonPath();
        if (!File.Exists(statePath)) return false;

        try
        {
            var raw = File.ReadAllText(statePath, Encoding.UTF8);
            var urlM = UrlRegex.Match(raw);
            if (!urlM.Success) return false;
            url = urlM.Groups[1].Value.TrimEnd('/');
            var pidM = PidRegex.Match(raw);
            if (pidM.Success) int.TryParse(pidM.Groups[1].Value, out pid);

            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(900));
            var resp = Http.GetAsync($"{url}/health", cts.Token).GetAwaiter().GetResult();
            if (!resp.IsSuccessStatusCode) return false;
            var body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return body.IndexOf("\"ok\":true", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        catch
        {
            return false;
        }
    }

    public static async Task<(bool Ok, string Url, string Message)> EnsureRunningAsync(CancellationToken ct = default)
    {
        if (TryGetRunningUrl(out var runningUrl, out var pid))
        {
            return (true, runningUrl, $"CorelMeet running (PID {pid})");
        }

        var exe = FindExecutablePath();
        if (string.IsNullOrWhiteSpace(exe))
        {
            return (false, string.Empty, "corelmeet.exe not found. Reinstall CorelMate or build CorelMeet.");
        }

        try
        {
            var psi = new ProcessStartInfo(exe, "serve")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? Environment.CurrentDirectory
            };
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            return (false, string.Empty, $"Failed to start CorelMeet background service: {ex.Message}");
        }

        for (var i = 0; i < 30; i++)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Delay(150, ct);
            if (TryGetRunningUrl(out runningUrl, out pid))
            {
                return (true, runningUrl, $"CorelMeet connected (PID {pid})");
            }
        }

        return (false, string.Empty, "CorelMeet background service timed out waiting for /health.");
    }

    public static async Task<CorelMeetInspectResult> InspectDataAsync(
        string dataPath,
        bool includeRows = false,
        CancellationToken ct = default)
    {
        var ensured = await EnsureRunningAsync(ct);
        if (!ensured.Ok)
        {
            return new CorelMeetInspectResult { Ok = false, Error = ensured.Message };
        }

        var payload = $"{{\"dataPath\":\"{EscapeJson(dataPath)}\",\"includeRows\":{(includeRows ? "true" : "false")}}}";
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var resp = await Http.PostAsync($"{ensured.Url}/inspect-data", content, ct);
        var raw = await resp.Content.ReadAsStringAsync();

        var result = new CorelMeetInspectResult
        {
            Ok = resp.IsSuccessStatusCode && ExtractBool(raw, "ok"),
            RowCount = ExtractInt(raw, "rowCount"),
            Error = ExtractString(raw, "error")
        };
        ExtractStringArray(raw, "headers", result.Headers);
        ExtractStringArray(raw, "kinds", result.Kinds);
        if (includeRows)
        {
            ExtractNestedStringArray(raw, "rows", result.Rows);
        }
        if (!result.Ok && string.IsNullOrWhiteSpace(result.Error))
        {
            result.Error = ExtractString(raw, "message");
        }
        return result;
    }

    public static async Task<CorelMeetMergeResult> RunMergeAsync(CorelMeetMergeRequest req, CancellationToken ct = default)
    {
        var ensured = await EnsureRunningAsync(ct);
        if (!ensured.Ok)
        {
            return new CorelMeetMergeResult { Ok = false, Message = ensured.Message };
        }

        var sb = new StringBuilder();
        sb.Append('{');
        sb.Append($"\"templateJsonPath\":\"{EscapeJson(req.TemplateJsonPath)}\",");
        sb.Append($"\"backgroundCdrPath\":\"{EscapeJson(req.BackgroundCdrPath)}\",");
        sb.Append($"\"sourcePageIndex\":{req.SourcePageIndex},");
        if (req.InlineHeaders.Count > 0 && req.InlineRows.Count > 0)
        {
            sb.Append("\"inlineHeaders\":[");
            for (var c = 0; c < req.InlineHeaders.Count; c++)
            {
                if (c > 0) sb.Append(',');
                sb.Append($"\"{EscapeJson(req.InlineHeaders[c])}\"");
            }
            sb.Append("],\"inlineRows\":[");
            for (var r = 0; r < req.InlineRows.Count; r++)
            {
                if (r > 0) sb.Append(',');
                sb.Append('[');
                var row = req.InlineRows[r];
                for (var c = 0; c < row.Count; c++)
                {
                    if (c > 0) sb.Append(',');
                    sb.Append($"\"{EscapeJson(row[c])}\"");
                }
                sb.Append(']');
            }
            sb.Append("],");
        }
        else
        {
            sb.Append($"\"dataPath\":\"{EscapeJson(req.DataPath)}\",");
        }
        sb.Append($"\"photosDir\":\"{EscapeJson(req.PhotosDir)}\",");
        sb.Append($"\"photoScale\":\"{EscapeJson(req.PhotoScale)}\",");
        sb.Append($"\"photoAnchor\":{req.PhotoAnchor},");
        sb.Append($"\"targetCdrVersion\":{req.TargetCdrVersion},");
        sb.Append($"\"emptyBackground\":{(req.EmptyBackground ? "true" : "false")},");
        if (!string.IsNullOrWhiteSpace(req.TextAlignOverride))
        {
            sb.Append($"\"textAlignOverride\":\"{EscapeJson(req.TextAlignOverride)}\",");
        }
        if (req.FieldColumnOverrides.Count > 0)
        {
            sb.Append("\"fieldOverrides\":{");
            var firstOv = true;
            foreach (var kv in req.FieldColumnOverrides)
            {
                if (!firstOv) sb.Append(',');
                firstOv = false;
                sb.Append($"\"{EscapeJson(kv.Key)}\":{{\"columnName\":\"{EscapeJson(kv.Value)}\"}}");
            }
            sb.Append("},");
        }
        sb.Append($"\"outputCdrPath\":\"{EscapeJson(req.OutputCdrPath)}\"");
        sb.Append('}');

        using var content = new StringContent(sb.ToString(), Encoding.UTF8, "application/json");
        using var resp = await Http.PostAsync($"{ensured.Url}/merge", content, ct);
        var raw = await resp.Content.ReadAsStringAsync();

        var res = new CorelMeetMergeResult
        {
            Ok = resp.IsSuccessStatusCode && ExtractBool(raw, "ok"),
            OutputCdrPath = ExtractString(raw, "outputCdrPath"),
            PagesCreated = ExtractInt(raw, "pagesCreated"),
            RecordsMerged = ExtractInt(raw, "recordsMerged"),
            TargetCdrVersion = ExtractInt(raw, "targetCdrVersion"),
            Message = ExtractString(raw, "message")
        };
        ExtractStringArray(raw, "warnings", res.Warnings);
        if (string.IsNullOrWhiteSpace(res.Message))
        {
            res.Message = res.Ok ? $"Merged {res.PagesCreated} page(s)." : $"CorelMeet merge failed (HTTP {(int)resp.StatusCode}).";
        }
        return res;
    }

    public static async Task<(bool HasOverrides, List<string> Headers, List<List<string>> Rows)> TryPrepareHindiMappedInlineDataAsync(
        IdCardTemplatePlan plan,
        string dataPath,
        IReadOnlyDictionary<string, string>? fieldColumnOverrides = null,
        CancellationToken ct = default)
    {
        if (plan == null || string.IsNullOrWhiteSpace(dataPath))
        {
            return (false, new List<string>(), new List<List<string>>());
        }

        var registry = EncodingRegistry.CreateDefault();
        var colTargetProfiles = new Dictionary<int, string>();
        var engine = new ConversionEngine(registry);

        // Quick check if any dynamic field uses a non-Unicode legacy Hindi font (DevLys/Kruti/ShreeDev/ShreeLipi/Abbasi)
        var legacyFields = new List<(IdCardFieldPlanItem Field, string ProfileId)>();
        AutoDetector? detector = null;
        foreach (var field in plan.DynamicFields)
        {
            // When mixed font/size spans exist (e.g. '29' in Baskerville + ' वर्ष' in Abbasi),
            // inspect Value font specifically so ASCII numeric fields aren't treated as legacy Hindi!
            if (string.IsNullOrWhiteSpace(field.Font)) continue;
            var profile = registry.FindByFontName(field.Font);
            if (profile != null)
            {
                if (!string.Equals(profile.Id, UnicodeDevanagariProfile.ProfileId, StringComparison.OrdinalIgnoreCase))
                {
                    legacyFields.Add((field, profile.Id));
                }
                continue;
            }

            // Fallback: unknown custom font name whose template sample text is already legacy Hindi ASCII (e.g. Remington/DevLys)
            var sample = !string.IsNullOrWhiteSpace(field.OriginalText)
                ? field.OriginalText
                : field.SampleValue;
            if (!string.IsNullOrWhiteSpace(sample) && !ContainsDevanagariUnicode(sample))
            {
                detector ??= new AutoDetector(registry);
                var det = detector.Detect(sample);
                if (!string.IsNullOrWhiteSpace(det.RecommendedProfileId) &&
                    det.Confidence >= 0.20 &&
                    !string.Equals(det.RecommendedProfileId, UnicodeDevanagariProfile.ProfileId, StringComparison.OrdinalIgnoreCase))
                {
                    legacyFields.Add((field, det.RecommendedProfileId!));
                }
            }
        }

        if (legacyFields.Count == 0)
        {
            return (false, new List<string>(), new List<List<string>>());
        }

        var inspected = await InspectDataAsync(dataPath, includeRows: true, ct);
        if (!inspected.Ok || inspected.Headers.Count == 0 || inspected.Rows.Count == 0)
        {
            return (false, new List<string>(), new List<List<string>>());
        }

        foreach (var (field, profileId) in legacyFields)
        {
            var colIdx = -1;
            string? explicitCol = null;
            if (fieldColumnOverrides != null)
            {
                if (!string.IsNullOrWhiteSpace(field.Id) && fieldColumnOverrides.TryGetValue(field.Id, out var cById))
                {
                    explicitCol = cById;
                }
                else if (!string.IsNullOrWhiteSpace(field.Placeholder) && fieldColumnOverrides.TryGetValue(field.Placeholder, out var cByPh))
                {
                    explicitCol = cByPh;
                }
                else if (!string.IsNullOrWhiteSpace(field.Key) && fieldColumnOverrides.TryGetValue(field.Key, out var cByKey))
                {
                    explicitCol = cByKey;
                }
            }

            if (explicitCol != null)
            {
                if (string.IsNullOrWhiteSpace(explicitCol)) continue;
                colIdx = FindExactHeaderIndex(explicitCol, inspected.Headers);
            }
            else
            {
                colIdx = FindMatchingColumnIndex(field, inspected.Headers);
            }

            if (colIdx >= 0 && !colTargetProfiles.ContainsKey(colIdx))
            {
                colTargetProfiles[colIdx] = profileId;
            }
        }

        if (colTargetProfiles.Count == 0)
        {
            return (false, new List<string>(), new List<List<string>>());
        }

        var convertedAny = false;
        var outRows = new List<List<string>>(inspected.Rows.Count);
        foreach (var row in inspected.Rows)
        {
            var copy = new List<string>(row);
            foreach (var kv in colTargetProfiles)
            {
                var idx = kv.Key;
                if (idx >= copy.Count) continue;
                var cell = copy[idx];
                if (string.IsNullOrEmpty(cell) || !ContainsDevanagariUnicode(cell)) continue;

                var converted = ConvertMixedUnicodeToLegacy(engine, cell, kv.Value);
                if (!string.IsNullOrEmpty(converted) && !string.Equals(converted, cell, StringComparison.Ordinal))
                {
                    copy[idx] = converted;
                    convertedAny = true;
                }
            }
            outRows.Add(copy);
        }

        return convertedAny
            ? (true, inspected.Headers, outRows)
            : (false, new List<string>(), new List<List<string>>());
    }

    /// <summary>
    /// Converts Devanagari spans inside a mixed Hindi + English cell to legacy encoding
    /// while leaving English words, numbers, and Latin punctuation (e.g. "Dr.", "A-101") intact.
    /// </summary>
    public static string ConvertMixedUnicodeToLegacy(ConversionEngine engine, string cellText, string destProfileId)
    {
        if (string.IsNullOrEmpty(cellText) || !ContainsDevanagariUnicode(cellText)) return cellText;

        var hasAsciiWord = false;
        for (var i = 0; i < cellText.Length; i++)
        {
            var c = cellText[i];
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
            {
                hasAsciiWord = true;
                break;
            }
        }

        if (!hasAsciiWord)
        {
            var whole = engine.Convert(new ConversionRequest
            {
                InputText = cellText,
                SourceProfileId = UnicodeDevanagariProfile.ProfileId,
                DestinationProfileId = destProfileId
            });
            return whole.Success && !string.IsNullOrEmpty(whole.OutputText) ? whole.OutputText : cellText;
        }

        var sb = new StringBuilder(cellText.Length + 16);
        var idx = 0;
        while (idx < cellText.Length)
        {
            var c = cellText[idx];
            var isDev = c >= '\u0900' && c <= '\u097F';
            if (isDev)
            {
                var start = idx;
                while (idx < cellText.Length)
                {
                    var ch = cellText[idx];
                    if ((ch >= '\u0900' && ch <= '\u097F') || ch == '\u200D' || ch == '\u200C' || ch == ' ')
                    {
                        idx++;
                    }
                    else
                    {
                        break;
                    }
                }
                // Keep trailing space unconsumed unless part of multi-word Hindi phrase
                var segment = cellText.Substring(start, idx - start);
                var trailSpaces = 0;
                while (trailSpaces < segment.Length && segment[segment.Length - 1 - trailSpaces] == ' ') trailSpaces++;
                var core = segment.Substring(0, segment.Length - trailSpaces);
                var conv = engine.Convert(new ConversionRequest
                {
                    InputText = core,
                    SourceProfileId = UnicodeDevanagariProfile.ProfileId,
                    DestinationProfileId = destProfileId
                });
                sb.Append(conv.Success && !string.IsNullOrEmpty(conv.OutputText) ? conv.OutputText : core);
                if (trailSpaces > 0) sb.Append(' ', trailSpaces);
            }
            else
            {
                sb.Append(c);
                idx++;
            }
        }

        return sb.ToString();
    }

    private static bool ContainsDevanagariUnicode(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c >= '\u0900' && c <= '\u097F') return true;
        }
        return false;
    }

    public static string ResolveBestMatchingColumn(IdCardFieldPlanItem field, IReadOnlyList<string> headers)
    {
        var idx = FindMatchingColumnIndex(field, headers);
        return idx >= 0 && idx < headers.Count ? headers[idx] : string.Empty;
    }

    public static string ResolveBestMatchingPhotoColumn(IReadOnlyList<string> headers, IReadOnlyList<string>? kinds = null)
    {
        var dummy = new IdCardFieldPlanItem { Placeholder = "@Photo", Label = "Photo", Key = "photo" };
        var idx = FindMatchingColumnIndex(dummy, headers);
        if (idx >= 0 && idx < headers.Count) return headers[idx];

        if (kinds != null)
        {
            for (var i = 0; i < Math.Min(headers.Count, kinds.Count); i++)
            {
                if (string.Equals(kinds[i], "Image", StringComparison.OrdinalIgnoreCase))
                {
                    return headers[i];
                }
            }
        }
        return string.Empty;
    }

    private static int FindExactHeaderIndex(string columnName, IReadOnlyList<string> headers)
    {
        var trimmed = (columnName ?? string.Empty).Trim();
        for (var i = 0; i < headers.Count; i++)
        {
            if (string.Equals(headers[i].Trim(), trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    private static int FindMatchingColumnIndex(IdCardFieldPlanItem field, IReadOnlyList<string> headers)
    {
        var targets = new[]
        {
            (field.Placeholder ?? string.Empty).Trim().TrimStart('@', '#'),
            (field.Label ?? string.Empty).Trim(),
            (field.Key ?? string.Empty).Trim()
        };

        foreach (var t in targets)
        {
            if (string.IsNullOrEmpty(t)) continue;
            for (var i = 0; i < headers.Count; i++)
            {
                if (string.Equals(headers[i].Trim(), t, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }

        static string Norm(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (var ch in s.Trim().TrimStart('@', '#'))
            {
                if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
            }
            return sb.ToString();
        }

        foreach (var t in targets)
        {
            var nt = Norm(t);
            if (string.IsNullOrEmpty(nt)) continue;
            for (var i = 0; i < headers.Count; i++)
            {
                if (string.Equals(Norm(headers[i]), nt, StringComparison.Ordinal))
                {
                    return i;
                }
            }
        }

        // Common synonym fallbacks matching CorelMeet engine
        string[][] synonyms =
        {
            new[] { "name", "fullname", "studentname", "candidatename", "membername" },
            new[] { "fathername", "father", "fname", "guardian" },
            new[] { "mobile", "phone", "phoneno", "mobileno", "contact", "tel" },
            new[] { "city", "town", "place", "village", "district", "nagar" },
            new[] { "address", "addr", "residence" },
            new[] { "age", "years", "varsh" },
            new[] { "type", "category", "role", "group", "designation" },
            new[] { "photo", "image", "img", "pic", "picture", "avatar" }
        };

        foreach (var group in synonyms)
        {
            var matchesField = false;
            foreach (var t in targets)
            {
                var nt = Norm(t);
                if (!string.IsNullOrEmpty(nt) && Array.IndexOf(group, nt) >= 0)
                {
                    matchesField = true;
                    break;
                }
            }
            if (!matchesField) continue;

            for (var i = 0; i < headers.Count; i++)
            {
                var nh = Norm(headers[i]);
                if (Array.IndexOf(group, nh) >= 0) return i;
            }
        }

        return -1;
    }

    private static string EscapeJson(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value!
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n")
            .Replace("\t", "\\t");
    }

    private static bool ExtractBool(string json, string key)
    {
        var m = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
        return m.Success && string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static int ExtractInt(string json, string key)
    {
        var m = IntFieldRegexFactory(Regex.Escape(key)).Match(json);
        return m.Success && int.TryParse(m.Groups[1].Value, out var n) ? n : 0;
    }

    private static string ExtractString(string json, string key)
    {
        var m = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
        if (!m.Success) return string.Empty;
        return Regex.Unescape(m.Groups[1].Value);
    }

    private static void ExtractStringArray(string json, string key, List<string> target)
    {
        var m = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline);
        if (!m.Success) return;
        foreach (Match item in Regex.Matches(m.Groups[1].Value, "\"((?:\\\\.|[^\"\\\\])*)\""))
        {
            target.Add(UnescapeJsonString(item.Groups[1].Value));
        }
    }

    private static void ExtractNestedStringArray(string json, string key, List<List<string>> target)
    {
        var keyIdx = json.IndexOf($"\"{key}\"", StringComparison.Ordinal);
        if (keyIdx < 0) return;
        var arrStart = json.IndexOf('[', keyIdx);
        if (arrStart < 0) return;

        var i = arrStart + 1;
        while (i < json.Length)
        {
            var ch = json[i];
            if (ch == ']') break;
            if (ch != '[')
            {
                i++;
                continue;
            }

            i++;
            var row = new List<string>();
            while (i < json.Length)
            {
                var c2 = json[i];
                if (c2 == ']')
                {
                    i++;
                    break;
                }
                if (c2 == '"')
                {
                    i++;
                    var valSb = new StringBuilder();
                    while (i < json.Length)
                    {
                        var sc = json[i++];
                        if (sc == '\\' && i < json.Length)
                        {
                            var esc = json[i++];
                            switch (esc)
                            {
                                case '"': valSb.Append('"'); break;
                                case '\\': valSb.Append('\\'); break;
                                case '/': valSb.Append('/'); break;
                                case 'n': valSb.Append('\n'); break;
                                case 'r': valSb.Append('\r'); break;
                                case 't': valSb.Append('\t'); break;
                                case 'u' when i + 4 <= json.Length:
                                    if (ushort.TryParse(json.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, null, out var uc))
                                    {
                                        valSb.Append((char)uc);
                                    }
                                    i += 4;
                                    break;
                                default: valSb.Append(esc); break;
                            }
                        }
                        else if (sc == '"')
                        {
                            break;
                        }
                        else
                        {
                            valSb.Append(sc);
                        }
                    }
                    row.Add(valSb.ToString());
                }
                else
                {
                    i++;
                }
            }
            target.Add(row);
        }
    }

    private static string UnescapeJsonString(string raw)
    {
        try { return Regex.Unescape(raw); }
        catch { return raw; }
    }
}
