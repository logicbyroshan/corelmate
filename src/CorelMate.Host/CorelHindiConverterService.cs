using System;
using System.Collections.Generic;
using CorelMate.HindiConverter.Core;
using CorelApp = Corel.Interop.CorelDRAW.Application;
using CorelShape = Corel.Interop.VGCore.Shape;
using CorelShapeRange = Corel.Interop.VGCore.ShapeRange;
using CorelShapeType = Corel.Interop.VGCore.cdrShapeType;
using CorelTextType = Corel.Interop.VGCore.cdrTextType;
using CorelAlignment = Corel.Interop.VGCore.cdrAlignment;

namespace CorelMate.Host;

public sealed class CorelTextObjectPreview
{
    public int StaticId { get; set; }
    public string ShapeName { get; set; } = string.Empty;
    public bool IsParagraphText { get; set; }
    public string SourceFontName { get; set; } = string.Empty;
    public string OriginalText { get; set; } = string.Empty;
    public string ConvertedText { get; set; } = string.Empty;
    public string ResolvedSourceProfileId { get; set; } = string.Empty;
    public string DestinationFontName { get; set; } = string.Empty;
    public bool CanApply { get; set; }
    public bool HasWarnings { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
}

public sealed class CorelHindiBatchResult
{
    public bool Success { get; set; }
    public int TotalTextObjects { get; set; }
    public int ConvertedCount { get; set; }
    public int SkippedCount { get; set; }
    public int WarningCount { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<CorelTextObjectPreview> Items { get; } = new();
}

/// <summary>
/// Strongly-typed CorelDRAW Host adapter for Universal Hindi Converter:
/// - Reads single or multiple selected text objects (including grouped shapes)
/// - Converts each object independently via ConversionEngine (supporting mixed source fonts)
/// - Validates before mutation and wraps edits in an atomic CorelDRAW CommandGroup (Ctrl+Z Undo)
/// - Preserves font size, bold, italic, alignment, spacing, color, position, and artistic/paragraph type
/// </summary>
public sealed class CorelHindiConverterService
{
    private readonly ConversionEngine _engine;

    public CorelHindiConverterService(ConversionEngine? engine = null)
    {
        _engine = engine ?? new ConversionEngine();
    }

    public CorelHindiBatchResult PreviewSelection(
        CorelApp application,
        string sourceProfileId,
        string destinationProfileId,
        string destinationFontName,
        bool allowUncertainAutoDetect = false)
    {
        var batch = new CorelHindiBatchResult();
        if (application?.ActiveDocument == null)
        {
            batch.Message = "No active document is open in CorelDRAW.";
            return batch;
        }

        var shapes = CollectSelectedTextShapes(application.ActiveSelectionRange);
        batch.TotalTextObjects = shapes.Count;
        if (shapes.Count == 0)
        {
            batch.Message = "No text objects are currently selected in CorelDRAW.";
            return batch;
        }

        foreach (var shape in shapes)
        {
            var item = BuildPreviewForShape(shape, sourceProfileId, destinationProfileId, destinationFontName, allowUncertainAutoDetect);
            batch.Items.Add(item);
            if (item.CanApply) batch.ConvertedCount++;
            else batch.SkippedCount++;
            if (item.HasWarnings) batch.WarningCount++;
        }

        batch.Success = batch.ConvertedCount > 0;
        batch.Message = $"Previewed {batch.TotalTextObjects} text object(s): {batch.ConvertedCount} ready, {batch.SkippedCount} skipped.";
        return batch;
    }

    public CorelHindiBatchResult ApplyToSelection(
        CorelApp application,
        string sourceProfileId,
        string destinationProfileId,
        string destinationFontName,
        bool allowUncertainAutoDetect = false)
    {
        var batch = new CorelHindiBatchResult();
        if (application?.ActiveDocument == null)
        {
            batch.Message = "No active document is open in CorelDRAW.";
            return batch;
        }

        var shapes = CollectSelectedTextShapes(application.ActiveSelectionRange);
        batch.TotalTextObjects = shapes.Count;
        if (shapes.Count == 0)
        {
            batch.Message = "No text objects are currently selected in CorelDRAW.";
            return batch;
        }

        // 1. Validate & convert ALL objects in memory BEFORE mutating the document
        var planned = new List<(CorelShape Shape, CorelTextObjectPreview Preview)>();
        foreach (var shape in shapes)
        {
            var preview = BuildPreviewForShape(shape, sourceProfileId, destinationProfileId, destinationFontName, allowUncertainAutoDetect);
            batch.Items.Add(preview);
            if (preview.HasWarnings) batch.WarningCount++;
            if (preview.CanApply)
            {
                planned.Add((shape, preview));
            }
            else
            {
                batch.SkippedCount++;
            }
        }

        if (planned.Count == 0)
        {
            batch.Success = false;
            batch.Message = "No selected text objects could be safely converted. Original document was left untouched.";
            return batch;
        }

        // 2. Apply inside a single atomic CorelDRAW CommandGroup (fully reversible via Ctrl+Z)
        var doc = application.ActiveDocument;
        doc.BeginCommandGroup("CorelMate: Hindi Text Converter");
        try
        {
            foreach (var (shape, preview) in planned)
            {
                if (shape.Locked)
                {
                    preview.CanApply = false;
                    preview.StatusMessage = "Skipped: Text object is locked.";
                    batch.SkippedCount++;
                    continue;
                }

                ApplyTextPreservingFormatting(shape, preview.ConvertedText, preview.DestinationFontName);
                batch.ConvertedCount++;
            }
        }
        finally
        {
            doc.EndCommandGroup();
            try { application.Refresh(); } catch { }
        }

        batch.Success = batch.ConvertedCount > 0;
        batch.Message = $"Converted {batch.ConvertedCount} of {batch.TotalTextObjects} text object(s)" +
                        (batch.SkippedCount > 0 ? $" ({batch.SkippedCount} skipped)" : string.Empty) + ".";
        return batch;
    }

    public static bool UndoActiveDocument(CorelApp application)
    {
        if (application?.ActiveDocument == null) return false;
        try
        {
            application.ActiveDocument.Undo();
            application.Refresh();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private CorelTextObjectPreview BuildPreviewForShape(
        CorelShape shape,
        string sourceProfileId,
        string destinationProfileId,
        string destinationFontName,
        bool allowUncertainAutoDetect)
    {
        var story = shape.Text.Story;
        var originalText = story.Text ?? string.Empty;
        var srcFont = string.Empty;
        try { srcFont = story.Font ?? string.Empty; } catch { }

        var isParagraph = false;
        try { isParagraph = shape.Text.Type == CorelTextType.cdrParagraphText; } catch { }

        var conv = _engine.Convert(new ConversionRequest
        {
            InputText = originalText,
            SourceProfileId = sourceProfileId,
            DestinationProfileId = destinationProfileId,
            SourceFontNameHint = srcFont,
            AllowUncertainAutoDetect = allowUncertainAutoDetect
        });

        var dstProfile = _engine.Registry.GetById(destinationProfileId);
        var resolvedFont = !string.IsNullOrWhiteSpace(destinationFontName)
            ? destinationFontName.Trim()
            : (dstProfile?.DefaultFontName ?? "Nirmala UI");

        var statusMsg = conv.Success
            ? (conv.Report.HasWarnings
                ? $"Ready with {conv.Report.Issues.Count} warning(s) ({conv.Report.UnmappedCharacterCount} unmapped)"
                : "Ready")
            : (conv.Report.Issues.Count > 0 ? conv.Report.Issues[0].Message : "Conversion failed");

        return new CorelTextObjectPreview
        {
            StaticId = shape.StaticID,
            ShapeName = string.IsNullOrWhiteSpace(shape.Name) ? $"Text #{shape.StaticID}" : shape.Name,
            IsParagraphText = isParagraph,
            SourceFontName = srcFont,
            OriginalText = originalText,
            ConvertedText = conv.OutputText,
            ResolvedSourceProfileId = conv.ResolvedSourceProfileId,
            DestinationFontName = resolvedFont,
            CanApply = conv.Success,
            HasWarnings = conv.Report.HasWarnings,
            StatusMessage = statusMsg
        };
    }

    private static void ApplyTextPreservingFormatting(CorelShape shape, string convertedText, string destinationFont)
    {
        var story = shape.Text.Story;

        // Snapshot formatting before replacing story text
        float size = 0;
        var hasSize = false;
        try { size = story.Size; hasSize = size > 0; } catch { }

        bool? bold = null;
        bool? italic = null;
        try { bold = story.Bold; } catch { }
        try { italic = story.Italic; } catch { }

        var alignment = CorelAlignment.cdrNoAlignment;
        var hasAlignment = false;
        try { alignment = story.Alignment; hasAlignment = true; } catch { }

        float lineSpacing = 0;
        var hasLineSpacing = false;
        try { lineSpacing = story.LineSpacing; hasLineSpacing = lineSpacing > 0; } catch { }

        float charSpacing = 0;
        var hasCharSpacing = false;
        try { charSpacing = story.CharSpacing; hasCharSpacing = true; } catch { }

        // Replace text in place (preserves position, fill color, outline, artistic/paragraph frame)
        story.Text = convertedText;

        if (!string.IsNullOrWhiteSpace(destinationFont))
        {
            try { story.Font = destinationFont; } catch { }
        }

        if (hasSize)
        {
            try { story.Size = size; } catch { }
        }

        if (bold.HasValue)
        {
            try { story.Bold = bold.Value; } catch { }
        }

        if (italic.HasValue)
        {
            try { story.Italic = italic.Value; } catch { }
        }

        if (hasAlignment)
        {
            try { story.Alignment = alignment; } catch { }
        }

        if (hasLineSpacing)
        {
            try { story.LineSpacing = lineSpacing; } catch { }
        }

        if (hasCharSpacing)
        {
            try { story.CharSpacing = charSpacing; } catch { }
        }
    }

    private static List<CorelShape> CollectSelectedTextShapes(CorelShapeRange? range)
    {
        var list = new List<CorelShape>();
        if (range == null) return list;

        var visited = new HashSet<int>();
        CollectRecursive(range, list, visited);
        return list;
    }

    private static void CollectRecursive(CorelShapeRange range, List<CorelShape> output, HashSet<int> visited)
    {
        foreach (CorelShape shape in range)
        {
            if (shape == null) continue;
            if (!visited.Add(shape.StaticID)) continue;

            if (shape.Type == CorelShapeType.cdrGroupShape)
            {
                CollectRecursive(shape.Shapes.All(), output, visited);
            }
            else if (shape.Type == CorelShapeType.cdrTextShape)
            {
                output.Add(shape);
            }
        }
    }
}
