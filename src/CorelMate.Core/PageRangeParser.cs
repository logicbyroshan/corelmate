using System;
using System.Collections.Generic;

namespace CorelMate.Core;

public enum PageCopyTargetMode
{
    AllPages,
    OddPages,
    EvenPages,
    CustomRange
}

public enum PageCopyZOrder
{
    FullBack,
    FullFront,
    DefaultActiveLayer,
    StepBackOne,
    StepForwardOne
}

public enum PageCopyPlacement
{
    KeepPosition,
    CenterOnPage,
    FitToPageSize
}

public enum ExportPageScope
{
    CurrentPage,
    AllPages,
    Range
}

public static class PageRangeParser
{
    /// <summary>
    /// Resolves 1-based target page indices for PDF export (Current Page, All Pages, or Range).
    /// </summary>
    public static IReadOnlyList<int> ResolveExportPages(
        ExportPageScope scope,
        string? rangeText,
        int totalPages,
        int activePageIndex,
        out string errorMessage)
    {
        var copyMode = scope switch
        {
            ExportPageScope.AllPages => PageCopyTargetMode.AllPages,
            ExportPageScope.Range => PageCopyTargetMode.CustomRange,
            _ => PageCopyTargetMode.CustomRange
        };

        var effectiveText = scope == ExportPageScope.CurrentPage
            ? Math.Max(1, Math.Min(Math.Max(1, totalPages), activePageIndex)).ToString()
            : rangeText;

        return ResolveTargetPages(copyMode, effectiveText, totalPages, activePageIndex, skipSourcePage: false, out errorMessage);
    }

    /// <summary>
    /// Formats sorted 1-based page indices into a compact range string (e.g. "1-3,5") suitable for CorelDRAW PDFSettings.PageRange.
    /// </summary>
    public static string FormatPageRange(IReadOnlyList<int> sortedPages)
    {
        if (sortedPages == null || sortedPages.Count == 0)
        {
            return string.Empty;
        }

        var parts = new List<string>();
        var start = sortedPages[0];
        var prev = sortedPages[0];

        for (var i = 1; i < sortedPages.Count; i++)
        {
            var cur = sortedPages[i];
            if (cur == prev) continue;
            if (cur == prev + 1)
            {
                prev = cur;
                continue;
            }

            parts.Add(start == prev ? $"{start}" : $"{start}-{prev}");
            start = cur;
            prev = cur;
        }

        parts.Add(start == prev ? $"{start}" : $"{start}-{prev}");
        return string.Join(",", parts);
    }
    /// <summary>
    /// Resolves 1-based target page indices for multi-page object copying.
    /// </summary>
    public static IReadOnlyList<int> ResolveTargetPages(
        PageCopyTargetMode mode,
        string? customRangeText,
        int totalPages,
        int sourcePageIndex,
        bool skipSourcePage,
        out string errorMessage)
    {
        errorMessage = string.Empty;
        if (totalPages < 1)
        {
            errorMessage = "Document has no pages.";
            return Array.Empty<int>();
        }

        var pages = new SortedSet<int>();
        switch (mode)
        {
            case PageCopyTargetMode.AllPages:
                for (var p = 1; p <= totalPages; p++) pages.Add(p);
                break;

            case PageCopyTargetMode.OddPages:
                for (var p = 1; p <= totalPages; p += 2) pages.Add(p);
                break;

            case PageCopyTargetMode.EvenPages:
                for (var p = 2; p <= totalPages; p += 2) pages.Add(p);
                break;

            case PageCopyTargetMode.CustomRange:
                if (!TryParseCustomRange(customRangeText, totalPages, pages, out errorMessage))
                {
                    return Array.Empty<int>();
                }
                break;

            default:
                errorMessage = "Unsupported page target mode.";
                return Array.Empty<int>();
        }

        if (skipSourcePage && sourcePageIndex >= 1)
        {
            pages.Remove(sourcePageIndex);
        }

        if (pages.Count == 0)
        {
            errorMessage = totalPages <= 1 && skipSourcePage
                ? "Document only has 1 page. Add more pages first or uncheck 'Skip current page'."
                : "No target pages matched the selected range.";
            return Array.Empty<int>();
        }

        return new List<int>(pages);
    }

    private static bool TryParseCustomRange(
        string? customRangeText,
        int totalPages,
        SortedSet<int> output,
        out string errorMessage)
    {
        errorMessage = string.Empty;
        var raw = (customRangeText ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            errorMessage = "Enter page numbers or ranges (e.g. 2-10, 12, 15-20).";
            return false;
        }

        var tokens = raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawToken in tokens)
        {
            var token = rawToken.Trim();
            if (string.IsNullOrEmpty(token)) continue;

            var dashIdx = token.IndexOf('-');
            if (dashIdx >= 0)
            {
                var leftStr = token.Substring(0, dashIdx).Trim();
                var rightStr = token.Substring(dashIdx + 1).Trim();
                if (!int.TryParse(leftStr, out var start) || !int.TryParse(rightStr, out var end))
                {
                    errorMessage = $"Invalid page range '{token}'. Use format like 2-10.";
                    return false;
                }

                if (start <= 0 || end <= 0)
                {
                    errorMessage = $"Page numbers must be 1 or greater ('{token}').";
                    return false;
                }

                if (start > end)
                {
                    (start, end) = (end, start);
                }

                var clampedStart = Math.Max(1, start);
                var clampedEnd = Math.Min(totalPages, end);
                for (var p = clampedStart; p <= clampedEnd; p++)
                {
                    output.Add(p);
                }
            }
            else
            {
                if (!int.TryParse(token, out var singlePage) || singlePage <= 0)
                {
                    errorMessage = $"Invalid page number '{token}'.";
                    return false;
                }

                if (singlePage <= totalPages)
                {
                    output.Add(singlePage);
                }
            }
        }

        if (output.Count == 0)
        {
            errorMessage = $"All entered page numbers exceed the document's {totalPages} page(s).";
            return false;
        }

        return true;
    }
}
