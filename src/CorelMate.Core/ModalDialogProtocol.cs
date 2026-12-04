using System;
using System.Collections.Generic;
using System.Text;

namespace CorelMate.Core;

public sealed class ModalDetailRow
{
    public ModalDetailRow(string label, string value)
    {
        Label = label ?? string.Empty;
        Value = value ?? string.Empty;
    }

    public string Label { get; }
    public string Value { get; }
}

public sealed class ModalRequest
{
    public string Mode { get; set; } = "action";
    public string Tool { get; set; } = "curves";
    public string DocumentName { get; set; } = "Untitled";
    public int PageIndex { get; set; } = 1;
    public int PageCount { get; set; } = 1;
    public int SelectionCount { get; set; }
    public string DefaultOutDir { get; set; } = string.Empty;
    public long OwnerHwnd { get; set; }

    public string Status { get; set; } = "success";
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string OpenFolderPath { get; set; } = string.Empty;
    public string PrimaryButtonText { get; set; } = string.Empty;
    public List<ModalDetailRow> Details { get; } = new();
}

public sealed class ModalResponse
{
    public bool Confirmed { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string OutputDirectory { get; set; } = string.Empty;
}

public static class ModalDialogProtocol
{
    public static Dictionary<string, string> ParseKeyValueLines(string content)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(content))
        {
            return result;
        }

        var lines = content.Replace("\r\n", "\n").Split('\n');
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var eq = line.IndexOf('=');
            if (eq <= 0)
            {
                continue;
            }

            var key = line.Substring(0, eq).Trim();
            var value = line.Substring(eq + 1).Trim();
            if (key.Length > 0)
            {
                result[key] = value;
            }
        }

        return result;
    }

    public static ModalRequest ParseRequest(string content)
    {
        var map = ParseKeyValueLines(content);
        var req = new ModalRequest
        {
            Mode = GetString(map, "mode", "action"),
            Tool = GetString(map, "tool", "curves"),
            DocumentName = GetString(map, "docName", "Untitled"),
            PageIndex = GetInt(map, "pageIndex", 1),
            PageCount = GetInt(map, "pageCount", 1),
            SelectionCount = GetInt(map, "selCount", 0),
            DefaultOutDir = GetString(map, "outDir", string.Empty),
            OwnerHwnd = GetLong(map, "ownerHwnd", 0),
            Status = GetString(map, "status", "success"),
            Title = GetString(map, "title", string.Empty),
            Subtitle = GetString(map, "subtitle", string.Empty),
            Message = GetString(map, "message", string.Empty).Replace("\\n", Environment.NewLine),
            OpenFolderPath = GetString(map, "openFolder", string.Empty),
            PrimaryButtonText = GetString(map, "primaryButton", string.Empty)
        };

        for (var i = 1; i <= 10; i++)
        {
            if (map.TryGetValue($"detail{i}", out var rawDetail) && !string.IsNullOrWhiteSpace(rawDetail))
            {
                var sep = rawDetail.IndexOf('|');
                if (sep > 0)
                {
                    var label = rawDetail.Substring(0, sep).Trim();
                    var val = rawDetail.Substring(sep + 1).Trim();
                    req.Details.Add(new ModalDetailRow(label, val));
                }
                else
                {
                    req.Details.Add(new ModalDetailRow("Info", rawDetail.Trim()));
                }
            }
        }

        return req;
    }

    public static string FormatResponse(ModalResponse response)
    {
        if (response == null)
        {
            throw new ArgumentNullException(nameof(response));
        }

        var sb = new StringBuilder();
        sb.AppendLine($"confirmed={(response.Confirmed ? "true" : "false")}");
        sb.AppendLine($"action={SanitizeLine(response.Action)}");
        sb.AppendLine($"scope={SanitizeLine(response.Scope)}");
        sb.AppendLine($"outDir={SanitizeLine(response.OutputDirectory)}");
        return sb.ToString();
    }

    public static ModalResponse ParseResponse(string content)
    {
        var map = ParseKeyValueLines(content);
        return new ModalResponse
        {
            Confirmed = string.Equals(GetString(map, "confirmed", "false"), "true", StringComparison.OrdinalIgnoreCase),
            Action = GetString(map, "action", string.Empty),
            Scope = GetString(map, "scope", string.Empty),
            OutputDirectory = GetString(map, "outDir", string.Empty)
        };
    }

    private static string GetString(Dictionary<string, string> map, string key, string fallback)
        => map.TryGetValue(key, out var val) && !string.IsNullOrEmpty(val) ? val : fallback;

    private static int GetInt(Dictionary<string, string> map, string key, int fallback)
        => map.TryGetValue(key, out var val) && int.TryParse(val, out var parsed) ? parsed : fallback;

    private static long GetLong(Dictionary<string, string> map, string key, long fallback)
        => map.TryGetValue(key, out var val) && long.TryParse(val, out var parsed) ? parsed : fallback;

    private static string SanitizeLine(string? value)
        => (value ?? string.Empty).Replace("\r", string.Empty).Replace("\n", " ").Trim();
}
