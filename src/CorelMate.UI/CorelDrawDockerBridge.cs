using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using CorelMate.Core;
using CorelMate.HindiConverter.Core;

namespace CorelMate.UI;

internal sealed class DockerSelectedTextItem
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

internal sealed class DockerSelectionSnapshot
{
    public bool CorelConnected { get; set; }
    public bool HasActiveDocument { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string StatusMessage { get; set; } = string.Empty;
    public List<DockerSelectedTextItem> TextObjects { get; } = new();
}

internal sealed class DockerApplySummary
{
    public bool Success { get; set; }
    public int ConvertedCount { get; set; }
    public int SkippedCount { get; set; }
    public int WarningCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

internal sealed class IdCardDocumentSnapshot
{
    public bool CorelConnected { get; set; }
    public bool HasActiveDocument { get; set; }
    public bool IsMergedOutputDocument { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentFullPath { get; set; } = string.Empty;
    public string BaseName { get; set; } = "Untitled_IDCard";
    public string DefaultOutputDir { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    public int ActivePageIndex { get; set; } = 1;
    public int PageCount { get; set; } = 1;
    public double PageWidthMm { get; set; }
    public double PageHeightMm { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public IdCardPageAnalysisInput AnalysisInput { get; set; } = new();
    public IdCardTemplatePlan Plan { get; set; } = new();
}

internal sealed class IdCardExportResult
{
    public bool Success { get; set; }
    public string PdfPath { get; set; } = string.Empty;
    public string JsonPath { get; set; } = string.Empty;
    public int FieldCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

internal sealed class CardSheetSnapshot
{
    public bool CorelConnected { get; set; }
    public bool HasActiveDocument { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public int PageCount { get; set; } = 1;
    public int ActivePageIndex { get; set; } = 1;
    public string StatusMessage { get; set; } = string.Empty;
    public CardSheetPlan Plan { get; set; } = new();
}

internal sealed class CardSheetSplitResult
{
    public bool Success { get; set; }
    public int MovedCards { get; set; }
    public int CreatedPages { get; set; }
    public int FinalPageCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

internal enum ToolsScope
{
    CurrentPage,
    AllPages,
    Selection
}

internal sealed class ToolsDocumentSnapshot
{
    public bool CorelConnected { get; set; }
    public bool HasActiveDocument { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string BaseName { get; set; } = "Untitled";
    public string DefaultOutputDir { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    public int ActivePageIndex { get; set; } = 1;
    public int PageCount { get; set; } = 1;
    public int SelectionCount { get; set; }
    public int CurrentPageTextCount { get; set; }
    public int SelectionTextCount { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
}

internal sealed class ToolsOperationResult
{
    public bool Success { get; set; }
    public int ProcessedCount { get; set; }
    public int SkippedCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

internal sealed class ToolsExportResult
{
    public bool Success { get; set; }
    public string PdfPath { get; set; } = string.Empty;
    public string JsonPath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

internal sealed class ToolsImageScanSnapshot
{
    public bool CorelConnected { get; set; }
    public bool HasActiveDocument { get; set; }
    public string SummaryText { get; set; } = "0 images found";
    public string StatusMessage { get; set; } = string.Empty;
    public List<DockerImageItem> Images { get; } = new();
}

/// <summary>
/// Safe late-bound COM bridge used by CorelDRAW right-side WPF Dockers.
/// Never launches a new CorelDRW process if CorelDRAW is not currently running.
/// </summary>
internal static class CorelDrawDockerBridge
{
    private const int CdrMillimeter = 3;
    private const int CdrRectangleShape = 1;
    private const int CdrEllipseShape = 2;
    private const int CdrCurveShape = 3;
    private const int CdrPolygonShape = 4;
    private const int CdrBitmapShape = 5;
    private const int CdrTextShape = 6;
    private const int CdrGroupShape = 7;
    private const int CdrNoFill = 0;
    private const int CdrUniformFill = 1;
    private const int CdrFountainFill = 2;
    private const int CdrNoOutline = 0;
    private const int CdrColorPantone = 1;
    private const int CdrColorCmyk = 2;
    private const int CdrColorRgb = 5;
    private const int CdrColorSpot = 25;
    private const int CdrImageRgb = 4;
    private const int CdrImageCmyk = 5;
    private const int CdrNormalAntiAliasing = 1;
    private const int PdfWholeDocument = 0;
    private const int PdfCurrentPage = 1;
    private const int PdfPageRange = 3;
    private const int PdfBitmapCompressionNone = 0;
    private const int PdfBitmapCompressionJpeg = 2;
    private const int PdfColorRgb = 0;
    private const int PdfColorCmyk = 1;
    private const int PdfColorNative = 3;

    public static DockerSelectionSnapshot ReadSelectedTextObjects()
    {
        var snapshot = new DockerSelectionSnapshot();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            snapshot.StatusMessage = "CorelDRAW not connected.";
            return snapshot;
        }

        snapshot.CorelConnected = true;
        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                snapshot.StatusMessage = "No open document.";
                return snapshot;
            }

            snapshot.HasActiveDocument = true;
            snapshot.DocumentName = ReadDocumentName(doc);

            dynamic? selRange = app.ActiveSelectionRange;
            var shapes = new List<dynamic>();
            CollectTextShapesRecursive(selRange, shapes, new HashSet<int>());

            foreach (dynamic shape in shapes)
            {
                var id = ReadInt(() => (int)shape.StaticID);
                var name = ReadString(() => (string)(shape.Name ?? string.Empty));
                var fontName = ReadString(() => (string)(shape.Text.Story.Font ?? string.Empty));
                var text = ReadString(() => (string)(shape.Text.Story.Text ?? string.Empty));

                snapshot.TextObjects.Add(new DockerSelectedTextItem
                {
                    StaticId = id,
                    Name = string.IsNullOrWhiteSpace(name) ? $"Text #{id}" : name,
                    FontName = fontName,
                    OriginalText = text
                });
            }

            snapshot.StatusMessage = snapshot.TextObjects.Count == 0
                ? "Select text in CorelDRAW or type below."
                : snapshot.TextObjects.Count == 1
                    ? $"{snapshot.TextObjects[0].Name} ({FallbackFont(snapshot.TextObjects[0].FontName)})"
                    : $"{snapshot.TextObjects.Count} text objects selected";
        }
        catch (Exception ex)
        {
            snapshot.StatusMessage = $"Selection error: {ex.Message}";
        }

        return snapshot;
    }

    public static List<DockerSelectedTextItem> BuildConversionPreview(
        ConversionEngine engine,
        List<DockerSelectedTextItem> sourceItems,
        string sourceProfileId,
        string destinationProfileId,
        bool allowUncertainAutoDetect,
        IDictionary<string, string>? wordOverrides = null)
    {
        var list = new List<DockerSelectedTextItem>();
        foreach (var src in sourceItems)
        {
            var conv = engine.Convert(new ConversionRequest
            {
                InputText = src.OriginalText,
                SourceProfileId = sourceProfileId,
                DestinationProfileId = destinationProfileId,
                SourceFontNameHint = src.FontName,
                AllowUncertainAutoDetect = allowUncertainAutoDetect,
                WordOverrides = wordOverrides
            });

            list.Add(new DockerSelectedTextItem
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

    public static DockerApplySummary ApplyConvertedTextToSelection(
        ConversionEngine engine,
        string sourceProfileId,
        string destinationProfileId,
        string destinationFontName,
        string? singleObjectOverrideText,
        bool allowUncertainAutoDetect,
        IDictionary<string, string>? wordOverrides = null)
    {
        var summary = new DockerApplySummary();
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
                summary.Message = "No active document.";
                return summary;
            }

            dynamic? selRange = app.ActiveSelectionRange;
            var shapes = new List<dynamic>();
            CollectTextShapesRecursive(selRange, shapes, new HashSet<int>());

            if (shapes.Count == 0)
            {
                summary.Message = "No text objects selected.";
                return summary;
            }

            var plan = new List<(dynamic Shape, string ConvertedText)>();
            foreach (dynamic shape in shapes)
            {
                var isLocked = false;
                try { isLocked = (bool)shape.Locked; } catch { }
                if (isLocked)
                {
                    summary.SkippedCount++;
                    continue;
                }

                if (shapes.Count == 1 && !string.IsNullOrEmpty(singleObjectOverrideText))
                {
                    plan.Add((shape, singleObjectOverrideText!));
                    continue;
                }

                var originalText = ReadString(() => (string)(shape.Text.Story.Text ?? string.Empty));
                var fontName = ReadString(() => (string)(shape.Text.Story.Font ?? string.Empty));

                var conv = engine.Convert(new ConversionRequest
                {
                    InputText = originalText,
                    SourceProfileId = sourceProfileId,
                    DestinationProfileId = destinationProfileId,
                    SourceFontNameHint = fontName,
                    AllowUncertainAutoDetect = allowUncertainAutoDetect,
                    WordOverrides = wordOverrides
                });

                if (!conv.Success)
                {
                    summary.SkippedCount++;
                    continue;
                }

                if (conv.Report.HasWarnings)
                {
                    summary.WarningCount++;
                }

                plan.Add((shape, conv.OutputText));
            }

            if (plan.Count == 0)
            {
                summary.Message = "No selected objects passed validation.";
                return summary;
            }

            doc.BeginCommandGroup("CorelMate: Hindi Text Converter");
            try
            {
                foreach (var (shape, newText) in plan)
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
            summary.Message = $"Applied to {summary.ConvertedCount} object(s)" +
                              (summary.SkippedCount > 0 ? $" ({summary.SkippedCount} skipped)" : ".");
            return summary;
        }
        catch (Exception ex)
        {
            summary.Success = false;
            summary.Message = $"Apply error: {ex.Message}";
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
                message = "No active document.";
                return false;
            }

            doc.Undo();
            try { app.Refresh(); } catch { }
            message = "Reverted last conversion (Undo).";
            return true;
        }
        catch (Exception ex)
        {
            message = $"Undo failed: {ex.Message}";
            return false;
        }
    }

    public static IdCardDocumentSnapshot InspectActiveDocumentForIdCard()
    {
        var snapshot = new IdCardDocumentSnapshot();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            snapshot.StatusMessage = "CorelDRAW not connected.";
            return snapshot;
        }

        snapshot.CorelConnected = true;
        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                snapshot.StatusMessage = "No open document.";
                return snapshot;
            }

            snapshot.HasActiveDocument = true;
            snapshot.DocumentName = ReadDocumentName(doc);
            snapshot.DocumentFullPath = ReadString(() => (string)(doc.FullFileName ?? string.Empty));
            snapshot.BaseName = ReadDocumentBaseName(doc, "Untitled_IDCard");
            snapshot.DefaultOutputDir = ReadDefaultOutputDir(doc);
            snapshot.PageCount = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));

            dynamic? activePage = doc.ActivePage;
            snapshot.ActivePageIndex = activePage != null ? Math.Max(1, ReadInt(() => (int)activePage.Index, 1)) : 1;

            if (activePage == null)
            {
                snapshot.StatusMessage = "No active page.";
                return snapshot;
            }

            snapshot.PageWidthMm = ToMillimeters(doc, ReadDouble(() => (double)activePage.SizeWidth));
            snapshot.PageHeightMm = ToMillimeters(doc, ReadDouble(() => (double)activePage.SizeHeight));
            snapshot.IsMergedOutputDocument = IdCardTemplateAnalyzer.IsMergedOutputLayerNames(ReadPageLayerNames(activePage));

            var analysisInput = CollectPageAnalysisInput(doc, activePage, snapshot.BaseName, snapshot.ActivePageIndex);
            snapshot.AnalysisInput = analysisInput;
            snapshot.Plan = IdCardTemplateAnalyzer.AnalyzePage(analysisInput);

            snapshot.StatusMessage = snapshot.IsMergedOutputDocument
                ? $"{snapshot.DocumentName} (Merged Output) • {snapshot.PageWidthMm:0.#} × {snapshot.PageHeightMm:0.#} mm"
                : $"{snapshot.DocumentName} • {snapshot.PageWidthMm:0.#} × {snapshot.PageHeightMm:0.#} mm ({snapshot.Plan.Orientation})";
        }
        catch (Exception ex)
        {
            snapshot.StatusMessage = $"Inspect error: {ex.Message}";
        }

        return snapshot;
    }

    private static List<string> ReadPageLayerNames(dynamic page)
    {
        var names = new List<string>();
        dynamic? layers = null;
        try { layers = page.Layers; } catch { }
        if (layers == null) return names;

        var layerCount = ReadInt(() => (int)layers.Count, 0);
        for (var li = 1; li <= layerCount; li++)
        {
            try
            {
                dynamic? layer = layers.Item(li);
                if (layer == null) continue;
                var layerName = ReadString(() => (string)(layer.Name ?? string.Empty)).Trim();
                if (!string.IsNullOrWhiteSpace(layerName))
                {
                    names.Add(layerName);
                }
            }
            catch
            {
            }
        }
        return names;
    }

    internal sealed class CapturedTextSubSelection
    {
        public int ShapeStaticId { get; set; }
        public int Start { get; set; }
        public int End { get; set; }
        public string SelectedText { get; set; } = string.Empty;
        public string StoryText { get; set; } = string.Empty;
        public DateTime CapturedAtUtc { get; set; }
    }

    public static void SetHostApplication(object? appObj)
    {
        if (appObj == null) return;
        _cachedApp = appObj;
        try { _cachedAppPid = Process.GetCurrentProcess().Id; } catch { }
    }

    private static dynamic? TryGetCachedOrRotCorelDraw()
    {
        var procs = Process.GetProcessesByName("CorelDRW");
        if (procs.Length == 0)
        {
            _cachedApp = null;
            _cachedAppPid = 0;
            return null;
        }

        var current = Process.GetCurrentProcess();
        var targetProc = string.Equals(current.ProcessName, "CorelDRW", StringComparison.OrdinalIgnoreCase)
            ? current
            : procs[0];

        if (_cachedApp != null && _cachedAppPid == targetProc.Id)
        {
            try
            {
                dynamic cached = _cachedApp!;
                _ = (int)cached.VersionMajor;
                return cached;
            }
            catch
            {
                _cachedApp = null;
            }
        }

        var progIds = new List<string>();
        try
        {
            var major = targetProc.MainModule?.FileVersionInfo.ProductMajorPart ?? 0;
            if (major >= 19) progIds.Add($"CorelDRAW.Application.{major}");
        }
        catch { }
        progIds.Add("CorelDRAW.Application");

        foreach (var progId in progIds)
        {
            try
            {
                var active = Marshal.GetActiveObject(progId);
                if (active != null)
                {
                    _cachedApp = active;
                    _cachedAppPid = targetProc.Id;
                    return active;
                }
            }
            catch { }
        }

        return null;
    }

    public static CapturedTextSubSelection? TryCaptureActiveTextSubSelection()
    {
        // Never trigger Activator.CreateInstance during hover/pre-capture so Text Tool selection is never disrupted.
        var app = TryGetCachedOrRotCorelDraw();
        if (app == null) return null;

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null) return null;

            dynamic? shape = null;
            try
            {
                dynamic? selRange = app.ActiveSelectionRange;
                if (selRange != null)
                {
                    dynamic nonNullSelRange = selRange;
                    if (ReadInt(() => (int)nonNullSelRange.Count) == 1)
                    {
                        shape = nonNullSelRange.Item(1);
                    }
                }
            }
            catch { }

            if (shape == null)
            {
                try { shape = app.ActiveShape; } catch { }
            }
            if (shape == null) return null;
            dynamic nonNullShape = shape;
            if (ReadInt(() => (int)nonNullShape.Type) != CdrTextShape) return null;

            var st = ReadInt(() => (int)nonNullShape.Text.Selection.Start, -1);
            var en = ReadInt(() => (int)nonNullShape.Text.Selection.End, -1);
            var selTxt = ReadString(() => (string)(nonNullShape.Text.Selection.Text ?? string.Empty));
            if (st < 0 || en <= st || string.IsNullOrWhiteSpace(selTxt)) return null;

            var storyText = ReadString(() => (string)(nonNullShape.Text.Story.Text ?? string.Empty));
            if (string.IsNullOrEmpty(storyText) || selTxt.Trim().Length >= storyText.Trim().Length) return null;

            var id = ReadInt(() => (int)nonNullShape.StaticID);
            if (id <= 0) return null;

            return new CapturedTextSubSelection
            {
                ShapeStaticId = id,
                Start = st,
                End = en,
                SelectedText = selTxt,
                StoryText = storyText,
                CapturedAtUtc = DateTime.UtcNow
            };
        }
        catch
        {
            return null;
        }
    }

    public static bool SelectShapeOnActivePage(int staticId, string? prefixText = null, string? sampleValue = null)
    {
        if (staticId <= 0) return false;
        var app = TryConnectRunningCorelDraw();
        if (app == null) return false;

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null) return false;
            dynamic? page = doc.ActivePage;
            if (page == null) return false;

            var shape = FindShapeByStaticIdRecursive(page.Shapes.All(), staticId, new HashSet<int>());
            if (shape != null)
            {
                var highlightedSuffix = false;
                if ((!string.IsNullOrEmpty(prefixText) || !string.IsNullOrEmpty(sampleValue)) &&
                    !string.IsNullOrEmpty(prefixText) &&
                    ReadInt(() => (int)shape.Type) == CdrTextShape)
                {
                    try
                    {
                        var storyText = ReadString(() => (string)(shape.Text.Story.Text ?? string.Empty));
                        var startIdx = storyText.IndexOf(prefixText!, StringComparison.Ordinal);
                        var selFrom = startIdx >= 0 ? startIdx + prefixText!.Length : prefixText!.Length;
                        var selTo = storyText.TrimEnd('\r', '\n').Length;
                        if (!string.IsNullOrWhiteSpace(sampleValue))
                        {
                            var valIdx = storyText.IndexOf(sampleValue!.Trim(), Math.Max(0, selFrom), StringComparison.Ordinal);
                            if (valIdx >= 0)
                            {
                                selFrom = valIdx;
                                selTo = valIdx + sampleValue.Trim().Length;
                            }
                        }

                        if (selFrom > 0 && selTo > selFrom && selTo <= storyText.Length)
                        {
                            shape.Text.BeginEdit();
                            shape.Text.Story.Range(selFrom, selTo).Select();
                            highlightedSuffix = true;
                        }
                    }
                    catch
                    {
                        highlightedSuffix = false;
                    }
                }

                if (!highlightedSuffix)
                {
                    shape.CreateSelection();
                }

                try { app.Refresh(); } catch { }
                return true;
            }
        }
        catch
        {
        }

        return false;
    }

    public static List<IdCardFieldPlanItem> ReadSelectedShapesForIdCard(
        out string statusMessage,
        CapturedTextSubSelection? cachedSubSelection = null)
    {
        var list = new List<IdCardFieldPlanItem>();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            statusMessage = "CorelDRAW is not running.";
            return list;
        }

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                statusMessage = "No active document.";
                return list;
            }

            dynamic? page = doc.ActivePage;
            if (page == null)
            {
                statusMessage = "No active page.";
                return list;
            }

            var pageIndex = Math.Max(1, ReadInt(() => (int)page.Index, 1));
            var pageWidthMm = ToMillimeters(doc, ReadDouble(() => (double)page.SizeWidth));
            var pageLeftX = ReadDouble(() => (double)page.LeftX);
            var pageTopY = ReadDouble(() => (double)page.TopY);

            dynamic? selRange = app.ActiveSelectionRange;
            var selCount = selRange != null ? ReadInt(() => (int)selRange.Count) : 0;
            var fallbackShapes = new List<dynamic>();
            if (selCount == 0)
            {
                // When editing inside CorelDRAW's Text Tool, ActiveSelectionRange may be empty while ActiveShape holds the text box.
                try
                {
                    dynamic? activeSh = app.ActiveShape;
                    if (activeSh != null) fallbackShapes.Add(activeSh);
                }
                catch { }

                if (fallbackShapes.Count == 0)
                {
                    statusMessage = "Select text or a photo shape on your CorelDRAW design first, then click + Add Field.";
                    return list;
                }
            }

            dynamic? nonNullSelRange = selRange;
            var totalSelected = selCount > 0 ? selCount : fallbackShapes.Count;
            var seen = new HashSet<int>();
            for (var i = 1; i <= totalSelected; i++)
            {
                dynamic? shape = null;
                try { shape = selCount > 0 ? nonNullSelRange!.Item(i) : fallbackShapes[i - 1]; } catch { continue; }
                if (shape == null) continue;

                var id = ReadInt(() => (int)shape.StaticID);
                if (id == 0 || !seen.Add(id)) continue;

                var name = ReadString(() => (string)(shape.Name ?? string.Empty));
                var type = ReadInt(() => (int)shape.Type);

                var xMm = ToMillimeters(doc, ReadDouble(() => (double)shape.LeftX) - pageLeftX);
                var yMm = ToMillimeters(doc, pageTopY - ReadDouble(() => (double)shape.TopY));
                var wMm = ToMillimeters(doc, ReadDouble(() => (double)shape.SizeWidth));
                var hMm = ToMillimeters(doc, ReadDouble(() => (double)shape.SizeHeight));

                if (type == CdrTextShape)
                {
                    ReadTextShapeProperties(
                        doc,
                        (object)shape,
                        xMm,
                        wMm,
                        pageWidthMm,
                        out string text,
                        out string font,
                        out double sizePt,
                        out bool bold,
                        out bool italic,
                        out string alignment,
                        out string colorHex,
                        out double outlineWidthMm,
                        out string outlineColorHex,
                        out bool outlineBehindFill,
                        out bool outlineScaleWithObject);

                    int? partialStart = null;
                    int? partialLen = null;
                    string? exactSelectedText = null;
                    try
                    {
                        var st = ReadInt(() => (int)shape.Text.Selection.Start, -1);
                        var en = ReadInt(() => (int)shape.Text.Selection.End, -1);
                        var selTxt = ReadString(() => (string)(shape.Text.Selection.Text ?? string.Empty));
                        if (st >= 0 && en > st && !string.IsNullOrWhiteSpace(selTxt))
                        {
                            partialStart = st;
                            partialLen = en - st;
                            exactSelectedText = selTxt;
                        }
                    }
                    catch
                    {
                    }

                    // Fallback: if clicking the in-process CorelDRAW Docker committed Text Tool edit mode and collapsed
                    // Selection to (0,0), reuse the sub-selection captured while the user was highlighting on canvas.
                    if (!partialStart.HasValue &&
                        cachedSubSelection != null &&
                        cachedSubSelection.ShapeStaticId == id &&
                        (DateTime.UtcNow - cachedSubSelection.CapturedAtUtc).TotalSeconds <= 20.0)
                    {
                        static string NormBreak(string s) => (s ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n").Replace('\u000b', '\n').Replace('\u0003', '\n');
                        if (string.Equals(NormBreak(cachedSubSelection.StoryText), NormBreak(text), StringComparison.Ordinal))
                        {
                            partialStart = cachedSubSelection.Start;
                            partialLen = cachedSubSelection.End - cachedSubSelection.Start;
                            exactSelectedText = cachedSubSelection.SelectedText;
                        }
                    }

                    var isInlinePrefixSplit = IdCardTemplateAnalyzer.SplitManualSelectionInline(
                        text,
                        partialStart,
                        partialLen,
                        out var prefixText,
                        out var suffixText,
                        out var labelPart,
                        out var valuePart,
                        out var inlineLineIdx,
                        out var totalLines,
                        exactSelectedText);

                    string key;
                    string valType;
                    string inferredTag;
                    if (isInlinePrefixSplit)
                    {
                        if (valuePart.StartsWith("@", StringComparison.Ordinal) ||
                            valuePart.StartsWith("#", StringComparison.Ordinal))
                        {
                            inferredTag = IdCardTemplateAnalyzer.InferTagForManualSelection(
                                labelPart,
                                valuePart,
                                out key,
                                out valType);
                        }
                        else if (!string.IsNullOrWhiteSpace(labelPart))
                        {
                            inferredTag = IdCardTemplateAnalyzer.NormalizePlaceholderFromLabel(
                                labelPart,
                                out key,
                                out valType);
                        }
                        else
                        {
                            inferredTag = IdCardTemplateAnalyzer.InferTagForManualSelection(
                                name,
                                valuePart,
                                out key,
                                out valType);
                        }
                    }
                    else
                    {
                        inferredTag = IdCardTemplateAnalyzer.InferTagForManualSelection(
                            name,
                            text,
                            out key,
                            out valType);
                    }

                    var isMultiLinePartial = isInlinePrefixSplit && totalLines > 1;
                    var itemLineH = isMultiLinePartial ? Math.Max(2.5, hMm / totalLines) : hMm;
                    var itemY = isMultiLinePartial ? yMm + inlineLineIdx * itemLineH : yMm;

                    var item = new IdCardFieldPlanItem
                    {
                        PageIndex = pageIndex,
                        ShapeStaticId = id,
                        ShapeName = name,
                        Role = IdCardItemRole.DynamicValue,
                        Key = key,
                        Placeholder = inferredTag,
                        Label = isInlinePrefixSplit && !string.IsNullOrWhiteSpace(labelPart)
                            ? labelPart
                            : (string.IsNullOrWhiteSpace(name) ? $"Added #{id}" : name),
                        ValueType = valType,
                        PairingMode = isInlinePrefixSplit ? "inline_key_value" : "manual_selection",
                        OriginalText = text,
                        SampleValue = isInlinePrefixSplit ? valuePart : text.Trim(),
                        IsInlineKeyValuePart = isInlinePrefixSplit,
                        PrefixText = isInlinePrefixSplit ? prefixText : string.Empty,
                        SuffixText = isInlinePrefixSplit ? suffixText : string.Empty,
                        InlineLineStart = isInlinePrefixSplit ? inlineLineIdx : 0,
                        InlineLineCount = 1,
                        XMm = xMm,
                        YMm = itemY,
                        WidthMm = wMm,
                        HeightMm = itemLineH,
                        Alignment = alignment,
                        Font = font,
                        SizePt = sizePt,
                        Bold = bold,
                        Italic = italic,
                        ColorHex = colorHex,
                        OutlineWidthMm = outlineWidthMm,
                        OutlineColorHex = outlineColorHex,
                        OutlineBehindFill = outlineBehindFill,
                        OutlineScaleWithObject = outlineScaleWithObject
                    };
                    PopulateMixedSegmentFonts(shape, text, item);
                    list.Add(item);
                }
                else
                {
                    var mappedType = MapGraphicShapeType(type);
                    list.Add(new IdCardFieldPlanItem
                    {
                        PageIndex = pageIndex,
                        ShapeStaticId = id,
                        ShapeName = string.IsNullOrWhiteSpace(name) ? "Photo Frame" : name,
                        Role = IdCardItemRole.PhotoFrame,
                        Key = "photo",
                        Placeholder = "@Photo",
                        Label = mappedType,
                        ValueType = "image",
                        PairingMode = "manual_selection",
                        XMm = xMm,
                        YMm = yMm,
                        WidthMm = wMm,
                        HeightMm = hMm,
                        ColorHex = ReadShapeRgbHex(shape)
                    });
                }
            }

            statusMessage = list.Count > 0
                ? $"Captured {list.Count} selected object(s)."
                : "No supported objects found in selection.";
            return list;
        }
        catch (Exception ex)
        {
            statusMessage = $"Selection error: {ex.Message}";
            return list;
        }
    }

    public static IdCardExportResult GenerateIdCardTemplate(
        IdCardDocumentSnapshot snapshot,
        string outputDirectory,
        bool exportPdf,
        bool exportJson,
        bool stripDynamicInPdf,
        bool useMappingTagsInPdf)
    {
        var result = new IdCardExportResult();
        if (!exportPdf && !exportJson)
        {
            result.Message = "Select at least one output (PDF or JSON).";
            return result;
        }

        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            result.Message = "CorelDRAW is not running.";
            return result;
        }

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                result.Message = "No active document.";
                return result;
            }

            dynamic? activePage = doc.ActivePage;
            if (activePage == null)
            {
                result.Message = "No active page.";
                return result;
            }

            IdCardTemplateAnalyzer.RebalanceAfterOverrides(snapshot.Plan);

            var outDir = string.IsNullOrWhiteSpace(outputDirectory)
                ? ReadDefaultOutputDir(doc)
                : outputDirectory.Trim();
            Directory.CreateDirectory(outDir);

            var pdfPath = Path.Combine(outDir, $"{snapshot.BaseName}_Template.pdf");
            var jsonPath = Path.Combine(outDir, $"{snapshot.BaseName}_Fields.json");

            if (exportJson)
            {
                var json = IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(snapshot.Plan);
                File.WriteAllText(jsonPath, json, new UTF8Encoding(false));
                result.JsonPath = jsonPath;
            }

            if (exportPdf)
            {
                var shouldMutatePdf = stripDynamicInPdf || useMappingTagsInPdf;
                var dirtyTempMutations = false;

                if (shouldMutatePdf)
                {
                    doc.BeginCommandGroup("CorelMate: Temporary ID Card Template Export");
                    try
                    {
                        dirtyTempMutations = ApplyTemporaryTemplateMutations(activePage, snapshot.Plan, useMappingTagsInPdf);
                    }
                    finally
                    {
                        doc.EndCommandGroup();
                    }
                }

                try
                {
                    dynamic pdf = doc.PDFSettings;
                    pdf.Reset();
                    pdf.PublishRange = PdfCurrentPage;
                    pdf.PageRange = snapshot.Plan.PageIndex.ToString(CultureInfo.InvariantCulture);
                    pdf.ColorMode = PdfColorNative;
                    pdf.TextAsCurves = false;
                    pdf.EmbedBaseFonts = true;
                    pdf.EmbedFonts = true;
                    pdf.Linearize = false;
                    doc.PublishToPDF(pdfPath);
                    result.PdfPath = pdfPath;
                }
                finally
                {
                    if (dirtyTempMutations)
                    {
                        try { doc.Undo(); } catch { }
                        try { app.Refresh(); } catch { }
                    }
                }
            }

            result.Success = true;
            result.FieldCount = snapshot.Plan.DynamicFields.Count;
            var pdfKind = useMappingTagsInPdf ? "Tagged PDF" : (stripDynamicInPdf ? "Clean Empty PDF" : "PDF");
            result.Message = $"Generated {(exportPdf ? pdfKind + (exportJson ? " + " : string.Empty) : string.Empty)}{(exportJson ? "PrintFlow JSON" : string.Empty)} ({result.FieldCount} dynamic field(s)).";
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Template generation failed: {ex.Message}";
            return result;
        }
    }

    public static int DetectHostCdrMajorVersion()
    {
        try
        {
            var procs = Process.GetProcessesByName("CorelDRW");
            if (procs.Length > 0)
            {
                var major = procs[0].MainModule?.FileVersionInfo.ProductMajorPart ?? 27;
                return Math.Max(19, Math.Min(27, major));
            }
        }
        catch
        {
        }
        return 27;
    }

    public static bool PrepareTemplateForCorelMeet(
        IdCardDocumentSnapshot snapshot,
        string outputDirectory,
        out string templateJsonPath,
        out string backgroundCdrPath,
        out string outputCdrPath,
        out int pageIndex,
        out string errorMessage)
    {
        templateJsonPath = string.Empty;
        backgroundCdrPath = string.Empty;
        outputCdrPath = string.Empty;
        pageIndex = Math.Max(1, snapshot.Plan.PageIndex);
        errorMessage = string.Empty;

        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            errorMessage = "CorelDRAW is not running.";
            return false;
        }

        dynamic? doc = null;
        var wasDirty = true;
        var tempMutationsApplied = false;
        try
        {
            doc = app.ActiveDocument;
            if (doc == null)
            {
                errorMessage = "No active document.";
                return false;
            }
            dynamic? activePage = doc.ActivePage;
            if (activePage == null)
            {
                errorMessage = "No active page.";
                return false;
            }

            wasDirty = ReadBool(() => (bool)doc.Dirty, true);
            var origFullPath = ReadString(() => (string)(doc.FullFileName ?? string.Empty));
            var origDocName = ReadString(() => (string)(doc.Name ?? string.Empty));
            var pageWidthRaw = ReadDouble(() => (double)activePage.SizeWidth);
            var pageHeightRaw = ReadDouble(() => (double)activePage.SizeHeight);
            var sourceUnit = ReadInt(() => (int)doc.Unit, 3);
            IdCardTemplateAnalyzer.RebalanceAfterOverrides(snapshot.Plan);

            var outDir = string.IsNullOrWhiteSpace(outputDirectory)
                ? ReadDefaultOutputDir(doc)
                : outputDirectory.Trim();
            Directory.CreateDirectory(outDir);

            templateJsonPath = Path.Combine(outDir, $"{snapshot.BaseName}_Fields.json");
            var workDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CorelMeet",
                "staging");
            Directory.CreateDirectory(workDir);
            backgroundCdrPath = Path.Combine(workDir, $"{snapshot.BaseName}_Background_{DateTime.Now:yyyyMMddHHmmss}.cdr");
            outputCdrPath = Path.Combine(outDir, $"{snapshot.BaseName}_Merged.cdr");
            if (File.Exists(outputCdrPath))
            {
                outputCdrPath = Path.Combine(outDir, $"{snapshot.BaseName}_Merged_{DateTime.Now:HHmmss}.cdr");
            }

            doc.BeginCommandGroup("CorelMate: Temporary Background Capture");
            try
            {
                MeasureExactTextAnchorsInCommandGroup(doc, activePage, snapshot.Plan);
                var json = IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(snapshot.Plan);
                File.WriteAllText(templateJsonPath, json, new UTF8Encoding(false));

                tempMutationsApplied = ApplyTemporaryTemplateMutations(activePage, snapshot.Plan, useMappingTagsInPdf: false);
                // Convert every remaining static text shape on the template page to curves
                // so static typography never alters fonts/glyphs in the generated background.
                var bgCurvesConverted = 0;
                var bgCurvesSkipped = 0;
                ConvertTextInRangeRecursive(
                    (object)activePage.Shapes.All(),
                    true,
                    ref bgCurvesConverted,
                    ref bgCurvesSkipped,
                    new HashSet<int>());
                if (bgCurvesConverted > 0)
                {
                    tempMutationsApplied = true;
                }
            }
            finally
            {
                doc.EndCommandGroup();
            }

            // Copy mutated printable background shapes into a clean standalone document before Undo(),
            // because SaveAsCopy on an active CorelDRAW document can miss uncommitted command-group edits
            // and collide with the open original document if reopened in the same session.
            dynamic? bgCaptureDoc = null;
            var copiedToBgDoc = false;
            try
            {
                dynamic? printableRange = BuildPrintableLocalShapeRange((object)app, (object)activePage);
                bgCaptureDoc = app.CreateDocument();
                if (bgCaptureDoc != null)
                {
                    dynamic nonNullBgDoc = bgCaptureDoc;
                    try { nonNullBgDoc.Unit = sourceUnit; } catch { }
                    try { nonNullBgDoc.ActivePage.SetSize(pageWidthRaw, pageHeightRaw); } catch { }
                    if (printableRange != null)
                    {
                        dynamic nonNullRange = printableRange;
                        if (ReadInt(() => (int)nonNullRange.Count, 0) > 0)
                        {
                            nonNullRange.Copy();
                            try { nonNullBgDoc.ActiveLayer.Paste(); } catch { }
                        }
                    }

                    dynamic saveOpts = app.CreateStructSaveAsOptions();
                    nonNullBgDoc.SaveAs(backgroundCdrPath, saveOpts);
                    copiedToBgDoc = File.Exists(backgroundCdrPath);
                }
            }
            finally
            {
                if (bgCaptureDoc is not null)
                {
                    try { bgCaptureDoc!.Dirty = false; } catch { }
                    try { bgCaptureDoc!.Close(); } catch { }
                }
                try { doc.Activate(); } catch { }
                if (string.IsNullOrWhiteSpace(origFullPath) && !string.IsNullOrWhiteSpace(origDocName))
                {
                    try { doc.Name = origDocName; } catch { }
                }
            }

            return copiedToBgDoc;
        }
        catch (Exception ex)
        {
            errorMessage = $"Template preparation failed: {ex.Message}";
            return false;
        }
        finally
        {
            if (tempMutationsApplied && doc is not null)
            {
                try { doc!.Undo(); } catch { }
                if (!wasDirty)
                {
                    try { doc!.Dirty = false; } catch { }
                }
            }
            try { app.Refresh(); } catch { }
        }
    }

    public static void UpdateShapeAlignment(int pageIndex, int staticId, string alignment)
    {
        if (staticId <= 0) return;
        var app = TryConnectRunningCorelDraw();
        if (app == null) return;

        dynamic? doc = null;
        var commandGroupStarted = false;
        try
        {
            dynamic? activeDoc = app.ActiveDocument;
            if (activeDoc is null) return;
            doc = activeDoc;
            dynamic? page = pageIndex >= 1 ? activeDoc!.Pages.Item(pageIndex) : activeDoc!.ActivePage;
            if (page is null) return;

            object? shapeObj = FindShapeByStaticIdRecursive(page!.Shapes.All(), staticId, new HashSet<int>());
            if (shapeObj == null) return;
            dynamic shape = shapeObj;
            if (ReadInt(() => (int)shape.Type) != CdrTextShape) return;

            var cdrAlign = (alignment ?? "left").Trim().ToLowerInvariant() switch
            {
                "center" => 3,
                "right" => 2,
                "justify" => 4,
                _ => 1
            };
            if (ReadInt(() => (int)shape.Text.Story.Alignment, 0) == cdrAlign) return;

            activeDoc!.BeginCommandGroup("CorelMate: Update Alignment");
            commandGroupStarted = true;
            shape.Text.Story.Alignment = cdrAlign;
        }
        catch
        {
        }
        finally
        {
            if (commandGroupStarted && doc is not null)
            {
                try { doc!.EndCommandGroup(); } catch { }
            }
            try { app.Refresh(); } catch { }
        }
    }

    public static bool OpenMergedDocumentSafely(string outputCdrPath, out string message) =>
        OpenMergedDocumentSafely(outputCdrPath, null, 1, out message);

    public static bool OpenMergedDocumentSafely(
        string outputCdrPath,
        string? nativeBackgroundCdrPath,
        int backgroundPageIndex,
        out string message)
    {
        message = string.Empty;
        if (string.IsNullOrWhiteSpace(outputCdrPath) || !File.Exists(outputCdrPath))
        {
            message = "Merged CDR output file was not created.";
            return false;
        }

        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            message = "CorelDRAW is not running.";
            return false;
        }

        dynamic? mergedDoc = null;
        dynamic? bgDoc = null;
        var optimizationSet = false;
        var copiedBg = false;
        try
        {
            mergedDoc = app.OpenDocument(outputCdrPath);
            if (mergedDoc == null)
            {
                message = $"CorelDRAW could not open '{Path.GetFileName(outputCdrPath)}'.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(nativeBackgroundCdrPath) && File.Exists(nativeBackgroundCdrPath))
            {
                try
                {
                    bgDoc = app.OpenDocument(nativeBackgroundCdrPath);
                    if (bgDoc != null)
                    {
                        dynamic nonNullBgDoc = bgDoc;
                        var bgTotal = ReadInt(() => (int)nonNullBgDoc.Pages.Count, 1);
                        var targetBgPageIdx = Math.Max(1, Math.Min(backgroundPageIndex, bgTotal));
                        dynamic bgPage = nonNullBgDoc.Pages.Item(targetBgPageIdx);
                        dynamic? bgRange = BuildPrintableLocalShapeRange((object)app, (object)bgPage);
                        if (bgRange != null)
                        {
                            dynamic nonNullBgRange = bgRange;
                            if (ReadInt(() => (int)nonNullBgRange.Count, 0) > 0)
                            {
                                nonNullBgRange.Copy();
                                copiedBg = true;
                            }
                        }
                    }
                }
                catch
                {
                    copiedBg = false;
                }
            }

            try
            {
                try
                {
                    app.Optimization = true;
                    optimizationSet = true;
                }
                catch
                {
                }

                dynamic pages = mergedDoc.Pages;
                var total = ReadInt(() => (int)pages.Count, 0);
                for (var i = 1; i <= total; i++)
                {
                    dynamic? p = null;
                    try { p = pages.Item(i); } catch { continue; }
                    if (p == null) continue;

                    try { p!.Activate(); } catch { }

                    dynamic? bgLayer = null;
                    dynamic? fgLayer = null;
                    try
                    {
                        dynamic layers = p!.Layers;
                        var lc = ReadInt(() => (int)layers.Count, 0);
                        for (var li = 1; li <= lc; li++)
                        {
                            dynamic l = layers.Item(li);
                            var lname = ReadString(() => (string)(l.Name ?? string.Empty));
                            if (string.Equals(lname, "Background", StringComparison.OrdinalIgnoreCase)) bgLayer = l;
                            else if (string.Equals(lname, "Merged Fields", StringComparison.OrdinalIgnoreCase)) fgLayer = l;
                        }

                        if (bgLayer is null)
                        {
                            try { bgLayer = p!.CreateLayer("Background"); } catch { }
                        }

                        if (copiedBg && bgLayer is not null)
                        {
                            try
                            {
                                dynamic bg = bgLayer;
                                bg.Activate();
                                bg.Paste();
                            }
                            catch
                            {
                            }
                        }

                        if (bgLayer is not null && fgLayer is not null)
                        {
                            dynamic bg = bgLayer;
                            dynamic fg = fgLayer;
                            bg.MoveBelow(fg);
                        }

                        if (fgLayer is not null)
                        {
                            try
                            {
                                dynamic fg = fgLayer;
                                fg.Activate();
                            }
                            catch
                            {
                            }
                        }
                    }
                    catch { }
                }

                if (bgDoc is not null)
                {
                    try { bgDoc!.Dirty = false; } catch { }
                    try { bgDoc!.Close(); } catch { }
                    bgDoc = null;
                }

                if (total >= 1)
                {
                    try { mergedDoc.Pages.Item(1).Activate(); } catch { }
                }

                if (copiedBg)
                {
                    try { mergedDoc.Save(); } catch { }
                }
                try { mergedDoc.Dirty = false; } catch { }
            }
            catch { }

            if (optimizationSet)
            {
                try { app.Optimization = false; } catch { }
                optimizationSet = false;
            }
            try { app.Refresh(); } catch { }

            var pageCount = ReadInt(() => (int)mergedDoc.Pages.Count, 1);
            message = copiedBg
                ? $"Opened {Path.GetFileName(outputCdrPath)} ({pageCount} page(s), curved background & shadows preserved)."
                : $"Opened {Path.GetFileName(outputCdrPath)} in CorelDRAW ({pageCount} page(s), text on top).";
            return true;
        }
        catch (Exception ex)
        {
            message = $"Failed to open merged CDR: {ex.Message}";
            return false;
        }
        finally
        {
            if (bgDoc is not null)
            {
                try { bgDoc!.Dirty = false; } catch { }
                try { bgDoc!.Close(); } catch { }
            }
            if (optimizationSet)
            {
                try { app.Optimization = false; } catch { }
            }
        }
    }

    private static IdCardPageAnalysisInput CollectPageAnalysisInput(
        dynamic doc,
        dynamic page,
        string docBaseName,
        int pageIndex)
    {
        var pageWidthMm = ToMillimeters(doc, ReadDouble(() => (double)page.SizeWidth));
        var pageHeightMm = ToMillimeters(doc, ReadDouble(() => (double)page.SizeHeight));
        var pageLeftX = ReadDouble(() => (double)page.LeftX);
        var pageTopY = ReadDouble(() => (double)page.TopY);

        var input = new IdCardPageAnalysisInput
        {
            DocumentName = docBaseName,
            PageIndex = pageIndex,
            PageWidthMm = pageWidthMm,
            PageHeightMm = pageHeightMm
        };

        var shapes = new List<(dynamic Shape, int ParentGroupId)>();
        CollectAllPageShapesWithParentRecursive(page.Shapes.All(), 0, shapes, new HashSet<int>());

        foreach (var (shape, parentGroupId) in shapes)
        {
            var id = ReadInt(() => (int)shape.StaticID);
            if (id == 0) continue;

            var name = ReadString(() => (string)(shape.Name ?? string.Empty));
            var shapeType = ReadInt(() => (int)shape.Type);

            var leftX = ReadDouble(() => (double)shape.LeftX);
            var topY = ReadDouble(() => (double)shape.TopY);
            var xMm = ToMillimeters(doc, leftX - pageLeftX);
            var yMm = ToMillimeters(doc, pageTopY - topY);
            var wMm = ToMillimeters(doc, ReadDouble(() => (double)shape.SizeWidth));
            var hMm = ToMillimeters(doc, ReadDouble(() => (double)shape.SizeHeight));

            if (shapeType == CdrTextShape)
            {
                ReadTextShapeProperties(
                    doc,
                    (object)shape,
                    xMm,
                    wMm,
                    pageWidthMm,
                    out string text,
                    out string font,
                    out double sizePt,
                    out bool bold,
                    out bool italic,
                    out string alignment,
                    out string colorHex,
                    out double outlineWidthMm,
                    out string outlineColorHex,
                    out bool outlineBehindFill,
                    out bool outlineScaleWithObject);

                input.TextShapes.Add(new IdCardTextShapeInput
                {
                    PageIndex = pageIndex,
                    StaticId = id,
                    Name = name,
                    Text = text,
                    Font = font,
                    SizePt = sizePt,
                    Bold = bold,
                    Italic = italic,
                    Alignment = alignment,
                    ColorHex = colorHex,
                    OutlineWidthMm = outlineWidthMm,
                    OutlineColorHex = outlineColorHex,
                    OutlineBehindFill = outlineBehindFill,
                    OutlineScaleWithObject = outlineScaleWithObject,
                    XMm = xMm,
                    YMm = yMm,
                    WidthMm = wMm,
                    HeightMm = hMm
                });
                continue;
            }

            if (shapeType == CdrGroupShape)
            {
                // Groups only contribute sample portrait group bounds inside photo slot
                input.GraphicShapes.Add(new IdCardGraphicShapeInput
                {
                    PageIndex = pageIndex,
                    StaticId = id,
                    ParentGroupStaticId = parentGroupId,
                    Name = name,
                    ShapeType = "group",
                    XMm = xMm,
                    YMm = yMm,
                    WidthMm = wMm,
                    HeightMm = hMm
                });
                continue;
            }

            var hasPowerClip = false;
            try { hasPowerClip = shape.PowerClip != null; } catch { }

            var hasOutline = false;
            var borderColor = "#000000";
            var borderWidthMm = 0.0;
            try
            {
                if ((int)shape.Outline.Type != CdrNoOutline)
                {
                    hasOutline = true;
                    borderWidthMm = ToMillimeters(doc, ReadDouble(() => (double)shape.Outline.Width));
                    borderColor = ReadColorRgbHex(shape.Outline.Color);
                }
            }
            catch { }

            var hasFill = false;
            try { hasFill = (int)shape.Fill.Type != CdrNoFill; } catch { }

            double cornerRadiusMm = 0;
            var mappedType = MapGraphicShapeType(shapeType);
            if (shapeType == CdrRectangleShape)
            {
                try
                {
                    var r = ToMillimeters(doc, ReadDouble(() => (double)shape.Rectangle.RadiusUpperLeft));
                    if (r > 0.1)
                    {
                        cornerRadiusMm = r;
                        mappedType = "roundedRectangle";
                    }
                }
                catch { }
            }

            input.GraphicShapes.Add(new IdCardGraphicShapeInput
            {
                PageIndex = pageIndex,
                StaticId = id,
                ParentGroupStaticId = parentGroupId,
                Name = name,
                ShapeType = mappedType,
                HasPowerClip = hasPowerClip,
                HasOutline = hasOutline,
                BorderColorHex = borderColor,
                BorderWidthMm = borderWidthMm,
                CornerRadiusMm = cornerRadiusMm,
                HasFill = hasFill,
                FillColorHex = hasFill ? ReadShapeRgbHex(shape) : string.Empty,
                XMm = xMm,
                YMm = yMm,
                WidthMm = wMm,
                HeightMm = hMm
            });
        }

        return input;
    }

    private static void MeasureExactTextAnchorsInCommandGroup(
        dynamic doc,
        dynamic page,
        IdCardTemplatePlan plan)
    {
        if (plan.DynamicFields.Count == 0) return;

        var pageLeftX = ReadDouble(() => (double)page.LeftX);
        var pageTopY = ReadDouble(() => (double)page.TopY);
        var pageWidthMm = ToMillimeters(doc, ReadDouble(() => (double)page.SizeWidth));

        var byShape = new Dictionary<int, List<IdCardFieldPlanItem>>();
        foreach (var field in plan.DynamicFields)
        {
            if (field.ShapeStaticId <= 0) continue;
            if (!byShape.TryGetValue(field.ShapeStaticId, out var list))
            {
                list = new List<IdCardFieldPlanItem>();
                byShape[field.ShapeStaticId] = list;
            }
            list.Add(field);
        }

        foreach (var kvp in byShape)
        {
            var foundShape = FindShapeByStaticIdRecursive(page.Shapes.All(), kvp.Key, new HashSet<int>());
            if (foundShape == null) continue;
            dynamic shape = foundShape;
            if (ReadInt(() => (int)shape.Type) != CdrTextShape) continue;

            // Skip baseline probing for Paragraph text frames where TopY is the frame edge rather than glyph ascender.
            if (ReadInt(() => (int)shape.Text.Type, 0) != 0) continue;

            dynamic? dup = null;
            try
            {
                try { if ((bool)shape.Locked) shape.Locked = false; } catch { }
                var storyText = ReadString(() => (string)(shape.Text.Story.Text ?? string.Empty))
                    .Replace('\u000b', '\r').Replace('\u0003', '\r');
                foreach (var f in kvp.Value)
                {
                    PopulateMixedSegmentFonts(shape, storyText, f);
                }

                var shapeLeftX = ReadDouble(() => (double)shape.LeftX);
                var shapeRightX = ReadDouble(() => (double)shape.RightX);
                var shapeCenterX = ReadDouble(() => (double)shape.CenterX);

                dup = shape.Duplicate();
                if (dup == null) continue;
                dynamic nonNullDup = dup;
                // Using Arial "H" isolates true baseline Y=0 without legacy/Devanagari glyph overhangs.
                nonNullDup.Text.Story.Font = "Arial";
                nonNullDup.Text.Story.Text = "H";
                var line1BottomY = ReadDouble(() => (double)nonNullDup.BottomY);
                var line1BaseMm = ToMillimeters(doc, pageTopY - line1BottomY);

                var needsLineStep = kvp.Value.Exists(f => f.InlineLineStart > 0);
                var lineStepMm = 0.0;
                if (needsLineStep)
                {
                    nonNullDup.Text.Story.Text = "H\rH";
                    var line2BottomY = ReadDouble(() => (double)nonNullDup.BottomY);
                    var step = ToMillimeters(doc, line1BottomY - line2BottomY);
                    if (step > 0.4) lineStepMm = step;
                }

                nonNullDup.Delete();
                dup = null;

                foreach (var f in kvp.Value)
                {
                    f.BaselineYMm = line1BaseMm + (needsLineStep ? f.InlineLineStart * lineStepMm : 0.0);
                    var alignNorm = (f.Alignment ?? "left").Trim().ToLowerInvariant();
                    if (alignNorm == "center" && pageWidthMm > 10.0)
                    {
                        f.AnchorXMm = ToMillimeters(doc, shapeCenterX - pageLeftX);
                    }
                    else if (alignNorm == "right")
                    {
                        f.AnchorXMm = ToMillimeters(doc, shapeRightX - pageLeftX);
                    }
                    else
                    {
                        f.AnchorXMm = ToMillimeters(doc, shapeLeftX - pageLeftX);
                    }
                }
            }
            catch
            {
                if (dup is not null)
                {
                    try { dup!.Delete(); } catch { }
                }
            }
        }
    }

    private static bool ApplyTemporaryTemplateMutations(
        dynamic page,
        IdCardTemplatePlan plan,
        bool useMappingTagsInPdf)
    {
        var anyMutation = false;

        // 1. Strip sample photo inside PowerClip container if PhotoSlot has PowerClip
        if (plan.PhotoSlot.Found && plan.PhotoSlot.HasPowerClip)
        {
            var frameShape = FindShapeByStaticIdRecursive(page.Shapes.All(), plan.PhotoSlot.ShapeStaticId, new HashSet<int>());
            if (frameShape != null)
            {
                try
                {
                    dynamic? pcObj = frameShape.PowerClip;
                    if (pcObj != null)
                    {
                        dynamic pc = pcObj;
                        if ((int)pc.Shapes.Count > 0)
                        {
                            pc.EnterEditMode();
                            try
                            {
                                while ((int)pc.Shapes.Count > 0)
                                {
                                    dynamic child = pc.Shapes(1);
                                    try { if ((bool)child.Locked) child.Locked = false; } catch { }
                                    child.Delete();
                                    anyMutation = true;
                                }
                            }
                            finally
                            {
                                pc.LeaveEditMode();
                            }
                        }
                    }
                }
                catch { }
            }
        }

        // 2. Delete standalone sample bitmap / vector portrait objects overlapping photo frame
        if (plan.PhotoSlot.Found && plan.PhotoSlot.SampleContentShapeIds.Count > 0)
        {
            foreach (var sampleId in plan.PhotoSlot.SampleContentShapeIds)
            {
                var sampleShape = FindShapeByStaticIdRecursive(page.Shapes.All(), sampleId, new HashSet<int>());
                if (sampleShape == null) continue;
                try
                {
                    try { if ((bool)sampleShape.Locked) sampleShape.Locked = false; } catch { }
                    sampleShape.Delete();
                    anyMutation = true;
                }
                catch { }
            }
        }

        // 3. Process dynamic fields grouped by ShapeStaticId
        var byShape = new Dictionary<int, List<IdCardFieldPlanItem>>();
        foreach (var field in plan.DynamicFields)
        {
            if (field.ShapeStaticId <= 0) continue;
            if (!byShape.TryGetValue(field.ShapeStaticId, out var list))
            {
                list = new List<IdCardFieldPlanItem>();
                byShape[field.ShapeStaticId] = list;
            }
            list.Add(field);
        }

        foreach (var kvp in byShape)
        {
            var shape = FindShapeByStaticIdRecursive(page.Shapes.All(), kvp.Key, new HashSet<int>());
            if (shape == null) continue;

            try { if ((bool)shape.Locked) shape.Locked = false; } catch { }

            var itemsForShape = kvp.Value;
            if (itemsForShape.Exists(f => f.IsInlineKeyValuePart))
            {
                var origStoryText = ReadString(() => (string)(shape.Text.Story.Text ?? string.Empty));
                var isSingleLineShape = origStoryText
                    .Replace("\r\n", "\n")
                    .Replace("\r", "\n")
                    .Replace('\u000b', '\n')
                    .Replace('\u0003', '\n')
                    .TrimEnd('\n')
                    .IndexOf('\n') < 0;
                if (!useMappingTagsInPdf &&
                    isSingleLineShape &&
                    itemsForShape.Count == 1 &&
                    (!string.IsNullOrEmpty(itemsForShape[0].PrefixText) || !string.IsNullOrEmpty(itemsForShape[0].SuffixText)))
                {
                    // Single-line inline fields render "prefix + value + suffix" together in CorelMeet; remove original shape cleanly.
                    shape.Delete();
                    anyMutation = true;
                }
                else
                {
                    var updatedText = BuildUpdatedInlineCompositeText(
                        origStoryText,
                        itemsForShape,
                        useMappingTagsInPdf);
                    ApplyPreservingFormatting(shape, updatedText, string.Empty);
                    anyMutation = true;
                }
            }
            else
            {
                var primary = itemsForShape[0];
                if (useMappingTagsInPdf)
                {
                    var tag = string.IsNullOrWhiteSpace(primary.Placeholder) ? "@Field" : primary.Placeholder;
                    ApplyPreservingFormatting(shape, tag, string.Empty);
                    anyMutation = true;
                }
                else
                {
                    shape.Delete();
                    anyMutation = true;
                }
            }
        }

        return anyMutation;
    }

    private static string BuildUpdatedInlineCompositeText(
        string originalStoryText,
        List<IdCardFieldPlanItem> inlineItems,
        bool useMappingTagsInPdf)
    {
        var sep = originalStoryText.Contains("\r\n") ? "\r\n" :
                  originalStoryText.Contains("\r") ? "\r" : "\n";
        var lines = originalStoryText
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Replace('\u000b', '\n')
            .Replace('\u0003', '\n')
            .Split('\n');

        var replacedLines = new List<string>(lines.Length);
        var skipUntilExclusive = -1;

        for (var i = 0; i < lines.Length; i++)
        {
            if (i < skipUntilExclusive)
            {
                continue;
            }

            var matchItem = inlineItems.Find(f => i >= f.InlineLineStart && i < f.InlineLineStart + f.InlineLineCount);
            if (matchItem == null)
            {
                replacedLines.Add(lines[i]);
                continue;
            }

            var line = lines[i];
            var delimIdx = line.IndexOf(':');
            var delimLen = 1;
            if (delimIdx < 0)
            {
                var dashIdx = line.IndexOf(" - ", StringComparison.Ordinal);
                if (dashIdx < 0) dashIdx = line.IndexOf(" – ", StringComparison.Ordinal);
                if (dashIdx >= 0)
                {
                    delimIdx = dashIdx;
                    delimLen = 3;
                }
            }

            if (!useMappingTagsInPdf &&
                (!string.IsNullOrEmpty(matchItem.PrefixText) || !string.IsNullOrEmpty(matchItem.SuffixText)))
            {
                // Multi-line shape where CorelMeet renders full line "Prefix + Value + Suffix":
                // replace this line with a blank spacer so vertical spacing of sibling lines stays exact.
                replacedLines.Add(" ");
                skipUntilExclusive = matchItem.InlineLineStart + matchItem.InlineLineCount;
            }
            else if (delimIdx >= 0)
            {
                var prefix = line.Substring(0, delimIdx + delimLen).TrimEnd();
                var replacement = useMappingTagsInPdf
                    ? " " + (string.IsNullOrWhiteSpace(matchItem.Placeholder) ? "@Field" : matchItem.Placeholder) +
                      (!string.IsNullOrEmpty(matchItem.SuffixText) ? matchItem.SuffixText : string.Empty)
                    : string.Empty;
                replacedLines.Add(prefix + replacement);
                skipUntilExclusive = matchItem.InlineLineStart + matchItem.InlineLineCount;
            }
            else if (!string.IsNullOrEmpty(matchItem.PrefixText) || !string.IsNullOrEmpty(matchItem.SuffixText))
            {
                var tag = useMappingTagsInPdf
                    ? (string.IsNullOrWhiteSpace(matchItem.Placeholder) ? "@Field" : matchItem.Placeholder)
                    : string.Empty;
                replacedLines.Add(matchItem.PrefixText + tag + matchItem.SuffixText);
                skipUntilExclusive = matchItem.InlineLineStart + matchItem.InlineLineCount;
            }
            else
            {
                replacedLines.Add(lines[i]);
            }
        }

        return string.Join(sep, replacedLines);
    }

    private static void CollectAllPageShapesWithParentRecursive(
        dynamic? range,
        int parentGroupId,
        List<(dynamic Shape, int ParentGroupId)> output,
        HashSet<int> visited)
    {
        if (range == null) return;

        int count;
        try { count = (int)range.Count; } catch { return; }

        for (var i = 1; i <= count; i++)
        {
            dynamic? shape = null;
            try { shape = range.Item(i); } catch { continue; }
            if (shape == null) continue;

            var id = ReadInt(() => (int)shape.StaticID);
            if (id != 0 && !visited.Add(id)) continue;

            var type = ReadInt(() => (int)shape.Type);
            output.Add((shape, parentGroupId));
            if (type == CdrGroupShape)
            {
                try { CollectAllPageShapesWithParentRecursive(shape.Shapes.All(), id, output, visited); } catch { }
            }
            try
            {
                dynamic? pc = shape.PowerClip;
                if (pc != null)
                {
                    CollectAllPageShapesWithParentRecursive(pc.Shapes.All(), id, output, visited);
                }
            }
            catch { }
        }
    }

    private static dynamic? FindShapeByStaticIdRecursive(dynamic? range, int staticId, HashSet<int> visited)
    {
        if (range == null) return null;
        int count;
        try { count = (int)range.Count; } catch { return null; }

        for (var i = 1; i <= count; i++)
        {
            dynamic? shape = null;
            try { shape = range.Item(i); } catch { continue; }
            if (shape == null) continue;

            var id = ReadInt(() => (int)shape.StaticID);
            if (id != 0 && !visited.Add(id)) continue;
            if (id == staticId) return shape;

            var type = ReadInt(() => (int)shape.Type);
            if (type == CdrGroupShape)
            {
                try
                {
                    var found = FindShapeByStaticIdRecursive(shape.Shapes.All(), staticId, visited);
                    if (found != null) return found;
                }
                catch { }
            }
            try
            {
                dynamic? pc = shape.PowerClip;
                if (pc != null)
                {
                    var foundPc = FindShapeByStaticIdRecursive(pc.Shapes.All(), staticId, visited);
                    if (foundPc != null) return foundPc;
                }
            }
            catch { }
        }

        return null;
    }

    private static string MapGraphicShapeType(int cdrShapeType) => cdrShapeType switch
    {
        CdrRectangleShape => "rectangle",
        CdrEllipseShape => "ellipse",
        CdrPolygonShape => "polygon",
        CdrCurveShape => "curve",
        CdrBitmapShape => "bitmap",
        _ => "custom"
    };

    private static string MapAlignmentName(int cdrAlignment) => cdrAlignment switch
    {
        2 => "right",
        3 => "center",
        4 => "justify",
        5 => "justify",
        _ => "left"
    };

    private static void ReadTextShapeProperties(
        dynamic doc,
        object shapeObj,
        double xMm,
        double wMm,
        double pageWidthMm,
        out string text,
        out string font,
        out double sizePt,
        out bool bold,
        out bool italic,
        out string alignment,
        out string colorHex,
        out double outlineWidthMm,
        out string outlineColorHex,
        out bool outlineBehindFill,
        out bool outlineScaleWithObject)
    {
        dynamic shape = shapeObj;
        text = ReadString(() => (string)(shape.Text.Story.Text ?? string.Empty))
            .Replace('\u000b', '\r').Replace('\u0003', '\r');

        font = ReadString(() => (string)(shape.Text.Story.Font ?? string.Empty));
        if (string.IsNullOrWhiteSpace(font))
        {
            font = ResolveMixedRunFont(shape, text);
        }

        sizePt = ReadDouble(() => (double)shape.Text.Story.Size, 0.0);
        if (sizePt <= 0.1 || sizePt > 1000.0)
        {
            sizePt = ReadDouble(() => (double)shape.Text.Story.Runs.Item(1).Size, 0.0);
        }
        if (sizePt <= 0.1 || sizePt > 1000.0)
        {
            ReadCharacterRangeFontAndSize((object)shape, 1, Math.Max(1, text.Length), out string chFont, out double chSize);
            if (string.IsNullOrWhiteSpace(font) && !string.IsNullOrWhiteSpace(chFont)) font = chFont;
            if (chSize > 0.1 && chSize <= 1000.0) sizePt = chSize;
        }
        if (sizePt <= 0.1 || sizePt > 1000.0) sizePt = 10.0;

        bold = ReadBool(() => (bool)shape.Text.Story.Bold);
        if (!bold) bold = ReadBool(() => (bool)shape.Text.Story.Runs.Item(1).Bold);

        italic = ReadBool(() => (bool)shape.Text.Story.Italic);
        if (!italic) italic = ReadBool(() => (bool)shape.Text.Story.Runs.Item(1).Italic);

        var alignInt = ReadInt(() => (int)shape.Text.Story.Alignment, 0);
        if (alignInt == 0)
        {
            alignInt = ReadInt(() => (int)shape.Text.AlignProperties.Alignment, 0);
        }
        if (alignInt == 0 && pageWidthMm > 10.0)
        {
            // CorelDRAW artistic text often has cdrNoAlignment (0); preserve visual center if horizontally centered on the card.
            var shapeCenterMm = xMm + wMm / 2.0;
            var pageCenterMm = pageWidthMm / 2.0;
            if (Math.Abs(shapeCenterMm - pageCenterMm) <= Math.Max(4.0, pageWidthMm * 0.14))
            {
                alignInt = 3;
            }
        }
        alignment = MapAlignmentName(alignInt);

        colorHex = ReadTextColorHex(shape);

        outlineWidthMm = 0.0;
        outlineColorHex = string.Empty;
        outlineBehindFill = false;
        outlineScaleWithObject = false;
        try
        {
            dynamic? outl = null;
            if (ReadInt(() => (int)shape.Outline.Type, CdrNoOutline) != CdrNoOutline)
            {
                outl = shape.Outline;
            }
            else if (ReadInt(() => (int)shape.Text.Story.Outline.Type, CdrNoOutline) != CdrNoOutline)
            {
                outl = shape.Text.Story.Outline;
            }

            if (outl != null)
            {
                var rawWidthMm = ToMillimeters(doc, ReadDouble(() => (double)outl.Width, 0.0));
                if (rawWidthMm > 0.001)
                {
                    outlineWidthMm = rawWidthMm;
                    outlineColorHex = ReadColorRgbHex(outl.Color);
                    outlineBehindFill = ReadBool(() => (bool)outl.BehindFill);
                    outlineScaleWithObject = ReadBool(() => (bool)outl.ScaleWithShape);
                }
            }
        }
        catch
        {
        }
    }

    private static string ResolveMixedRunFont(object shapeObj, string fullText)
    {
        dynamic shape = shapeObj;
        var fallback = ReadString(() => (string)(shape.Text.Story.Runs.Item(1).Font ?? string.Empty));
        if (string.IsNullOrWhiteSpace(fallback))
        {
            ReadCharacterRangeFontAndSize(shapeObj, 1, Math.Max(1, fullText.Length), out fallback, out _);
        }
        try
        {
            var runCount = ReadInt(() => (int)shape.Text.Story.Runs.Count, 0);
            if (runCount <= 1) return fallback;

            string? hindiFont = null;
            string? valueFont = null;
            var limit = Math.Min(runCount, 16);
            for (var i = 1; i <= limit; i++)
            {
                var rFont = ReadString(() => (string)(shape.Text.Story.Runs.Item(i).Font ?? string.Empty));
                var rText = ReadString(() => (string)(shape.Text.Story.Runs.Item(i).Text ?? string.Empty));
                if (string.IsNullOrWhiteSpace(rFont)) continue;

                if (rText.Any(c => c >= '\u0900' && c <= '\u097F') ||
                    rFont.IndexOf("Nirmala", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    rFont.IndexOf("Mangal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    rFont.IndexOf("Kruti", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    rFont.IndexOf("DevLys", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    rFont.IndexOf("Shree", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    rFont.IndexOf("Abbasi", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    rFont.IndexOf("Noto Sans Devanagari", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hindiFont = rFont;
                }
                if (!string.IsNullOrWhiteSpace(rText))
                {
                    valueFont = rFont;
                }
            }

            if (!string.IsNullOrWhiteSpace(hindiFont)) return hindiFont!;
            if (!string.IsNullOrWhiteSpace(valueFont)) return valueFont!;
        }
        catch
        {
        }

        return fallback;
    }

    private static void ReadCharacterRangeFontAndSize(
        object shapeObj,
        int start1Based,
        int end1Based,
        out string font,
        out double sizePt)
    {
        font = string.Empty;
        sizePt = 0.0;
        try
        {
            dynamic shape = shapeObj;
            dynamic chars = shape.Text.Story.Characters;
            var total = ReadInt(() => (int)chars.Count, 0);
            if (total <= 0) return;

            var sIdx = Math.Max(1, start1Based);
            var eIdx = Math.Min(total, Math.Max(sIdx, end1Based));
            var fallbackFont = string.Empty;
            var fallbackSize = 0.0;

            for (var i = sIdx; i <= eIdx; i++)
            {
                dynamic? ch = null;
                try { ch = chars.Item(i); } catch { continue; }
                if (ch == null) continue;

                var cText = ReadString(() => (string)(ch.Text ?? string.Empty));
                var cFont = ReadString(() => (string)(ch.Font ?? string.Empty));
                var cSize = ReadDouble(() => (double)ch.Size, 0.0);

                if (string.IsNullOrWhiteSpace(fallbackFont) && !string.IsNullOrWhiteSpace(cFont)) fallbackFont = cFont;
                if (fallbackSize <= 0.1 && cSize > 0.1 && cSize <= 1000.0) fallbackSize = cSize;

                if (!string.IsNullOrWhiteSpace(cText) && !string.IsNullOrWhiteSpace(cFont))
                {
                    font = cFont;
                    sizePt = cSize > 0.1 && cSize <= 1000.0 ? cSize : fallbackSize;
                    return;
                }
            }

            font = fallbackFont;
            sizePt = fallbackSize;
        }
        catch
        {
        }
    }

    private static void PopulateMixedSegmentFonts(object shapeObj, string storyText, IdCardFieldPlanItem item)
    {
        if (item == null || item.Role != IdCardItemRole.DynamicValue) return;
        if (string.IsNullOrEmpty(storyText)) return;
        if (string.IsNullOrEmpty(item.PrefixText) && string.IsNullOrEmpty(item.SuffixText)) return;

        try
        {
            dynamic shape = shapeObj;
            // Only scan Characters when Story has mixed formatting (Font empty or Size invalid) or has Prefix/Suffix
            var storyFont = ReadString(() => (string)(shape.Text.Story.Font ?? string.Empty));
            var storySize = ReadDouble(() => (double)shape.Text.Story.Size, 0.0);
            if (!string.IsNullOrWhiteSpace(storyFont) && storySize > 0.1 && storySize <= 1000.0)
            {
                return;
            }

            var lineOffset0 = 0;
            if (item.InlineLineStart > 0)
            {
                var lineIdx = 0;
                for (var p = 0; p < storyText.Length && lineIdx < item.InlineLineStart; p++)
                {
                    if (storyText[p] == '\r' || storyText[p] == '\n')
                    {
                        lineIdx++;
                    }
                    lineOffset0 = p + 1;
                }
            }

            if (!string.IsNullOrEmpty(item.PrefixText))
            {
                var pStart = storyText.IndexOf(item.PrefixText, lineOffset0, StringComparison.Ordinal);
                if (pStart >= 0)
                {
                    ReadCharacterRangeFontAndSize(shapeObj, pStart + 1, pStart + item.PrefixText.Length, out string pf, out double ps);
                    if (!string.IsNullOrWhiteSpace(pf)) item.PrefixFont = pf;
                    if (ps > 0.1 && ps <= 1000.0) item.PrefixSizePt = ps;
                    lineOffset0 = pStart + item.PrefixText.Length;
                }
            }

            var val = (item.SampleValue ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(val))
            {
                var vStart = storyText.IndexOf(val, lineOffset0, StringComparison.Ordinal);
                if (vStart >= 0)
                {
                    ReadCharacterRangeFontAndSize(shapeObj, vStart + 1, vStart + val.Length, out string vf, out double vs);
                    if (!string.IsNullOrWhiteSpace(vf)) item.Font = vf;
                    if (vs > 0.1 && vs <= 1000.0) item.SizePt = vs;
                    lineOffset0 = vStart + val.Length;
                }
            }

            if (!string.IsNullOrEmpty(item.SuffixText))
            {
                var sStart = storyText.IndexOf(item.SuffixText, lineOffset0, StringComparison.Ordinal);
                if (sStart < 0 && !string.IsNullOrWhiteSpace(item.SuffixText))
                {
                    sStart = storyText.IndexOf(item.SuffixText.Trim(), lineOffset0, StringComparison.Ordinal);
                }
                if (sStart >= 0)
                {
                    ReadCharacterRangeFontAndSize(shapeObj, sStart + 1, sStart + item.SuffixText.Length, out string sf, out double ss);
                    if (!string.IsNullOrWhiteSpace(sf)) item.SuffixFont = sf;
                    if (ss > 0.1 && ss <= 1000.0) item.SuffixSizePt = ss;
                }
            }
        }
        catch
        {
        }
    }

    private static string ReadTextColorHex(dynamic shape)
    {
        if (TryReadFillRgbHex(() => shape.Text.Story.Fill, out var hex)) return hex;
        if (TryReadFillRgbHex(() => shape.Text.Story.Runs.Item(1).Fill, out hex)) return hex;
        return ReadShapeRgbHex(shape);
    }

    private static string ReadColorRgbHex(dynamic color)
    {
        try
        {
            dynamic rgbColor = color;
            try
            {
                // Convert CMYK/Spot/Grayscale/Lab copies safely so RGBRed/RGBGreen/RGBBlue reflect true screen RGB
                if (ReadInt(() => (int)color.Type, 5) != 5)
                {
                    dynamic copy = color.GetCopy();
                    copy.ConvertToRGB();
                    rgbColor = copy;
                }
            }
            catch
            {
            }

            var r = Math.Max(0, Math.Min(255, ReadInt(() => (int)rgbColor.RGBRed)));
            var g = Math.Max(0, Math.Min(255, ReadInt(() => (int)rgbColor.RGBGreen)));
            var b = Math.Max(0, Math.Min(255, ReadInt(() => (int)rgbColor.RGBBlue)));
            return $"#{r:X2}{g:X2}{b:X2}";
        }
        catch
        {
            return "#000000";
        }
    }

    private static bool TryReadFillRgbHex(Func<dynamic> fillGetter, out string hex)
    {
        hex = "#000000";
        try
        {
            dynamic fill = fillGetter();
            if ((int)fill.Type == CdrUniformFill)
            {
                hex = ReadColorRgbHex(fill.UniformColor);
                return true;
            }
        }
        catch
        {
        }
        return false;
    }

    private static bool ReadBool(Func<bool> getter, bool fallback = false)
    {
        try { return getter(); } catch { return fallback; }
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

        int count;
        try { count = (int)range.Count; } catch { return; }

        for (var i = 1; i <= count; i++)
        {
            dynamic? shape = null;
            try { shape = range.Item(i); } catch { continue; }
            if (shape == null) continue;

            var id = ReadInt(() => (int)shape.StaticID);
            if (id != 0 && !visited.Add(id)) continue;

            var type = ReadInt(() => (int)shape.Type);
            if (type == CdrGroupShape)
            {
                try { CollectTextShapesRecursive(shape.Shapes.All(), output, visited); } catch { }
            }
            else if (type == CdrTextShape)
            {
                output.Add(shape);
            }

            try
            {
                dynamic? pc = shape.PowerClip;
                if (pc != null)
                {
                    CollectTextShapesRecursive(pc.Shapes.All(), output, visited);
                }
            }
            catch
            {
            }
        }
    }

    private static string ReadShapeRgbHex(dynamic shape)
    {
        return TryReadFillRgbHex(() => shape.Fill, out var hex) ? hex : "#000000";
    }

    private static double ToMillimeters(dynamic doc, double valueInDocUnits)
    {
        try
        {
            // Document.FromUnits converts FROM Document.Unit TO target unit (cdrMillimeter = 3).
            return (double)doc.FromUnits(valueInDocUnits, CdrMillimeter);
        }
        catch
        {
            try
            {
                return (double)doc.Application.ConvertUnits(valueInDocUnits, doc.Unit, CdrMillimeter);
            }
            catch
            {
                return valueInDocUnits;
            }
        }
    }

    private static double FromMillimeters(dynamic doc, double valueInMm)
    {
        try
        {
            return (double)doc.Application.ConvertUnits(valueInMm, CdrMillimeter, doc.Unit);
        }
        catch
        {
            try
            {
                return (double)doc.ToUnits(valueInMm, CdrMillimeter);
            }
            catch
            {
                return valueInMm;
            }
        }
    }

    public static bool InsertFieldOnActivePage(
        string? rawTagOrName,
        bool isPhotoBox,
        IdCardTemplatePlan? currentPlan,
        out IdCardFieldPlanItem? createdItem,
        out string statusMessage)
    {
        createdItem = null;
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            statusMessage = "CorelDRAW is not connected.";
            return false;
        }

        dynamic? doc = null;
        var commandGroupStarted = false;
        try
        {
            doc = app.ActiveDocument;
            if (doc == null)
            {
                statusMessage = "No active CorelDRAW document.";
                return false;
            }

            dynamic? page = doc.ActivePage;
            if (page == null)
            {
                statusMessage = "No active CorelDRAW page.";
                return false;
            }

            dynamic? layer = page.ActiveLayer;
            if (layer == null)
            {
                statusMessage = "No active layer on page.";
                return false;
            }

            var pageIndex = Math.Max(1, ReadInt(() => (int)page.Index, 1));
            var pageLeftX = ReadDouble(() => (double)page.LeftX);
            var pageTopY = ReadDouble(() => (double)page.TopY);
            var pageWidthMm = Math.Max(40.0, ToMillimeters(doc, ReadDouble(() => (double)page.SizeWidth)));
            var pageHeightMm = Math.Max(40.0, ToMillimeters(doc, ReadDouble(() => (double)page.SizeHeight)));

            if (isPhotoBox)
            {
                doc.BeginCommandGroup("CorelMate: Insert @Photo");
                commandGroupStarted = true;

                var boxW = 20.0;
                var boxH = 24.0;
                var xMm = Math.Max(4.0, (pageWidthMm - boxW) / 2.0);
                var yMm = Math.Max(8.0, pageHeightMm * 0.22);

                var left = pageLeftX + FromMillimeters(doc, xMm);
                var top = pageTopY - FromMillimeters(doc, yMm);
                var right = left + FromMillimeters(doc, boxW);
                var bottom = top - FromMillimeters(doc, boxH);

                dynamic photoShape = layer.CreateRectangle(left, top, right, bottom);
                try { photoShape.Name = "Photo Frame"; } catch { }
                try { doc.ClearSelection(); photoShape.Selected = true; } catch { }

                var newId = ReadInt(() => (int)photoShape.StaticID);
                createdItem = new IdCardFieldPlanItem
                {
                    Id = "photo_slot",
                    PageIndex = pageIndex,
                    ShapeStaticId = newId,
                    ShapeName = "Photo Frame",
                    Role = IdCardItemRole.PhotoFrame,
                    Key = "photo",
                    Placeholder = "@Photo",
                    Label = "rectangle",
                    ValueType = "image",
                    PairingMode = "manual_selection",
                    XMm = xMm,
                    YMm = yMm,
                    WidthMm = boxW,
                    HeightMm = boxH,
                    ColorHex = "#000000"
                };

                statusMessage = "Inserted @Photo frame onto active page.";
                return true;
            }

            var cleanRaw = string.IsNullOrWhiteSpace(rawTagOrName) ? "@Name" : rawTagOrName!.Trim();
            var formattedTag = IdCardTemplateAnalyzer.FormatTagToken(cleanRaw);
            var labelText = formattedTag.TrimStart('@');
            var key = IdCardTemplateAnalyzer.NormalizePlaceholderFromLabel(labelText, out var canonicalKey, out var valueType)
                .Equals("@Field", StringComparison.OrdinalIgnoreCase)
                ? Regex.Replace(labelText, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant()
                : canonicalKey;

            doc.BeginCommandGroup($"CorelMate: Insert {formattedTag}");
            commandGroupStarted = true;

            var lowestDynBottom = pageHeightMm * 0.48;
            if (currentPlan != null && currentPlan.DynamicFields.Count > 0)
            {
                lowestDynBottom = 0.0;
                foreach (var dynField in currentPlan.DynamicFields)
                {
                    var b = dynField.YMm + dynField.HeightMm;
                    if (b > lowestDynBottom) lowestDynBottom = b;
                }
            }
            var insertYMm = Math.Min(pageHeightMm - 8.0, Math.Max(pageHeightMm * 0.35, lowestDynBottom + 2.5));
            var insertAnchorXMm = pageWidthMm / 2.0;

            var dominantFont = currentPlan != null && currentPlan.FontsUsed.Count > 0
                ? currentPlan.FontsUsed[0]
                : "Arial";
            var textX = pageLeftX + FromMillimeters(doc, insertAnchorXMm);
            var textBottomY = pageTopY - FromMillimeters(doc, insertYMm + 3.5);

            dynamic createdText = layer.CreateArtisticText(textX, textBottomY, formattedTag);
            try { createdText.Name = labelText; } catch { }
            try { createdText.Text.Story.Font = dominantFont; } catch { }
            try { createdText.Text.Story.Size = 8.5f; } catch { }
            try { createdText.Text.Story.Alignment = 3; } catch { }
            try { doc.ClearSelection(); createdText.Selected = true; } catch { }

            var textId = ReadInt(() => (int)createdText.StaticID);
            var wMm = 22.0;
            var hMm = 3.5;
            try { wMm = ToMillimeters(doc, (double)createdText.SizeWidth); } catch { }
            try { hMm = ToMillimeters(doc, (double)createdText.SizeHeight); } catch { }
            var actualXMm = Math.Max(1.0, insertAnchorXMm - wMm / 2.0);
            try { actualXMm = ToMillimeters(doc, ReadDouble(() => (double)createdText.LeftX) - pageLeftX); } catch { }

            createdItem = new IdCardFieldPlanItem
            {
                PageIndex = pageIndex,
                ShapeStaticId = textId,
                ShapeName = labelText,
                Role = IdCardItemRole.DynamicValue,
                Key = key,
                Placeholder = formattedTag,
                Label = labelText,
                ValueType = valueType,
                PairingMode = "manual_selection",
                OriginalText = formattedTag,
                SampleValue = formattedTag,
                XMm = actualXMm,
                YMm = insertYMm,
                WidthMm = wMm,
                HeightMm = hMm,
                Alignment = "center",
                Font = dominantFont,
                SizePt = 8.5,
                ColorHex = "#000000"
            };

            statusMessage = $"Inserted '{formattedTag}' onto the CorelDRAW card and mapped it.";
            return true;
        }
        catch (Exception ex)
        {
            statusMessage = $"Cannot insert field on CorelDRAW page: {ex.Message}";
            return false;
        }
        finally
        {
            if (commandGroupStarted && doc is not null)
            {
                try { doc!.EndCommandGroup(); } catch { }
            }
            try { app.Refresh(); } catch { }
        }
    }

    public static CardSheetSnapshot InspectDocumentForCardSheet(SheetScopeMode scope)
    {
        var snapshot = new CardSheetSnapshot();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            snapshot.StatusMessage = "CorelDRAW not connected.";
            return snapshot;
        }

        snapshot.CorelConnected = true;
        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                snapshot.StatusMessage = "No open document.";
                return snapshot;
            }

            snapshot.HasActiveDocument = true;
            snapshot.DocumentName = ReadDocumentName(doc);
            snapshot.PageCount = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));
            dynamic? activePage = doc.ActivePage;
            snapshot.ActivePageIndex = activePage != null ? Math.Max(1, ReadInt(() => (int)activePage.Index, 1)) : 1;

            var pageInputs = new List<SheetPageInput>();
            if (scope == SheetScopeMode.Selection)
            {
                if (activePage == null)
                {
                    snapshot.StatusMessage = "No active page.";
                    return snapshot;
                }

                dynamic? selRange = app.ActiveSelectionRange;
                var selPageInput = BuildSheetPageInputFromSelection(doc, activePage, selRange);
                if (selPageInput.Shapes.Count == 0)
                {
                    snapshot.Plan = new CardSheetPlan
                    {
                        Scope = scope,
                        DocumentName = snapshot.DocumentName,
                        TotalSourcePages = 1,
                        StatusSummary = "Select cards or shapes on the page first."
                    };
                    snapshot.StatusMessage = "Select cards or shapes on the page first.";
                    return snapshot;
                }

                pageInputs.Add(selPageInput);
            }
            else if (scope == SheetScopeMode.CurrentPage)
            {
                if (activePage == null)
                {
                    snapshot.StatusMessage = "No active page.";
                    return snapshot;
                }

                pageInputs.Add(BuildSheetPageInputFromPage(doc, activePage));
            }
            else
            {
                dynamic pages = doc.Pages;
                var total = Math.Max(1, ReadInt(() => (int)pages.Count, 1));
                for (var i = 1; i <= total; i++)
                {
                    dynamic? page = null;
                    try { page = pages.Item(i); } catch { continue; }
                    if (page != null)
                    {
                        pageInputs.Add(BuildSheetPageInputFromPage(doc, page));
                    }
                }
            }

            snapshot.Plan = CardSheetDetector.AnalyzeDocument(snapshot.DocumentName, pageInputs, scope);
            snapshot.StatusMessage = snapshot.Plan.StatusSummary;
        }
        catch (Exception ex)
        {
            snapshot.StatusMessage = $"Sheet detect error: {ex.Message}";
        }

        return snapshot;
    }

    public static bool SelectCardShapesOnPage(int pageIndex, IReadOnlyList<int> shapeStaticIds)
    {
        if (pageIndex <= 0 || shapeStaticIds == null || shapeStaticIds.Count == 0) return false;
        var app = TryConnectRunningCorelDraw();
        if (app == null) return false;

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null) return false;

            dynamic pages = doc.Pages;
            var total = ReadInt(() => (int)pages.Count, 0);
            if (pageIndex > total) return false;

            dynamic targetPage = pages.Item(pageIndex);
            targetPage.Activate();

            Dictionary<int, object> topShapes = CollectTopLevelEditableShapesById(targetPage);
            dynamic sr = app.CreateShapeRange();
            var added = 0;
            foreach (var id in shapeStaticIds)
            {
                if (topShapes.TryGetValue(id, out var shObj))
                {
                    sr.Add(shObj);
                    added++;
                }
            }

            if (added > 0)
            {
                sr.CreateSelection();
                try { app.Refresh(); } catch { }
                return true;
            }
        }
        catch
        {
        }

        return false;
    }

    public static CardSheetSplitResult SplitCardsToSeparatePages(
        CardSheetSnapshot snapshot,
        CardSheetSplitOptions options)
    {
        var result = new CardSheetSplitResult();
        if (snapshot == null || !snapshot.HasActiveDocument || snapshot.Plan.SplitCandidateCards <= 0)
        {
            result.Message = "No splittable cards detected.";
            return result;
        }

        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            result.Message = "CorelDRAW is not running.";
            return result;
        }

        dynamic? doc = null;
        var commandGroupStarted = false;
        var optimizationEnabled = false;
        try
        {
            doc = app.ActiveDocument;
            if (doc == null)
            {
                result.Message = "No active document.";
                return result;
            }

            var plan = snapshot.Plan;
            var pagesToProcess = plan.PageSummaries
                .Where(p => p.Cards.Count > 0 &&
                            !p.AlreadySingleCardPage &&
                            (p.Cards.Count >= 2 ||
                             plan.Scope == SheetScopeMode.Selection ||
                             (p.Cards.Count == 1 && options.ResizePageToCardSize)))
                .ToList();

            if (pagesToProcess.Count == 0)
            {
                result.Message = "All pages already contain single card-sized layouts.";
                return result;
            }

            // Resolve live Page COM references before inserting any new pages shifts indices
            dynamic docPages = doc.Pages;
            var sourcePageObjects = new Dictionary<int, dynamic>();
            foreach (var ps in pagesToProcess)
            {
                try
                {
                    dynamic? pObj = docPages.Item(ps.PageIndex);
                    if (pObj != null) sourcePageObjects[ps.PageIndex] = pObj;
                }
                catch { }
            }

            if (sourcePageObjects.Count == 0)
            {
                result.Message = "Could not resolve source pages in CorelDRAW.";
                return result;
            }

            doc.BeginCommandGroup("CorelMate: Split Cards to Pages");
            commandGroupStarted = true;

            try { app.Optimization = true; optimizationEnabled = true; } catch { }

            var movedCards = 0;
            var createdPages = 0;

            foreach (var pageSummary in pagesToProcess)
            {
                if (!sourcePageObjects.TryGetValue(pageSummary.PageIndex, out var sourcePage))
                {
                    continue;
                }

                var cards = pageSummary.Cards;
                if (cards.Count == 0) continue;

                Dictionary<int, object> shapeLookup = CollectTopLevelEditableShapesById(sourcePage);
                var currentAfterIdx = ReadInt(() => (int)sourcePage.Index, pageSummary.PageIndex);

                if (plan.Scope == SheetScopeMode.Selection)
                {
                    // Selection mode: extract EVERY selected card onto a new card-sized page after sourcePage
                    for (var cIdx = 0; cIdx < cards.Count; cIdx++)
                    {
                        var card = cards[cIdx];
                        if (MoveCardToNewPageAfter(
                                (object)app, (object)doc, ref currentAfterIdx,
                                card, shapeLookup, plan, options,
                                (object)sourcePage))
                        {
                            movedCards++;
                            createdPages++;
                        }
                    }

                    continue;
                }

                // Move Card 2 .. Card N onto newly inserted card-sized pages first
                for (var cIdx = 1; cIdx < cards.Count; cIdx++)
                {
                    var card = cards[cIdx];
                    if (MoveCardToNewPageAfter(
                            (object)app, (object)doc, ref currentAfterIdx,
                            card, shapeLookup, plan, options,
                            (object)sourcePage))
                    {
                        movedCards++;
                        createdPages++;
                    }
                }

                // Clean up orphaned sheet-spanning borders / cutlines on multi-card source sheet
                if (options.RemoveOrphanSheetChrome && pageSummary.OrphanSheetShapeIds.Count > 0)
                {
                    foreach (var orphanId in pageSummary.OrphanSheetShapeIds)
                    {
                        if (!shapeLookup.TryGetValue(orphanId, out var orphanObj)) continue;
                        dynamic orphanShape = orphanObj;
                        try
                        {
                            if (ReadBool(() => (bool)orphanShape.Locked)) orphanShape.Locked = false;
                            orphanShape.Delete();
                        }
                        catch { }
                    }
                }

                // Resize sourcePage itself to Card 1's dimensions and center Card 1 on it
                var firstCard = cards[0];
                dynamic? firstRange = BuildUnlockedCardRange((object)app, firstCard, shapeLookup);
                if (firstRange is not null && ReadInt(() => (int)firstRange.Count) > 0)
                {
                    ResolveTargetCardDimensionsMm(firstCard, plan, (object)sourcePage, (object)doc, options, out var wMm, out var hMm);
                    if (options.ResizePageToCardSize)
                    {
                        var wDoc = FromMillimeters(doc, wMm);
                        var hDoc = FromMillimeters(doc, hMm);
                        try { sourcePage.SetSize(wDoc, hDoc); }
                        catch
                        {
                            sourcePage.SizeWidth = wDoc;
                            sourcePage.SizeHeight = hDoc;
                        }
                    }

                    // Activate sourcePage after resize so shape and page centers share the same coordinate origin
                    try { sourcePage.Activate(); } catch { }

                    if (options.CenterCardOnPage)
                    {
                        ReadCardCenterDoc((object)firstRange!, firstCard, shapeLookup, out var firstCxDoc, out var firstCyDoc);
                        var dstCx = ReadDouble(() => (double)sourcePage.CenterX);
                        var dstCy = ReadDouble(() => (double)sourcePage.CenterY);
                        var dx = dstCx - firstCxDoc;
                        var dy = dstCy - firstCyDoc;
                        if (Math.Abs(dx) > 1e-6 || Math.Abs(dy) > 1e-6)
                        {
                            firstRange!.Move(dx, dy);
                        }
                    }

                    if (options.GroupEachCard && ReadInt(() => (int)firstRange!.Count) > 1)
                    {
                        try { firstRange!.Group(); } catch { }
                    }

                    movedCards++;
                }
            }

            try
            {
                dynamic firstPage = doc.Pages.Item(1);
                firstPage.Activate();
            }
            catch { }

            result.Success = movedCards > 0;
            result.MovedCards = movedCards;
            result.CreatedPages = createdPages;
            result.FinalPageCount = ReadInt(() => (int)doc.Pages.Count, createdPages + 1);
            var sizeNote = plan.HasMixedSizes
                ? "card sizes"
                : $"{plan.CanonicalCardWidthMm:0.#} × {plan.CanonicalCardHeightMm:0.#} mm";
            result.Message = result.Success
                ? $"Moved {movedCards} card(s) onto separate pages ({sizeNote}, {result.FinalPageCount} total page(s))."
                : "No shapes could be moved.";
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Split failed: {ex.Message}";
            return result;
        }
        finally
        {
            if (optimizationEnabled)
            {
                try { app.Optimization = false; } catch { }
            }
            if (commandGroupStarted && doc is not null)
            {
                try { doc!.EndCommandGroup(); } catch { }
            }
            try { app.Refresh(); } catch { }
        }
    }

    private static bool MoveCardToNewPageAfter(
        object appObj,
        object docObj,
        ref int insertAfterPageIdx,
        DetectedSheetCard card,
        Dictionary<int, object> shapeLookup,
        CardSheetPlan plan,
        CardSheetSplitOptions options,
        object sourcePageObj)
    {
        dynamic app = appObj;
        dynamic doc = docObj;

        dynamic? cardRange = BuildUnlockedCardRange(appObj, card, shapeLookup);
        if (cardRange is null || ReadInt(() => (int)cardRange.Count) == 0)
        {
            return false;
        }

        ResolveTargetCardDimensionsMm(card, plan, sourcePageObj, docObj, options, out var wMm, out var hMm);
        var wDoc = FromMillimeters(doc, wMm);
        var hDoc = FromMillimeters(doc, hMm);

        dynamic newPage = doc.InsertPagesEx(1, false, insertAfterPageIdx, wDoc, hDoc);
        insertAfterPageIdx = ReadInt(() => (int)newPage.Index, insertAfterPageIdx + 1);

        dynamic targetLayer = newPage.ActiveLayer;
        cardRange!.MoveToLayer(targetLayer);
        try { newPage.Activate(); } catch { }

        if (options.CenterCardOnPage)
        {
            // Read center AFTER InsertPagesEx + MoveToLayer because changing ActivePage size shifts CorelDRAW's local origin
            ReadCardCenterDoc((object)cardRange, card, shapeLookup, out var cardCxDoc, out var cardCyDoc);
            var dstCx = ReadDouble(() => (double)newPage.CenterX);
            var dstCy = ReadDouble(() => (double)newPage.CenterY);
            var dx = dstCx - cardCxDoc;
            var dy = dstCy - cardCyDoc;
            if (Math.Abs(dx) > 1e-6 || Math.Abs(dy) > 1e-6)
            {
                cardRange.Move(dx, dy);
            }
        }

        if (options.GroupEachCard && ReadInt(() => (int)cardRange.Count) > 1)
        {
            try { cardRange.Group(); } catch { }
        }

        return true;
    }

    private static dynamic? BuildUnlockedCardRange(
        object appObj,
        DetectedSheetCard card,
        Dictionary<int, object> shapeLookup)
    {
        dynamic app = appObj;
        dynamic sr = app.CreateShapeRange();
        var added = 0;

        foreach (var id in card.ShapeStaticIds)
        {
            if (!shapeLookup.TryGetValue(id, out var shObj)) continue;
            dynamic sh = shObj;
            try
            {
                if (ReadBool(() => (bool)sh.Locked)) sh.Locked = false;
            }
            catch { }

            sr.Add(sh);
            added++;
        }

        return added > 0 ? sr : null;
    }

    private static void ReadCardCenterDoc(
        object cardRangeObj,
        DetectedSheetCard card,
        Dictionary<int, object> shapeLookup,
        out double cardCxDoc,
        out double cardCyDoc)
    {
        dynamic sr = cardRangeObj;
        if (card.ContainerShapeStaticId > 0 &&
            shapeLookup.TryGetValue(card.ContainerShapeStaticId, out var containerObj))
        {
            dynamic container = containerObj;
            cardCxDoc = ReadDouble(() => (double)container.CenterX);
            cardCyDoc = ReadDouble(() => (double)container.CenterY);
        }
        else
        {
            cardCxDoc = ReadDouble(() => (double)sr.CenterX);
            cardCyDoc = ReadDouble(() => (double)sr.CenterY);
        }
    }

    private static void ResolveTargetCardDimensionsMm(
        DetectedSheetCard card,
        CardSheetPlan plan,
        object sourcePageObj,
        object docObj,
        CardSheetSplitOptions options,
        out double widthMm,
        out double heightMm)
    {
        dynamic sourcePage = sourcePageObj;
        dynamic doc = docObj;
        if (!options.ResizePageToCardSize)
        {
            widthMm = ToMillimeters(doc, ReadDouble(() => (double)sourcePage.SizeWidth));
            heightMm = ToMillimeters(doc, ReadDouble(() => (double)sourcePage.SizeHeight));
            return;
        }

        if (!plan.HasMixedSizes && plan.CanonicalCardWidthMm > 0 && plan.CanonicalCardHeightMm > 0)
        {
            widthMm = plan.CanonicalCardWidthMm;
            heightMm = plan.CanonicalCardHeightMm;
        }
        else
        {
            widthMm = card.WidthMm;
            heightMm = card.HeightMm;
        }
    }

    private static SheetPageInput BuildSheetPageInputFromPage(dynamic doc, dynamic page)
    {
        var pageIndex = Math.Max(1, ReadInt(() => (int)page.Index, 1));
        var pageLeftX = ReadDouble(() => (double)page.LeftX);
        var pageTopY = ReadDouble(() => (double)page.TopY);
        var input = new SheetPageInput
        {
            PageIndex = pageIndex,
            PageWidthMm = ToMillimeters(doc, ReadDouble(() => (double)page.SizeWidth)),
            PageHeightMm = ToMillimeters(doc, ReadDouble(() => (double)page.SizeHeight))
        };

        var seen = new HashSet<int>();
        dynamic? layers = null;
        try { layers = page.Layers; } catch { }

        if (layers != null)
        {
            var layerCount = ReadInt(() => (int)layers.Count, 0);
            for (var li = 1; li <= layerCount; li++)
            {
                dynamic? layer = null;
                try { layer = layers.Item(li); } catch { continue; }
                if (layer == null) continue;

                var isSpecial = ReadBool(() => (bool)layer.IsSpecialLayer);
                var isMaster = ReadBool(() => (bool)layer.Master);
                var isVisible = ReadBool(() => (bool)layer.Visible, true);
                if (isSpecial || isMaster || !isVisible) continue;

                dynamic? layerShapes = null;
                try { layerShapes = layer.Shapes; } catch { continue; }
                var sCount = ReadInt(() => (int)layerShapes.Count, 0);
                for (var si = 1; si <= sCount; si++)
                {
                    dynamic? shape = null;
                    try { shape = layerShapes.Item(si); } catch { continue; }
                    AddSheetShapeInput(doc, pageIndex, pageLeftX, pageTopY, shape, seen, input.Shapes);
                }
            }
        }
        else
        {
            dynamic? all = null;
            try { all = page.Shapes.All(); } catch { }
            var sCount = all != null ? ReadInt(() => (int)all.Count, 0) : 0;
            for (var si = 1; si <= sCount; si++)
            {
                dynamic? shape = null;
                try { shape = all!.Item(si); } catch { continue; }
                AddSheetShapeInput(doc, pageIndex, pageLeftX, pageTopY, shape, seen, input.Shapes);
            }
        }

        return input;
    }

    private static SheetPageInput BuildSheetPageInputFromSelection(dynamic doc, dynamic page, dynamic? selRange)
    {
        var pageIndex = Math.Max(1, ReadInt(() => (int)page.Index, 1));
        var pageLeftX = ReadDouble(() => (double)page.LeftX);
        var pageTopY = ReadDouble(() => (double)page.TopY);
        var input = new SheetPageInput
        {
            PageIndex = pageIndex,
            PageWidthMm = ToMillimeters(doc, ReadDouble(() => (double)page.SizeWidth)),
            PageHeightMm = ToMillimeters(doc, ReadDouble(() => (double)page.SizeHeight))
        };

        if (selRange == null) return input;
        var seen = new HashSet<int>();
        var count = ReadInt(() => (int)selRange.Count, 0);
        for (var i = 1; i <= count; i++)
        {
            dynamic? shape = null;
            try { shape = selRange.Item(i); } catch { continue; }
            AddSheetShapeInput(doc, pageIndex, pageLeftX, pageTopY, shape, seen, input.Shapes);
        }

        return input;
    }

    private static void AddSheetShapeInput(
        dynamic doc,
        int pageIndex,
        double pageLeftX,
        double pageTopY,
        dynamic? shape,
        HashSet<int> seen,
        List<SheetShapeInput> target)
    {
        if (shape == null) return;
        var id = ReadInt(() => (int)shape.StaticID);
        if (id == 0 || !seen.Add(id)) return;

        var shapeTypeInt = ReadInt(() => (int)shape.Type);
        var shapeTypeStr = shapeTypeInt == CdrGroupShape
            ? "group"
            : shapeTypeInt == CdrTextShape
                ? "text"
                : MapGraphicShapeType(shapeTypeInt);

        var leftX = ReadDouble(() => (double)shape.LeftX);
        var topY = ReadDouble(() => (double)shape.TopY);
        var xMm = ToMillimeters(doc, leftX - pageLeftX);
        var yMm = ToMillimeters(doc, pageTopY - topY);
        var wMm = ToMillimeters(doc, ReadDouble(() => (double)shape.SizeWidth));
        var hMm = ToMillimeters(doc, ReadDouble(() => (double)shape.SizeHeight));

        if (shapeTypeInt == CdrRectangleShape)
        {
            try
            {
                if (ToMillimeters(doc, ReadDouble(() => (double)shape.Rectangle.RadiusUpperLeft)) > 0.1)
                {
                    shapeTypeStr = "roundedRectangle";
                }
            }
            catch { }
        }

        var hasPowerClip = false;
        try { hasPowerClip = shape.PowerClip != null; } catch { }

        var hasOutline = false;
        try { hasOutline = (int)shape.Outline.Type != CdrNoOutline; } catch { }

        var hasFill = false;
        try { hasFill = (int)shape.Fill.Type != CdrNoFill; } catch { }

        var previewText = ExtractShortShapePreviewText(shape, shapeTypeInt, hasPowerClip);

        target.Add(new SheetShapeInput
        {
            PageIndex = pageIndex,
            StaticId = id,
            ShapeType = shapeTypeStr,
            Name = ReadString(() => (string)(shape.Name ?? string.Empty)),
            HasPowerClip = hasPowerClip,
            HasOutline = hasOutline,
            HasFill = hasFill,
            PreviewText = previewText,
            XMm = xMm,
            YMm = yMm,
            WidthMm = wMm,
            HeightMm = hMm
        });
    }

    private static string ExtractShortShapePreviewText(dynamic shape, int shapeTypeInt, bool hasPowerClip)
    {
        if (shapeTypeInt == CdrTextShape)
        {
            var raw = ReadString(() => (string)(shape.Text.Story.Text ?? string.Empty))
                .Replace('\u000b', ' ').Replace('\u0003', ' ').Trim();
            return raw.Length <= 36 ? raw : raw.Substring(0, 35) + "…";
        }

        if (shapeTypeInt != CdrGroupShape && !hasPowerClip)
        {
            return string.Empty;
        }

        var nested = new List<dynamic>();
        var visited = new HashSet<int>();
        if (shapeTypeInt == CdrGroupShape)
        {
            try { CollectTextShapesRecursive(shape.Shapes.All(), nested, visited); } catch { }
        }
        if (hasPowerClip && nested.Count < 2)
        {
            try { CollectTextShapesRecursive(shape.PowerClip.Shapes.All(), nested, visited); } catch { }
        }

        var snippets = new List<string>();
        foreach (var ts in nested)
        {
            var s = ReadString(() => (string)(ts.Text.Story.Text ?? string.Empty))
                .Replace('\u000b', ' ').Replace('\u0003', ' ')
                .Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ")
                .Trim();
            if (!string.IsNullOrWhiteSpace(s))
            {
                snippets.Add(s);
                if (snippets.Count >= 2) break;
            }
        }

        if (snippets.Count == 0) return string.Empty;
        var joined = string.Join(" • ", snippets);
        return joined.Length <= 36 ? joined : joined.Substring(0, 35) + "…";
    }

    private static Dictionary<int, object> CollectTopLevelEditableShapesById(dynamic page)
    {
        var map = new Dictionary<int, object>();
        dynamic? layers = null;
        try { layers = page.Layers; } catch { }

        if (layers != null)
        {
            var layerCount = ReadInt(() => (int)layers.Count, 0);
            for (var li = 1; li <= layerCount; li++)
            {
                dynamic? layer = null;
                try { layer = layers.Item(li); } catch { continue; }
                if (layer == null) continue;

                if (ReadBool(() => (bool)layer.IsSpecialLayer) ||
                    ReadBool(() => (bool)layer.Master) ||
                    !ReadBool(() => (bool)layer.Visible, true))
                {
                    continue;
                }

                dynamic? layerShapes = null;
                try { layerShapes = layer.Shapes; } catch { continue; }
                var sCount = ReadInt(() => (int)layerShapes.Count, 0);
                for (var si = 1; si <= sCount; si++)
                {
                    dynamic? sh = null;
                    try { sh = layerShapes.Item(si); } catch { continue; }
                    if (sh == null) continue;
                    var id = ReadInt(() => (int)sh.StaticID);
                    if (id != 0 && !map.ContainsKey(id)) map[id] = sh;
                }
            }
        }
        else
        {
            dynamic? all = null;
            try { all = page.Shapes.All(); } catch { }
            var sCount = all != null ? ReadInt(() => (int)all.Count, 0) : 0;
            for (var si = 1; si <= sCount; si++)
            {
                dynamic? sh = null;
                try { sh = all!.Item(si); } catch { continue; }
                if (sh == null) continue;
                var id = ReadInt(() => (int)sh.StaticID);
                if (id != 0 && !map.ContainsKey(id)) map[id] = sh;
            }
        }

        return map;
    }

    public static ToolsDocumentSnapshot InspectActiveDocumentForTools()
    {
        var snapshot = new ToolsDocumentSnapshot();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            snapshot.StatusMessage = "CorelDRAW not connected.";
            return snapshot;
        }

        snapshot.CorelConnected = true;
        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                snapshot.StatusMessage = "No open CorelDRAW document.";
                return snapshot;
            }

            snapshot.HasActiveDocument = true;
            snapshot.DocumentName = ReadDocumentName(doc);
            snapshot.BaseName = ReadDocumentBaseName(doc, "Untitled");
            snapshot.DefaultOutputDir = ReadDefaultOutputDir(doc);
            snapshot.PageCount = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));

            dynamic? activePage = doc.ActivePage;
            snapshot.ActivePageIndex = activePage != null ? Math.Max(1, ReadInt(() => (int)activePage.Index, 1)) : 1;

            dynamic? selRange = null;
            try { selRange = app.ActiveSelectionRange; } catch { }
            snapshot.SelectionCount = selRange != null ? ReadInt(() => (int)selRange.Count, 0) : 0;

            if (activePage != null)
            {
                var pageTexts = new List<dynamic>();
                CollectTextShapesRecursive(activePage.Shapes.All(), pageTexts, new HashSet<int>());
                snapshot.CurrentPageTextCount = pageTexts.Count;
            }

            if (selRange != null && snapshot.SelectionCount > 0)
            {
                var selTexts = new List<dynamic>();
                CollectTextShapesRecursive(selRange, selTexts, new HashSet<int>());
                snapshot.SelectionTextCount = selTexts.Count;
            }

            snapshot.StatusMessage = snapshot.SelectionCount > 0
                ? $"{snapshot.DocumentName} • Page {snapshot.ActivePageIndex}/{snapshot.PageCount} • {snapshot.SelectionCount} selected"
                : $"{snapshot.DocumentName} • Page {snapshot.ActivePageIndex}/{snapshot.PageCount}";
        }
        catch (Exception ex)
        {
            snapshot.StatusMessage = $"Document read error: {ex.Message}";
        }

        return snapshot;
    }

    public static ToolsOperationResult ConvertTextToCurves(ToolsScope scope, bool unlockLockedShapes)
    {
        var result = new ToolsOperationResult();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            result.Message = "CorelDRAW is not running.";
            return result;
        }

        dynamic? doc = null;
        var commandGroupStarted = false;
        var optimizationEnabled = false;
        try
        {
            doc = app.ActiveDocument;
            if (doc == null)
            {
                result.Message = "No active CorelDRAW document.";
                return result;
            }

            var scopeLabel = scope switch
            {
                ToolsScope.AllPages => "All Pages",
                ToolsScope.Selection => "Selection",
                _ => "Current Page"
            };

            if (scope == ToolsScope.Selection)
            {
                dynamic? selRange = app.ActiveSelectionRange;
                if (selRange == null || ReadInt(() => (int)selRange!.Count, 0) == 0)
                {
                    result.Message = "Please select one or more objects in CorelDRAW first.";
                    return result;
                }
            }

            doc.BeginCommandGroup($"CorelMate: Curve {scopeLabel}");
            commandGroupStarted = true;
            try { app.Optimization = true; optimizationEnabled = true; } catch { }

            var converted = 0;
            var skipped = 0;

            if (scope == ToolsScope.Selection)
            {
                dynamic selRange = app.ActiveSelectionRange;
                ConvertTextInRangeRecursive(selRange, unlockLockedShapes, ref converted, ref skipped, new HashSet<int>());
            }
            else if (scope == ToolsScope.AllPages)
            {
                dynamic pages = doc.Pages;
                var total = Math.Max(1, ReadInt(() => (int)pages.Count, 1));
                for (var i = 1; i <= total; i++)
                {
                    dynamic? page = null;
                    try { page = pages.Item(i); } catch { continue; }
                    if (page == null) continue;
                    ConvertTextInRangeRecursive(page.Shapes.All(), unlockLockedShapes, ref converted, ref skipped, new HashSet<int>());
                }
            }
            else
            {
                dynamic? activePage = doc.ActivePage;
                if (activePage == null)
                {
                    result.Message = "No active page in CorelDRAW.";
                    return result;
                }
                ConvertTextInRangeRecursive(activePage.Shapes.All(), unlockLockedShapes, ref converted, ref skipped, new HashSet<int>());
            }

            result.Success = true;
            result.ProcessedCount = converted;
            result.SkippedCount = skipped;
            if (converted > 0)
            {
                result.Message = skipped > 0
                    ? $"Converted {converted} text object(s) to curves on {scopeLabel} ({skipped} locked skipped)."
                    : $"Converted {converted} text object(s) to curves on {scopeLabel}.";
            }
            else
            {
                result.Message = skipped > 0
                    ? $"No text converted on {scopeLabel} ({skipped} locked text object(s) skipped)."
                    : $"No editable text objects found on {scopeLabel}.";
            }
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Curves conversion failed: {ex.Message}";
            return result;
        }
        finally
        {
            if (optimizationEnabled)
            {
                try { app.Optimization = false; } catch { }
            }
            if (commandGroupStarted && doc is not null)
            {
                try { doc!.EndCommandGroup(); } catch { }
            }
            try { app.Refresh(); } catch { }
        }
    }

    private static string ApplyPdfExportScope(
        dynamic pdf,
        ExportPageScope pageScope,
        IReadOnlyList<int> targetPages,
        int totalPages,
        int activePageIndex)
    {
        if (pageScope == ExportPageScope.AllPages)
        {
            pdf.PublishRange = PdfWholeDocument;
            return $"All {totalPages} page(s)";
        }

        if (pageScope == ExportPageScope.CurrentPage)
        {
            pdf.PublishRange = PdfCurrentPage;
            pdf.PageRange = activePageIndex.ToString(CultureInfo.InvariantCulture);
            return $"Page {activePageIndex}";
        }

        var formatted = PageRangeParser.FormatPageRange(targetPages);
        pdf.PublishRange = PdfPageRange;
        pdf.PageRange = formatted;
        return $"Pages {formatted}";
    }

    public static ToolsExportResult ExportPrintCmykPdf(
        string outputDirectory,
        ExportPageScope pageScope,
        string? pageRangeText,
        bool textAsCurves,
        int resolutionDpi = 600)
    {
        var result = new ToolsExportResult();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            result.Message = "CorelDRAW is not running.";
            return result;
        }

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                result.Message = "No active CorelDRAW document.";
                return result;
            }

            dynamic? activePage = doc.ActivePage;
            var pageIndex = activePage != null ? Math.Max(1, ReadInt(() => (int)activePage.Index, 1)) : 1;
            var pageCount = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));
            var targetPages = PageRangeParser.ResolveExportPages(pageScope, pageRangeText, pageCount, pageIndex, out var rangeErr);
            if (targetPages.Count == 0)
            {
                result.Message = rangeErr;
                return result;
            }

            var outDir = string.IsNullOrWhiteSpace(outputDirectory)
                ? ReadDefaultOutputDir(doc)
                : outputDirectory.Trim();
            Directory.CreateDirectory(outDir);

            var baseName = ReadDocumentBaseName(doc, "Untitled");
            var pdfName = $"{baseName}_Print_CMYK.pdf";
            var pdfPath = Path.Combine(outDir, pdfName);
            var safeDpi = Math.Max(150, Math.Min(2400, resolutionDpi));

            dynamic pdf = doc.PDFSettings;
            pdf.Reset();
            var scopeNote = ApplyPdfExportScope(pdf, pageScope, targetPages, pageCount, pageIndex);
            pdf.ColorMode = PdfColorCmyk;
            pdf.TextAsCurves = textAsCurves;
            pdf.BitmapCompression = PdfBitmapCompressionNone;
            pdf.DownsampleColor = false;
            pdf.DownsampleGray = false;
            pdf.DownsampleMono = false;
            pdf.ColorResolution = safeDpi;
            pdf.GrayResolution = safeDpi;
            pdf.MonoResolution = Math.Max(1200, safeDpi);
            pdf.Linearize = false;
            if (!textAsCurves)
            {
                pdf.EmbedBaseFonts = true;
                pdf.EmbedFonts = true;
            }

            doc.PublishToPDF(pdfPath);

            result.Success = true;
            result.PdfPath = pdfPath;
            result.FileName = pdfName;
            var curveNote = textAsCurves ? "Curved" : "Fonts";
            result.Message = $"Saved {pdfName} ({scopeNote}, {curveNote}).";
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"PRINT PDF failed: {ex.Message}";
            return result;
        }
    }

    public static ToolsExportResult ExportPreviewCompressedPdf(
        string outputDirectory,
        ExportPageScope pageScope,
        string? pageRangeText,
        int resolutionDpi = 300,
        int jpegQuality = 75)
    {
        var result = new ToolsExportResult();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            result.Message = "CorelDRAW is not running.";
            return result;
        }

        dynamic? doc = null;
        var commandGroupStarted = false;
        var optimizationEnabled = false;
        var anyFlattened = false;
        var wasDirty = true;

        try
        {
            doc = app.ActiveDocument;
            if (doc == null)
            {
                result.Message = "No active CorelDRAW document.";
                return result;
            }

            wasDirty = ReadBool(() => (bool)doc.Dirty, true);
            dynamic? activePage = doc.ActivePage;
            var pageIndex = activePage != null ? Math.Max(1, ReadInt(() => (int)activePage.Index, 1)) : 1;
            var pageCount = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));
            var targetPageNumbers = PageRangeParser.ResolveExportPages(pageScope, pageRangeText, pageCount, pageIndex, out var rangeErr);
            if (targetPageNumbers.Count == 0)
            {
                result.Message = rangeErr;
                return result;
            }

            var outDir = string.IsNullOrWhiteSpace(outputDirectory)
                ? ReadDefaultOutputDir(doc)
                : outputDirectory.Trim();
            Directory.CreateDirectory(outDir);

            var baseName = ReadDocumentBaseName(doc, "Untitled");
            var pdfName = $"{baseName}_Preview.pdf";
            var pdfPath = Path.Combine(outDir, pdfName);
            var safeDpi = Math.Max(150, Math.Min(600, resolutionDpi));
            var safeQuality = Math.Max(30, Math.Min(95, jpegQuality));

            var targetPages = new List<dynamic>();
            dynamic pages = doc.Pages;
            foreach (var pIdx in targetPageNumbers)
            {
                try
                {
                    dynamic? p = pages.Item(pIdx);
                    if (p != null) targetPages.Add(p);
                }
                catch { }
            }

            doc.BeginCommandGroup("CorelMate: Temporary Preview PDF Rasterize");
            commandGroupStarted = true;
            try { app.Optimization = true; optimizationEnabled = true; } catch { }

            foreach (dynamic page in targetPages)
            {
                try
                {
                    object? rangeObj = BuildPrintableLocalShapeRange((object)app, (object)page);
                    if (rangeObj == null) continue;
                    dynamic range = rangeObj;
                    if (ReadInt(() => (int)range.Count, 0) == 0)
                    {
                        continue;
                    }

                    page.Activate();
                    range.ConvertToBitmapEx(
                        CdrImageRgb,
                        false,
                        false,
                        safeDpi,
                        CdrNormalAntiAliasing,
                        true,
                        false,
                        95);
                    anyFlattened = true;
                }
                catch
                {
                }
            }

            if (activePage != null)
            {
                try { activePage.Activate(); } catch { }
            }

            doc.EndCommandGroup();
            commandGroupStarted = false;

            dynamic pdf = doc.PDFSettings;
            pdf.Reset();
            var scopeNote = ApplyPdfExportScope(pdf, pageScope, targetPageNumbers, pageCount, pageIndex);
            pdf.ColorMode = PdfColorRgb;
            pdf.TextAsCurves = true;
            pdf.BitmapCompression = PdfBitmapCompressionJpeg;
            pdf.JPEGQualityFactor = safeQuality;
            pdf.DownsampleColor = true;
            pdf.DownsampleGray = true;
            pdf.DownsampleMono = true;
            pdf.ColorResolution = safeDpi;
            pdf.GrayResolution = safeDpi;
            pdf.MonoResolution = safeDpi;
            pdf.Linearize = false;

            doc.PublishToPDF(pdfPath);

            result.Success = true;
            result.PdfPath = pdfPath;
            result.FileName = pdfName;
            result.Message = $"Saved {pdfName} ({scopeNote}, {safeDpi} DPI image).";
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Preview PDF failed: {ex.Message}";
            return result;
        }
        finally
        {
            if (commandGroupStarted && doc is not null)
            {
                try { doc!.EndCommandGroup(); } catch { }
            }
            if (anyFlattened && doc is not null)
            {
                try { doc!.Undo(); } catch { }
                if (!wasDirty)
                {
                    try { doc!.Dirty = false; } catch { }
                }
            }
            if (optimizationEnabled)
            {
                try { app.Optimization = false; } catch { }
            }
            try { app.Refresh(); } catch { }
        }
    }

    private static dynamic? BuildPrintableLocalShapeRange(object appObj, object pageObj)
    {
        dynamic app = appObj;
        dynamic page = pageObj;
        dynamic sr = app.CreateShapeRange();
        var added = 0;

        object? layersObj = null;
        try { layersObj = page.Layers; } catch { }

        if (layersObj != null)
        {
            dynamic layers = layersObj;
            var layerCount = ReadInt(() => (int)layers.Count, 0);
            for (var li = 1; li <= layerCount; li++)
            {
                object? layerObj = null;
                try { layerObj = layers.Item(li); } catch { continue; }
                if (layerObj == null) continue;
                dynamic layer = layerObj;

                if (ReadBool(() => (bool)layer.IsSpecialLayer) ||
                    ReadBool(() => (bool)layer.Master) ||
                    !ReadBool(() => (bool)layer.Visible, true) ||
                    !ReadBool(() => (bool)layer.Printable, true))
                {
                    continue;
                }

                object? shapesObj = null;
                try { shapesObj = layer.Shapes; } catch { continue; }
                if (shapesObj == null) continue;
                dynamic layerShapes = shapesObj;
                var sCount = ReadInt(() => (int)layerShapes.Count, 0);
                for (var si = 1; si <= sCount; si++)
                {
                    object? shObj = null;
                    try { shObj = layerShapes.Item(si); } catch { continue; }
                    if (shObj == null) continue;
                    dynamic sh = shObj;
                    try
                    {
                        if (ReadBool(() => (bool)sh.Locked)) sh.Locked = false;
                    }
                    catch { }
                    sr.Add(sh);
                    added++;
                }
            }
        }
        else
        {
            object? allObj = null;
            try { allObj = page.Shapes.All(); } catch { }
            if (allObj != null)
            {
                dynamic all = allObj;
                var sCount = ReadInt(() => (int)all.Count, 0);
                for (var si = 1; si <= sCount; si++)
                {
                    object? shObj = null;
                    try { shObj = all.Item(si); } catch { continue; }
                    if (shObj == null) continue;
                    dynamic sh = shObj;
                    try
                    {
                        if (ReadBool(() => (bool)sh.Locked)) sh.Locked = false;
                    }
                    catch { }
                    sr.Add(sh);
                    added++;
                }
            }
        }

        return added > 0 ? sr : null;
    }

    public static ToolsOperationResult ConvertColors(
        ToolsScope scope,
        bool targetCmyk,
        bool convertFillsAndGradients,
        bool convertOutlines,
        bool convertBitmaps)
    {
        var result = new ToolsOperationResult();
        if (!convertFillsAndGradients && !convertOutlines && !convertBitmaps)
        {
            result.Message = "Select at least one element type (Fills, Outlines, or Bitmaps).";
            return result;
        }

        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            result.Message = "CorelDRAW is not running.";
            return result;
        }

        dynamic? doc = null;
        var commandGroupStarted = false;
        var optimizationEnabled = false;
        var targetLabel = targetCmyk ? "CMYK" : "RGB";
        var targetColorType = targetCmyk ? CdrColorCmyk : CdrColorRgb;
        var targetImageType = targetCmyk ? CdrImageCmyk : CdrImageRgb;

        try
        {
            doc = app.ActiveDocument;
            if (doc == null)
            {
                result.Message = "No active CorelDRAW document.";
                return result;
            }

            if (scope == ToolsScope.Selection)
            {
                dynamic? selRange = app.ActiveSelectionRange;
                if (selRange == null || ReadInt(() => (int)selRange!.Count, 0) == 0)
                {
                    result.Message = "Please select one or more objects in CorelDRAW first.";
                    return result;
                }
            }

            var scopeLabel = scope switch
            {
                ToolsScope.AllPages => "All Pages",
                ToolsScope.Selection => "Selection",
                _ => "Current Page"
            };

            doc.BeginCommandGroup($"CorelMate: Convert to {targetLabel}");
            commandGroupStarted = true;
            try { app.Optimization = true; optimizationEnabled = true; } catch { }

            var processed = 0;
            var skipped = 0;

            if (scope == ToolsScope.Selection)
            {
                ConvertColorsInRangeRecursive(
                    app.ActiveSelectionRange, targetColorType, targetImageType,
                    convertFillsAndGradients, convertOutlines, convertBitmaps,
                    ref processed, ref skipped, new HashSet<int>());
            }
            else if (scope == ToolsScope.AllPages)
            {
                dynamic pages = doc.Pages;
                var total = Math.Max(1, ReadInt(() => (int)pages.Count, 1));
                for (var i = 1; i <= total; i++)
                {
                    dynamic? page = null;
                    try { page = pages.Item(i); } catch { continue; }
                    if (page == null) continue;
                    ConvertColorsInRangeRecursive(
                        page.Shapes.All(), targetColorType, targetImageType,
                        convertFillsAndGradients, convertOutlines, convertBitmaps,
                        ref processed, ref skipped, new HashSet<int>());
                }
            }
            else
            {
                dynamic? activePage = doc.ActivePage;
                if (activePage == null)
                {
                    result.Message = "No active page in CorelDRAW.";
                    return result;
                }
                ConvertColorsInRangeRecursive(
                    activePage.Shapes.All(), targetColorType, targetImageType,
                    convertFillsAndGradients, convertOutlines, convertBitmaps,
                    ref processed, ref skipped, new HashSet<int>());
            }

            result.Success = true;
            result.ProcessedCount = processed;
            result.SkippedCount = skipped;
            result.Message = processed > 0
                ? $"Converted {processed} object(s) to {targetLabel} ({scopeLabel})."
                : $"No convertible objects found in {scopeLabel}.";
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Color conversion failed: {ex.Message}";
            return result;
        }
        finally
        {
            if (optimizationEnabled)
            {
                try { app.Optimization = false; } catch { }
            }
            if (commandGroupStarted && doc is not null)
            {
                try { doc!.EndCommandGroup(); } catch { }
            }
            try { app.Refresh(); } catch { }
        }
    }

    public static ToolsOperationResult CopySelectionToPages(
        PageCopyTargetMode targetMode,
        string? customRangeText,
        bool skipSourcePage,
        PageCopyZOrder zOrder,
        PageCopyPlacement placement)
    {
        var result = new ToolsOperationResult();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            result.Message = "CorelDRAW is not running.";
            return result;
        }

        dynamic? doc = null;
        var commandGroupStarted = false;
        var optimizationEnabled = false;
        try
        {
            doc = app.ActiveDocument;
            if (doc == null)
            {
                result.Message = "No active CorelDRAW document.";
                return result;
            }

            dynamic? sourcePage = doc.ActivePage;
            if (sourcePage == null)
            {
                result.Message = "No active page in CorelDRAW.";
                return result;
            }

            dynamic? selRangeObj = null;
            try { selRangeObj = app.ActiveSelectionRange; } catch { }
            if (selRangeObj == null)
            {
                result.Message = "Select one or more objects in CorelDRAW first.";
                return result;
            }
            dynamic selRange = selRangeObj;
            var selCount = ReadInt(() => (int)selRange.Count, 0);
            if (selCount == 0)
            {
                result.Message = "Select one or more objects in CorelDRAW first.";
                return result;
            }

            var sourcePageIndex = Math.Max(1, ReadInt(() => (int)sourcePage.Index, 1));
            var totalPages = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));
            var targetPages = PageRangeParser.ResolveTargetPages(
                targetMode, customRangeText, totalPages, sourcePageIndex, skipSourcePage, out var rangeErr);

            if (targetPages.Count == 0)
            {
                result.Message = rangeErr;
                return result;
            }

            // Capture relative offset on source page BEFORE switching pages
            var srcPageLeftX = ReadDouble(() => (double)sourcePage.LeftX);
            var srcPageTopY = ReadDouble(() => (double)sourcePage.TopY);
            var relLeft = ReadDouble(() => (double)selRange.LeftX) - srcPageLeftX;
            var relTop = srcPageTopY - ReadDouble(() => (double)selRange.TopY);

            // Snapshot individual source shape IDs so we can restore selection on sourcePage
            var sourceShapes = new List<dynamic>(selCount);
            for (var i = 1; i <= selCount; i++)
            {
                try
                {
                    dynamic? sh = selRange.Item(i);
                    if (sh != null) sourceShapes.Add(sh);
                }
                catch { }
            }

            dynamic docPages = doc.Pages;
            var pageObjects = new Dictionary<int, dynamic>(targetPages.Count);
            foreach (var pIdx in targetPages)
            {
                try
                {
                    dynamic? pObj = docPages.Item(pIdx);
                    if (pObj != null) pageObjects[pIdx] = pObj;
                }
                catch { }
            }

            if (pageObjects.Count == 0)
            {
                result.Message = "Could not resolve any target pages in CorelDRAW.";
                return result;
            }

            var zLabel = zOrder switch
            {
                PageCopyZOrder.FullBack => "Full Back",
                PageCopyZOrder.FullFront => "Full Front",
                PageCopyZOrder.StepBackOne => "Back One",
                PageCopyZOrder.StepForwardOne => "Forward One",
                _ => "Active Layer"
            };

            doc.BeginCommandGroup($"CorelMate: Copy to {targetPages.Count} Page(s) ({zLabel})");
            commandGroupStarted = true;
            try { app.Optimization = true; optimizationEnabled = true; } catch { }

            var copiedPages = 0;
            var skippedPages = 0;

            foreach (var pIdx in targetPages)
            {
                if (!pageObjects.TryGetValue(pIdx, out var targetPage))
                {
                    skippedPages++;
                    continue;
                }

                try
                {
                    dynamic? targetLayer = ResolveTargetLayerForCopy(targetPage, zOrder);
                    if (targetLayer == null)
                    {
                        skippedPages++;
                        continue;
                    }

                    dynamic? copiedRangeObj = null;
                    if (pIdx == sourcePageIndex)
                    {
                        copiedRangeObj = selRange.Duplicate(0.0, 0.0);
                        if (copiedRangeObj != null)
                        {
                            dynamic dupRange = copiedRangeObj;
                            try { dupRange.MoveToLayer(targetLayer); } catch { }
                        }
                    }
                    else
                    {
                        copiedRangeObj = selRange.CopyToLayer(targetLayer);
                    }

                    if (copiedRangeObj == null)
                    {
                        skippedPages++;
                        continue;
                    }
                    dynamic copiedRange = copiedRangeObj;
                    if (ReadInt(() => (int)copiedRange.Count, 0) == 0)
                    {
                        skippedPages++;
                        continue;
                    }

                    // Activate targetPage so local coordinates match targetPage size/origin
                    try { targetPage.Activate(); } catch { }

                    if (placement == PageCopyPlacement.FitToPageSize)
                    {
                        var pageW = ReadDouble(() => (double)targetPage.SizeWidth);
                        var pageH = ReadDouble(() => (double)targetPage.SizeHeight);
                        if (pageW > 0 && pageH > 0)
                        {
                            try { copiedRange.SetSize(pageW, pageH); } catch { }
                        }
                        var dstCx = ReadDouble(() => (double)targetPage.CenterX);
                        var dstCy = ReadDouble(() => (double)targetPage.CenterY);
                        var curCx = ReadDouble(() => (double)copiedRange.CenterX);
                        var curCy = ReadDouble(() => (double)copiedRange.CenterY);
                        copiedRange.Move(dstCx - curCx, dstCy - curCy);
                    }
                    else if (placement == PageCopyPlacement.CenterOnPage)
                    {
                        var dstCx = ReadDouble(() => (double)targetPage.CenterX);
                        var dstCy = ReadDouble(() => (double)targetPage.CenterY);
                        var curCx = ReadDouble(() => (double)copiedRange.CenterX);
                        var curCy = ReadDouble(() => (double)copiedRange.CenterY);
                        copiedRange.Move(dstCx - curCx, dstCy - curCy);
                    }
                    else
                    {
                        var dstLeftX = ReadDouble(() => (double)targetPage.LeftX) + relLeft;
                        var dstTopY = ReadDouble(() => (double)targetPage.TopY) - relTop;
                        var curLeftX = ReadDouble(() => (double)copiedRange.LeftX);
                        var curTopY = ReadDouble(() => (double)copiedRange.TopY);
                        var dx = dstLeftX - curLeftX;
                        var dy = dstTopY - curTopY;
                        if (Math.Abs(dx) > 1e-6 || Math.Abs(dy) > 1e-6)
                        {
                            copiedRange.Move(dx, dy);
                        }
                    }

                    switch (zOrder)
                    {
                        case PageCopyZOrder.FullBack:
                            try { copiedRange.OrderToBack(); } catch { }
                            break;
                        case PageCopyZOrder.FullFront:
                            try { copiedRange.OrderToFront(); } catch { }
                            break;
                        case PageCopyZOrder.StepBackOne:
                            try { copiedRange.OrderBackOne(); } catch { }
                            break;
                        case PageCopyZOrder.StepForwardOne:
                            try { copiedRange.OrderForwardOne(); } catch { }
                            break;
                    }

                    copiedPages++;
                }
                catch
                {
                    skippedPages++;
                }
            }

            // Restore original active page & selection
            try { sourcePage.Activate(); } catch { }
            try
            {
                if (sourceShapes.Count > 0)
                {
                    dynamic restoreRange = app.CreateShapeRange();
                    foreach (var sh in sourceShapes) restoreRange.Add(sh);
                    restoreRange.CreateSelection();
                }
            }
            catch { }

            result.Success = copiedPages > 0;
            result.ProcessedCount = copiedPages;
            result.SkippedCount = skippedPages;
            result.Message = copiedPages > 0
                ? $"Copied {selCount} object(s) to {copiedPages} page(s) ({zLabel})" +
                  (skippedPages > 0 ? $" ({skippedPages} skipped)." : ".")
                : "Could not copy selection to target pages.";
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Copy to pages failed: {ex.Message}";
            return result;
        }
        finally
        {
            if (optimizationEnabled)
            {
                try { app.Optimization = false; } catch { }
            }
            if (commandGroupStarted && doc is not null)
            {
                try { doc!.EndCommandGroup(); } catch { }
            }
            try { app.Refresh(); } catch { }
        }
    }

    private static dynamic? ResolveTargetLayerForCopy(dynamic targetPage, PageCopyZOrder zOrder)
    {
        if (zOrder == PageCopyZOrder.FullBack || zOrder == PageCopyZOrder.FullFront)
        {
            try
            {
                object? layersObj = targetPage.Layers;
                if (layersObj != null)
                {
                    dynamic layers = layersObj;
                    var fromBottom = zOrder == PageCopyZOrder.FullBack;
                    object? cursorObj = fromBottom ? layers.Bottom : layers.Top;
                    var guard = 0;
                    while (cursorObj != null && guard++ < 64)
                    {
                        dynamic cursor = cursorObj;
                        var isSpecial = ReadBool(() => (bool)cursor.IsSpecialLayer);
                        var isMaster = ReadBool(() => (bool)cursor.Master);
                        var isVisible = ReadBool(() => (bool)cursor.Visible, true);
                        var isEditable = ReadBool(() => (bool)cursor.Editable, true);
                        if (!isSpecial && !isMaster && isVisible && isEditable)
                        {
                            return cursor;
                        }
                        cursorObj = fromBottom ? cursor.Above : cursor.Below;
                    }
                }
            }
            catch
            {
            }
        }

        try { return targetPage.ActiveLayer; } catch { return null; }
    }

    private static void ConvertTextInRangeRecursive(
        dynamic? range,
        bool unlockLockedShapes,
        ref int converted,
        ref int skipped,
        HashSet<int> visited)
    {
        if (range == null) return;
        int count;
        try { count = (int)range.Count; } catch { return; }

        // Snapshot shape references first so converting text inside the collection never shifts iteration indices
        var shapes = new List<dynamic>(count);
        for (var i = 1; i <= count; i++)
        {
            try
            {
                dynamic? sh = range.Item(i);
                if (sh != null) shapes.Add(sh);
            }
            catch { }
        }

        for (var i = shapes.Count - 1; i >= 0; i--)
        {
            dynamic shape = shapes[i];
            var id = ReadInt(() => (int)shape.StaticID);
            if (id != 0 && !visited.Add(id)) continue;

            var type = ReadInt(() => (int)shape.Type);

            try
            {
                dynamic? pc = shape.PowerClip;
                if (pc != null)
                {
                    dynamic pcObj = pc;
                    if (RangeContainsTextRecursive(pcObj.Shapes.All(), new HashSet<int>()))
                    {
                        if (ReadBool(() => (bool)shape.Locked) && unlockLockedShapes)
                        {
                            try { shape.Locked = false; } catch { }
                        }

                        pcObj.EnterEditMode();
                        try
                        {
                            ConvertTextInRangeRecursive(pcObj.Shapes.All(), unlockLockedShapes, ref converted, ref skipped, visited);
                        }
                        finally
                        {
                            try { pcObj.LeaveEditMode(); } catch { }
                        }
                    }
                }
            }
            catch { }

            if (type == CdrGroupShape)
            {
                try { ConvertTextInRangeRecursive(shape.Shapes.All(), unlockLockedShapes, ref converted, ref skipped, visited); } catch { }
            }
            else if (type == CdrTextShape)
            {
                var isLocked = ReadBool(() => (bool)shape.Locked);
                if (isLocked)
                {
                    if (!unlockLockedShapes)
                    {
                        skipped++;
                        continue;
                    }
                    try { shape.Locked = false; } catch { }
                }

                try
                {
                    shape.ConvertToCurves();
                    converted++;
                }
                catch
                {
                    skipped++;
                }
            }
        }
    }

    private static bool RangeContainsTextRecursive(dynamic? range, HashSet<int> visited)
    {
        if (range == null) return false;
        int count;
        try { count = (int)range.Count; } catch { return false; }

        for (var i = 1; i <= count; i++)
        {
            dynamic? sh = null;
            try { sh = range.Item(i); } catch { continue; }
            if (sh == null) continue;

            var id = ReadInt(() => (int)sh.StaticID);
            if (id != 0 && !visited.Add(id)) continue;

            var type = ReadInt(() => (int)sh.Type);
            if (type == CdrTextShape) return true;
            if (type == CdrGroupShape)
            {
                try { if (RangeContainsTextRecursive(sh.Shapes.All(), visited)) return true; } catch { }
            }
            try
            {
                dynamic? pc = sh.PowerClip;
                if (pc != null && RangeContainsTextRecursive(pc!.Shapes.All(), visited)) return true;
            }
            catch { }
        }

        return false;
    }

    private static void ConvertColorsInRangeRecursive(
        dynamic? range,
        int targetColorType,
        int targetImageType,
        bool convertFillsAndGradients,
        bool convertOutlines,
        bool convertBitmaps,
        ref int processed,
        ref int skipped,
        HashSet<int> visited)
    {
        if (range == null) return;
        int count;
        try { count = (int)range.Count; } catch { return; }

        var shapes = new List<dynamic>(count);
        for (var i = 1; i <= count; i++)
        {
            try
            {
                dynamic? sh = range.Item(i);
                if (sh != null) shapes.Add(sh);
            }
            catch { }
        }

        foreach (dynamic shape in shapes)
        {
            var id = ReadInt(() => (int)shape.StaticID);
            if (id != 0 && !visited.Add(id)) continue;

            var type = ReadInt(() => (int)shape.Type);

            try
            {
                dynamic? pc = shape.PowerClip;
                if (pc != null)
                {
                    dynamic pcObj = pc;
                    if (ReadInt(() => (int)pcObj.Shapes.Count, 0) > 0)
                    {
                        pcObj.EnterEditMode();
                        try
                        {
                            ConvertColorsInRangeRecursive(
                                pcObj.Shapes.All(), targetColorType, targetImageType,
                                convertFillsAndGradients, convertOutlines, convertBitmaps,
                                ref processed, ref skipped, visited);
                        }
                        finally
                        {
                            try { pcObj.LeaveEditMode(); } catch { }
                        }
                    }
                }
            }
            catch { }

            if (type == CdrGroupShape)
            {
                try
                {
                    ConvertColorsInRangeRecursive(
                        shape.Shapes.All(), targetColorType, targetImageType,
                        convertFillsAndGradients, convertOutlines, convertBitmaps,
                        ref processed, ref skipped, visited);
                }
                catch { }
                continue;
            }

            if (type == CdrBitmapShape)
            {
                if (!convertBitmaps) continue;
                try
                {
                    if (ReadInt(() => (int)shape.Bitmap.Mode, -1) != targetImageType)
                    {
                        shape.Bitmap.ConvertTo(targetImageType);
                    }
                    processed++;
                }
                catch
                {
                    skipped++;
                }
                continue;
            }

            var touched = false;
            if (convertFillsAndGradients && ReadBool(() => (bool)shape.CanHaveFill))
            {
                try
                {
                    var fillType = ReadInt(() => (int)shape.Fill.Type, CdrNoFill);
                    if (fillType == CdrUniformFill)
                    {
                        ConvertComColor(shape.Fill.UniformColor, targetColorType);
                        touched = true;
                    }
                    else if (fillType == CdrFountainFill)
                    {
                        foreach (dynamic fc in shape.Fill.Fountain.Colors)
                        {
                            ConvertComColor(fc.Color, targetColorType);
                        }
                        touched = true;
                    }
                }
                catch { }
            }

            if (convertOutlines && ReadBool(() => (bool)shape.CanHaveOutline))
            {
                try
                {
                    if (ReadInt(() => (int)shape.Outline.Type, CdrNoOutline) != CdrNoOutline)
                    {
                        ConvertComColor(shape.Outline.Color, targetColorType);
                        touched = true;
                    }
                }
                catch { }
            }

            if (touched) processed++;
        }
    }

    public static ToolsImageScanSnapshot ScanImagesForTools(ToolsScope scope)
    {
        var snapshot = new ToolsImageScanSnapshot();
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            snapshot.StatusMessage = "CorelDRAW not connected.";
            return snapshot;
        }

        snapshot.CorelConnected = true;
        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                snapshot.StatusMessage = "No open document.";
                return snapshot;
            }

            snapshot.HasActiveDocument = true;
            var fallbackCounter = 0;
            WalkBitmapsInScope((object)app, (object)doc, scope, enterPowerClipEditMode: false, (pageIdx, shape) =>
            {
                fallbackCounter++;
                var id = ReadInt(() => (int)shape.StaticID);
                var rawName = ReadString(() => (string)(shape.Name ?? string.Empty));
                var name = string.IsNullOrWhiteSpace(rawName) ? $"Image {fallbackCounter}" : rawName;
                var resX = ReadInt(() => (int)shape.Bitmap.ResolutionX);
                var resY = ReadInt(() => (int)shape.Bitmap.ResolutionY);
                var mode = ReadInt(() => (int)shape.Bitmap.Mode, -1);
                var pxW = ReadInt(() => (int)shape.Bitmap.SizeWidth);
                var pxH = ReadInt(() => (int)shape.Bitmap.SizeHeight);

                snapshot.Images.Add(new DockerImageItem
                {
                    PageIndex = pageIdx,
                    StaticId = id,
                    Name = name,
                    ResolutionX = resX,
                    ResolutionY = resY,
                    ModeCode = mode,
                    ModeLabel = ImageInspectionHelper.GetColorModeLabel(mode),
                    PixelWidth = pxW,
                    PixelHeight = pxH
                });
            });

            snapshot.SummaryText = ImageInspectionHelper.BuildSummaryText(snapshot.Images);
            snapshot.StatusMessage = snapshot.Images.Count > 0
                ? $"Found {snapshot.Images.Count} image(s)."
                : "No bitmap images in scope.";
            return snapshot;
        }
        catch (Exception ex)
        {
            snapshot.StatusMessage = $"Image scan failed: {ex.Message}";
            return snapshot;
        }
    }

    public static ToolsOperationResult ConvertImagesDpiAndColor(
        ToolsScope scope,
        bool applyDpi,
        int targetDpi,
        ImageTargetColorMode targetColor)
    {
        var result = new ToolsOperationResult();
        if (!applyDpi && targetColor == ImageTargetColorMode.Keep)
        {
            result.Message = "Select a target DPI or color mode.";
            return result;
        }

        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            result.Message = "CorelDRAW is not running.";
            return result;
        }

        dynamic? doc = null;
        var commandGroupStarted = false;
        var optimizationEnabled = false;
        try
        {
            doc = app.ActiveDocument;
            if (doc == null)
            {
                result.Message = "No active CorelDRAW document.";
                return result;
            }

            if (scope == ToolsScope.Selection)
            {
                dynamic? selRange = app.ActiveSelectionRange;
                if (selRange == null || ReadInt(() => (int)selRange!.Count, 0) == 0)
                {
                    result.Message = "Select one or more images first.";
                    return result;
                }
            }

            var safeDpi = Math.Max(36, Math.Min(2400, targetDpi));
            int? targetImgMode = targetColor switch
            {
                ImageTargetColorMode.Rgb => CdrImageRgb,
                ImageTargetColorMode.Cmyk => CdrImageCmyk,
                _ => null
            };

            var actionParts = new List<string>();
            if (applyDpi) actionParts.Add($"{safeDpi} DPI");
            if (targetColor == ImageTargetColorMode.Cmyk) actionParts.Add("CMYK");
            else if (targetColor == ImageTargetColorMode.Rgb) actionParts.Add("RGB");
            var label = string.Join(", ", actionParts);

            doc.BeginCommandGroup($"CorelMate: Images -> {label}");
            commandGroupStarted = true;
            try { app.Optimization = true; optimizationEnabled = true; } catch { }

            var found = 0;
            var updated = 0;
            var skipped = 0;

            WalkBitmapsInScope((object)app, (object)doc, scope, enterPowerClipEditMode: true, (_, shape) =>
            {
                found++;
                try
                {
                    try
                    {
                        if (ReadBool(() => (bool)shape.Locked)) shape.Locked = false;
                    }
                    catch { }

                    var changed = false;
                    if (applyDpi)
                    {
                        var curX = ReadInt(() => (int)shape.Bitmap.ResolutionX);
                        var curY = ReadInt(() => (int)shape.Bitmap.ResolutionY);
                        if (curX != safeDpi || curY != safeDpi)
                        {
                            shape.Bitmap.Resample(0, 0, true, (double)safeDpi, (double)safeDpi);
                            changed = true;
                        }
                    }

                    if (targetImgMode.HasValue)
                    {
                        var curMode = ReadInt(() => (int)shape.Bitmap.Mode, -1);
                        if (curMode != targetImgMode.Value)
                        {
                            shape.Bitmap.ConvertTo(targetImgMode.Value);
                            changed = true;
                        }
                    }

                    if (changed) updated++;
                }
                catch
                {
                    skipped++;
                }
            });

            result.Success = true;
            result.ProcessedCount = updated;
            result.SkippedCount = skipped;
            result.Message = found == 0
                ? "No bitmap images found in scope."
                : updated > 0
                    ? $"Updated {updated}/{found} image(s) ({label})."
                    : $"All {found} image(s) already {label}.";
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Image conversion failed: {ex.Message}";
            return result;
        }
        finally
        {
            if (optimizationEnabled)
            {
                try { app.Optimization = false; } catch { }
            }
            if (commandGroupStarted && doc is not null)
            {
                try { doc!.EndCommandGroup(); } catch { }
            }
            try { app.Refresh(); } catch { }
        }
    }

    public static void FocusShapeByStaticId(int pageIndex, int staticId)
    {
        if (staticId <= 0) return;
        var app = TryConnectRunningCorelDraw();
        if (app == null) return;

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null) return;

            dynamic? page = doc.ActivePage;
            if (pageIndex >= 1)
            {
                try
                {
                    dynamic targetPage = doc.Pages.Item(pageIndex);
                    targetPage.Activate();
                    page = targetPage;
                }
                catch { }
            }

            if (page == null) return;
            var shape = FindShapeByStaticIdRecursive(page.Shapes.All(), staticId, new HashSet<int>());
            if (shape != null)
            {
                try { doc.ClearSelection(); } catch { }
                shape.CreateSelection();
            }
        }
        catch
        {
        }
    }

    private static void WalkBitmapsInScope(
        object appObj,
        object docObj,
        ToolsScope scope,
        bool enterPowerClipEditMode,
        Action<int, dynamic> onBitmap)
    {
        dynamic app = appObj;
        dynamic doc = docObj;
        var visited = new HashSet<int>();
        if (scope == ToolsScope.Selection)
        {
            dynamic? activePage = doc.ActivePage;
            var activeIdx = activePage != null ? Math.Max(1, ReadInt(() => (int)activePage.Index, 1)) : 1;
            WalkBitmapsInRangeRecursive(app.ActiveSelectionRange, activeIdx, enterPowerClipEditMode, onBitmap, visited);
            return;
        }

        if (scope == ToolsScope.AllPages)
        {
            dynamic pages = doc.Pages;
            var total = Math.Max(1, ReadInt(() => (int)pages.Count, 1));
            for (var i = 1; i <= total; i++)
            {
                dynamic? page = null;
                try { page = pages.Item(i); } catch { continue; }
                if (page == null) continue;
                WalkBitmapsInRangeRecursive(page.Shapes.All(), i, enterPowerClipEditMode, onBitmap, visited);
            }
            return;
        }

        dynamic? curPage = doc.ActivePage;
        if (curPage == null) return;
        var curIdx = Math.Max(1, ReadInt(() => (int)curPage.Index, 1));
        WalkBitmapsInRangeRecursive(curPage.Shapes.All(), curIdx, enterPowerClipEditMode, onBitmap, visited);
    }

    private static void WalkBitmapsInRangeRecursive(
        dynamic? range,
        int pageIndex,
        bool enterPowerClipEditMode,
        Action<int, dynamic> onBitmap,
        HashSet<int> visited)
    {
        if (range == null) return;
        int count;
        try { count = (int)range.Count; } catch { return; }

        var shapes = new List<dynamic>(count);
        for (var i = 1; i <= count; i++)
        {
            try
            {
                dynamic? sh = range.Item(i);
                if (sh != null) shapes.Add(sh);
            }
            catch { }
        }

        foreach (dynamic shape in shapes)
        {
            var id = ReadInt(() => (int)shape.StaticID);
            if (id != 0 && !visited.Add(id)) continue;

            var type = ReadInt(() => (int)shape.Type);

            try
            {
                dynamic? pc = shape.PowerClip;
                if (pc != null)
                {
                    dynamic pcObj = pc;
                    if (ReadInt(() => (int)pcObj.Shapes.Count, 0) > 0)
                    {
                        if (enterPowerClipEditMode)
                        {
                            pcObj.EnterEditMode();
                            try
                            {
                                WalkBitmapsInRangeRecursive(pcObj.Shapes.All(), pageIndex, true, onBitmap, visited);
                            }
                            finally
                            {
                                try { pcObj.LeaveEditMode(); } catch { }
                            }
                        }
                        else
                        {
                            WalkBitmapsInRangeRecursive(pcObj.Shapes.All(), pageIndex, false, onBitmap, visited);
                        }
                    }
                }
            }
            catch { }

            if (type == CdrGroupShape)
            {
                try
                {
                    WalkBitmapsInRangeRecursive(shape.Shapes.All(), pageIndex, enterPowerClipEditMode, onBitmap, visited);
                }
                catch { }
                continue;
            }

            if (type == CdrBitmapShape)
            {
                onBitmap(pageIndex, shape);
            }
        }
    }

    private static void ConvertComColor(dynamic color, int targetColorType)
    {
        try
        {
            var currentType = ReadInt(() => (int)color.Type, -1);
            if (currentType == targetColorType) return;

            if (targetColorType == CdrColorRgb)
            {
                color.ConvertToRGB();
            }
            else if (targetColorType == CdrColorCmyk)
            {
                if (currentType == CdrColorPantone || currentType == CdrColorSpot)
                {
                    color.ConvertToRGB();
                }
                color.ConvertToCMYK();
            }
        }
        catch
        {
        }
    }

    private static string ReadDocumentName(dynamic doc)
    {
        var fileName = ReadString(() => (string)(doc.FileName ?? string.Empty));
        if (!string.IsNullOrWhiteSpace(fileName)) return fileName;
        var name = ReadString(() => (string)(doc.Name ?? string.Empty));
        return string.IsNullOrWhiteSpace(name) ? "Untitled Document" : name;
    }

    private static string ReadDocumentBaseName(dynamic doc, string fallback)
    {
        var full = ReadString(() => (string)(doc.FullFileName ?? string.Empty));
        var file = ReadString(() => (string)(doc.FileName ?? string.Empty));
        if (!string.IsNullOrWhiteSpace(full) && !string.IsNullOrWhiteSpace(file))
        {
            var baseName = Path.GetFileNameWithoutExtension(file);
            return string.IsNullOrWhiteSpace(baseName) ? fallback : baseName;
        }

        return fallback;
    }

    private static string ReadDefaultOutputDir(dynamic doc)
    {
        var full = ReadString(() => (string)(doc.FullFileName ?? string.Empty));
        if (!string.IsNullOrWhiteSpace(full))
        {
            var fp = ReadString(() => (string)(doc.FilePath ?? string.Empty));
            if (!string.IsNullOrWhiteSpace(fp))
            {
                return fp.TrimEnd('\\');
            }
        }

        return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }

    private static dynamic? _cachedApp;
    private static int _cachedAppPid;

    private static dynamic? TryConnectRunningCorelDraw()
    {
        var cachedOrRot = TryGetCachedOrRotCorelDraw();
        if (cachedOrRot != null)
        {
            return cachedOrRot;
        }

        var procs = Process.GetProcessesByName("CorelDRW");
        if (procs.Length == 0)
        {
            return null;
        }

        var progIds = new List<string>();
        var current = Process.GetCurrentProcess();
        var targetProc = string.Equals(current.ProcessName, "CorelDRW", StringComparison.OrdinalIgnoreCase)
            ? current
            : procs[0];
        try
        {
            var major = targetProc.MainModule?.FileVersionInfo.ProductMajorPart ?? 0;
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
                var comType = Type.GetTypeFromProgID(progId);
                if (comType != null)
                {
                    var inst = Activator.CreateInstance(comType);
                    if (inst != null)
                    {
                        _cachedApp = inst;
                        _cachedAppPid = targetProc.Id;
                        return inst;
                    }
                }
            }
            catch
            {
            }
        }

        return null;
    }

    private static int ReadInt(Func<int> getter, int fallback = 0)
    {
        try { return getter(); } catch { return fallback; }
    }

    private static double ReadDouble(Func<double> getter, double fallback = 0)
    {
        try { return getter(); } catch { return fallback; }
    }

    private static string ReadString(Func<string> getter)
    {
        try { return getter() ?? string.Empty; } catch { return string.Empty; }
    }

    private static string FallbackFont(string font)
        => string.IsNullOrWhiteSpace(font) ? "Default Font" : font;
}
