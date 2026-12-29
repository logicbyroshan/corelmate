using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using CorelMate.HindiConverter.Core;

namespace CorelMate.Dialogs;

public sealed class CorelSelectedTextItem
{
    public int StaticId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FontName { get; set; } = string.Empty;
    public string OriginalText { get; set; } = string.Empty;
    public string ConvertedText { get; set; } = string.Empty;
    public string ResolvedSourceProfileId { get; set; } = string.Empty;
    public bool CanApply { get; set; }
    public bool HasWarnings { get; set; }
    public string StatusNote { get; set; } = string.Empty;
}

public sealed class CorelSelectionSnapshot
{
    public bool CorelConnected { get; set; }
    public bool HasActiveDocument { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string StatusMessage { get; set; } = string.Empty;
    public List<CorelSelectedTextItem> TextObjects { get; } = new();
}

public sealed class CorelApplySummary
{
    public bool Success { get; set; }
    public int ConvertedCount { get; set; }
    public int SkippedCount { get; set; }
    public int WarningCount { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> Details { get; } = new();
}

/// <summary>
/// Version-independent late-bound COM bridge for CorelDRAW 2017–2026 (v19–v28).
/// Never spawns a headless CorelDRAW process if CorelDRAW is not running.
/// Preserves formatting (size, bold, italic, alignment, line/char spacing, color, position)
/// and wraps all text replacements in a single atomic Undo CommandGroup.
/// </summary>
internal static class CorelDrawTextBridge
{
    private const int CdrGroupShape = 7;
    private const int CdrTextShape = 6;

    public static CorelSelectionSnapshot ReadSelectedTextObjects()
    {
        var snapshot = new CorelSelectionSnapshot();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            snapshot.StatusMessage = "CorelDRAW is not running (standalone offline text mode).";
            return snapshot;
        }

        snapshot.CorelConnected = true;
        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                snapshot.StatusMessage = "Connected to CorelDRAW, but no document is currently open.";
                return snapshot;
            }

            snapshot.HasActiveDocument = true;
            try { snapshot.DocumentName = (string)(doc.FileName ?? "Untitled"); } catch { snapshot.DocumentName = "Active Document"; }

            dynamic? selRange = app.ActiveSelectionRange;
            var shapes = new List<dynamic>();
            var visited = new HashSet<int>();
            CollectTextShapesRecursive(selRange, shapes, visited);

            foreach (dynamic shape in shapes)
            {
                var id = 0;
                try { id = (int)shape.StaticID; } catch { }
                var name = string.Empty;
                try { name = (string)(shape.Name ?? string.Empty); } catch { }
                var fontName = string.Empty;
                var text = string.Empty;
                try
                {
                    dynamic story = shape.Text.Story;
                    text = (string)(story.Text ?? string.Empty);
                    fontName = (string)(story.Font ?? string.Empty);
                }
                catch { }

                snapshot.TextObjects.Add(new CorelSelectedTextItem
                {
                    StaticId = id,
                    Name = string.IsNullOrWhiteSpace(name) ? $"Text #{id}" : name,
                    FontName = fontName,
                    OriginalText = text
                });
            }

            snapshot.StatusMessage = snapshot.TextObjects.Count == 0
                ? $"Connected ({snapshot.DocumentName}) — select one or more text objects in CorelDRAW."
                : $"Connected ({snapshot.DocumentName}) — {snapshot.TextObjects.Count} text object(s) selected.";
        }
        catch (Exception ex)
        {
            snapshot.StatusMessage = $"Could not inspect CorelDRAW selection: {ex.Message}";
        }

        return snapshot;
    }

    public static List<CorelSelectedTextItem> BuildConversionPreview(
        ConversionEngine engine,
        List<CorelSelectedTextItem> sourceItems,
        string sourceProfileId,
        string destinationProfileId,
        bool allowUncertainAutoDetect)
    {
        var list = new List<CorelSelectedTextItem>();
        foreach (var src in sourceItems)
        {
            var conv = engine.Convert(new ConversionRequest
            {
                InputText = src.OriginalText,
                SourceProfileId = sourceProfileId,
                DestinationProfileId = destinationProfileId,
                SourceFontNameHint = src.FontName,
                AllowUncertainAutoDetect = allowUncertainAutoDetect
            });

            list.Add(new CorelSelectedTextItem
            {
                StaticId = src.StaticId,
                Name = src.Name,
                FontName = src.FontName,
                OriginalText = src.OriginalText,
                ConvertedText = conv.OutputText,
                ResolvedSourceProfileId = conv.ResolvedSourceProfileId,
                CanApply = conv.Success,
                HasWarnings = conv.Report.HasWarnings,
                StatusNote = conv.Success
                    ? (conv.Report.HasWarnings ? $"{conv.Report.Issues.Count} warning(s)" : "Ready")
                    : (conv.Report.Issues.Count > 0 ? conv.Report.Issues[0].Message : "Skipped")
            });
        }

        return list;
    }

    public static CorelApplySummary ApplyConvertedTextToSelection(
        ConversionEngine engine,
        string sourceProfileId,
        string destinationProfileId,
        string destinationFontName,
        string? singleObjectOverrideText,
        bool allowUncertainAutoDetect)
    {
        var summary = new CorelApplySummary();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            summary.Message = "CorelDRAW is not running.";
            return summary;
        }

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                summary.Message = "No active document in CorelDRAW.";
                return summary;
            }

            dynamic? selRange = app.ActiveSelectionRange;
            var shapes = new List<dynamic>();
            var visited = new HashSet<int>();
            CollectTextShapesRecursive(selRange, shapes, visited);

            if (shapes.Count == 0)
            {
                summary.Message = "No text objects are currently selected in CorelDRAW.";
                return summary;
            }

            // Phase 1: Validate and convert all targets in memory before modifying CorelDRAW
            var plan = new List<(dynamic Shape, string Name, string ConvertedText)>();
            foreach (dynamic shape in shapes)
            {
                var name = "Text";
                try { name = (string)(shape.Name ?? string.Empty); } catch { }
                if (string.IsNullOrWhiteSpace(name))
                {
                    try { name = $"Text #{(int)shape.StaticID}"; } catch { name = "Text"; }
                }

                var isLocked = false;
                try { isLocked = (bool)shape.Locked; } catch { }
                if (isLocked)
                {
                    summary.SkippedCount++;
                    summary.Details.Add($"{name}: skipped (locked)");
                    continue;
                }

                if (shapes.Count == 1 && !string.IsNullOrEmpty(singleObjectOverrideText))
                {
                    plan.Add((shape, name, singleObjectOverrideText!));
                    continue;
                }

                var originalText = string.Empty;
                var fontName = string.Empty;
                try
                {
                    dynamic story = shape.Text.Story;
                    originalText = (string)(story.Text ?? string.Empty);
                    fontName = (string)(story.Font ?? string.Empty);
                }
                catch { }

                var conv = engine.Convert(new ConversionRequest
                {
                    InputText = originalText,
                    SourceProfileId = sourceProfileId,
                    DestinationProfileId = destinationProfileId,
                    SourceFontNameHint = fontName,
                    AllowUncertainAutoDetect = allowUncertainAutoDetect
                });

                if (!conv.Success)
                {
                    summary.SkippedCount++;
                    var reason = conv.Report.Issues.Count > 0 ? conv.Report.Issues[0].Message : "Unsupported encoding";
                    summary.Details.Add($"{name} [{fontName}]: skipped ({reason})");
                    continue;
                }

                if (conv.Report.HasWarnings)
                {
                    summary.WarningCount++;
                }

                plan.Add((shape, name, conv.OutputText));
            }

            if (plan.Count == 0)
            {
                summary.Success = false;
                summary.Message = "No selected text objects passed validation; original document was not modified.";
                return summary;
            }

            // Phase 2: Atomic CorelDRAW CommandGroup (reversible via single Ctrl+Z / Undo)
            doc.BeginCommandGroup("CorelMate: Hindi Text Converter");
            try
            {
                foreach (var (shape, _, newText) in plan)
                {
                    ApplyPreservingFormatting(shape, newText, destinationFontName);
                    summary.ConvertedCount++;
                }
            }
            finally
            {
                doc.EndCommandGroup();
                try { app.Refresh(); } catch { }
            }

            summary.Success = summary.ConvertedCount > 0;
            summary.Message = $"Applied to {summary.ConvertedCount} text object(s)" +
                              (summary.SkippedCount > 0 ? $" ({summary.SkippedCount} skipped safely)" : string.Empty) + ".";
            return summary;
        }
        catch (Exception ex)
        {
            summary.Success = false;
            summary.Message = $"CorelDRAW apply error: {ex.Message}";
            return summary;
        }
    }

    public static bool UndoLastCorelAction(out string message)
    {
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            message = "CorelDRAW is not running.";
            return false;
        }

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                message = "No active document in CorelDRAW.";
                return false;
            }

            doc.Undo();
            try { app.Refresh(); } catch { }
            message = "Reverted the last CorelDRAW Hindi text conversion (Undo).";
            return true;
        }
        catch (Exception ex)
        {
            message = $"Undo failed: {ex.Message}";
            return false;
        }
    }

    private static void ApplyPreservingFormatting(dynamic shape, string newText, string destinationFontName)
    {
        dynamic story = shape.Text.Story;

        object? size = null;
        object? bold = null;
        object? italic = null;
        object? alignment = null;
        object? lineSpacing = null;
        object? charSpacing = null;

        try { size = story.Size; } catch { }
        try { bold = story.Bold; } catch { }
        try { italic = story.Italic; } catch { }
        try { alignment = story.Alignment; } catch { }
        try { lineSpacing = story.LineSpacing; } catch { }
        try { charSpacing = story.CharSpacing; } catch { }

        // Replace story text in place — preserves position, fill color, outline, and artistic/paragraph frame
        story.Text = newText;

        if (!string.IsNullOrWhiteSpace(destinationFontName))
        {
            try { story.Font = destinationFontName; } catch { }
        }

        if (size != null) { try { story.Size = size; } catch { } }
        if (bold != null) { try { story.Bold = bold; } catch { } }
        if (italic != null) { try { story.Italic = italic; } catch { } }
        if (alignment != null) { try { story.Alignment = alignment; } catch { } }
        if (lineSpacing != null) { try { story.LineSpacing = lineSpacing; } catch { } }
        if (charSpacing != null) { try { story.CharSpacing = charSpacing; } catch { } }
    }

    private static void CollectTextShapesRecursive(dynamic? range, List<dynamic> output, HashSet<int> visited)
    {
        if (range == null) return;

        int count = 0;
        try { count = (int)range.Count; } catch { return; }

        for (var i = 1; i <= count; i++)
        {
            dynamic? shape = null;
            try { shape = range.Item(i); } catch { continue; }
            if (shape == null) continue;

            var id = 0;
            try { id = (int)shape.StaticID; } catch { }
            if (id != 0 && !visited.Add(id)) continue;

            var type = 0;
            try { type = (int)shape.Type; } catch { }

            if (type == CdrGroupShape)
            {
                try { CollectTextShapesRecursive(shape.Shapes.All(), output, visited); } catch { }
            }
            else if (type == CdrTextShape)
            {
                output.Add(shape);
            }
        }
    }

    private static dynamic? TryConnectRunningCorelDraw()
    {
        // Never spawn a headless CorelDRW process if CorelDRAW is not currently running
        var procs = Process.GetProcessesByName("CorelDRW");
        if (procs.Length == 0)
        {
            return null;
        }

        var progIds = new List<string>();
        try
        {
            var major = procs[0].MainModule?.FileVersionInfo.ProductMajorPart ?? 0;
            if (major >= 19)
            {
                progIds.Add($"CorelDRAW.Application.{major}");
            }
        }
        catch
        {
        }
        progIds.Add("CorelDRAW.Application");

        foreach (var progId in progIds)
        {
            try
            {
                var active = Marshal.GetActiveObject(progId);
                if (active != null) return active;
            }
            catch
            {
            }
        }

        // CorelDRAW does not always register in ROT; single-instance Activator connects to the running instance (ADR-011)
        foreach (var progId in progIds)
        {
            try
            {
                var comType = Type.GetTypeFromProgID(progId);
                if (comType != null)
                {
                    var inst = Activator.CreateInstance(comType);
                    if (inst != null) return inst;
                }
            }
            catch
            {
            }
        }

        return null;
    }
}
