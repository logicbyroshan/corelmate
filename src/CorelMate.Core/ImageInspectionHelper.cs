using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CorelMate.Core;

public enum ImageTargetColorMode
{
    Cmyk,
    Rgb,
    Keep
}

public sealed class DockerImageItem
{
    public int PageIndex { get; set; }
    public int StaticId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ResolutionX { get; set; }
    public int ResolutionY { get; set; }
    public int ModeCode { get; set; }
    public string ModeLabel { get; set; } = string.Empty;
    public int PixelWidth { get; set; }
    public int PixelHeight { get; set; }

    public string DpiLabel => ImageInspectionHelper.FormatDpiLabel(ResolutionX, ResolutionY);
    public string TitleLine => $"P{PageIndex} • {Name}";
    public string DetailLine => $"{DpiLabel} • {ModeLabel}";
}

public static class ImageInspectionHelper
{
    public static string GetColorModeLabel(int cdrImageMode) => cdrImageMode switch
    {
        0 => "B&W",
        1 => "16-Color",
        2 => "Gray",
        3 => "Paletted",
        4 => "RGB",
        5 => "CMYK",
        6 => "Duotone",
        7 => "LAB",
        8 => "CMYK-MC",
        9 => "RGB-MC",
        10 => "Spot-MC",
        _ => $"Mode {cdrImageMode}"
    };

    public static string FormatDpiLabel(int resX, int resY)
    {
        if (resX <= 0 && resY <= 0) return "? DPI";
        return resX == resY || resY <= 0
            ? $"{resX} DPI"
            : $"{resX}×{resY} DPI";
    }

    public static bool TryParseTargetDpi(string? rawText, out int dpi, out bool keepOriginal)
    {
        dpi = 0;
        keepOriginal = false;
        var trimmed = (rawText ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed) ||
            string.Equals(trimmed, "Keep", StringComparison.OrdinalIgnoreCase))
        {
            keepOriginal = true;
            return true;
        }

        if (trimmed.EndsWith("DPI", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed.Substring(0, trimmed.Length - 3).Trim();
        }

        if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ||
            parsed < 36 || parsed > 2400)
        {
            return false;
        }

        dpi = parsed;
        return true;
    }

    public static string BuildSummaryText(IReadOnlyList<DockerImageItem> items)
    {
        if (items == null || items.Count == 0)
        {
            return "0 images found";
        }

        var dpis = items
            .SelectMany(i => new[] { i.ResolutionX, i.ResolutionY })
            .Where(d => d > 0)
            .ToList();
        var dpiPart = dpis.Count == 0
            ? "? DPI"
            : dpis.Min() == dpis.Max()
                ? $"{dpis[0]} DPI"
                : $"{dpis.Min()}–{dpis.Max()} DPI";

        var rgbCount = items.Count(i => i.ModeCode == 4 || i.ModeCode == 9);
        var cmykCount = items.Count(i => i.ModeCode == 5 || i.ModeCode == 8);
        var otherCount = items.Count - rgbCount - cmykCount;

        var modes = new List<string>();
        if (cmykCount > 0) modes.Add($"{cmykCount} CMYK");
        if (rgbCount > 0) modes.Add($"{rgbCount} RGB");
        if (otherCount > 0) modes.Add($"{otherCount} Other");

        return $"{items.Count} img • {dpiPart} • {string.Join(", ", modes)}";
    }
}
