using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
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

internal sealed class IdCardFieldItem
{
    public int Index { get; set; }
    public int PageIndex { get; set; }
    public int StaticId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Font { get; set; } = string.Empty;
    public double SizePt { get; set; }
    public double XMm { get; set; }
    public double YMm { get; set; }
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }
    public string ColorHex { get; set; } = "#000000";

    public string DisplayTitle => string.IsNullOrWhiteSpace(Name) ? $"Text #{StaticId}" : Name;

    public string PreviewText
    {
        get
        {
            var single = (Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
            return single.Length <= 42 ? single : single.Substring(0, 41) + "…";
        }
    }

    public string MetaLine => $"{(string.IsNullOrWhiteSpace(Font) ? "Default" : Font)} • {SizePt:0.#} pt";
}

internal sealed class IdCardDocumentSnapshot
{
    public bool CorelConnected { get; set; }
    public bool HasActiveDocument { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string BaseName { get; set; } = "Untitled_IDCard";
    public string DefaultOutputDir { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    public int ActivePageIndex { get; set; } = 1;
    public int PageCount { get; set; } = 1;
    public double PageWidthMm { get; set; }
    public double PageHeightMm { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public List<IdCardFieldItem> Fields { get; } = new();
}

internal sealed class IdCardExportResult
{
    public bool Success { get; set; }
    public string PdfPath { get; set; } = string.Empty;
    public string JsonPath { get; set; } = string.Empty;
    public int FieldCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

internal sealed class DocumentFontEntry
{
    public string FontName { get; set; } = string.Empty;
    public int ShapeCount { get; set; }
    public bool IsInstalled { get; set; }
    public string SourceNote { get; set; } = string.Empty;

    public string StatusBadge => IsInstalled ? "Installed" : "Missing";
    public string CountLabel => ShapeCount > 0 ? $"{ShapeCount} shape(s)" : "Doc font";
}

internal sealed class DocumentFontsSnapshot
{
    public bool CorelConnected { get; set; }
    public bool HasActiveDocument { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentFullPath { get; set; } = string.Empty;
    public bool IsDirty { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public List<DocumentFontEntry> Fonts { get; } = new();
}

internal sealed class CurveFontsResult
{
    public bool Success { get; set; }
    public int CurvedCount { get; set; }
    public int SkippedCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Safe late-bound COM bridge used by CorelDRAW right-side WPF Dockers.
/// Never launches a new CorelDRW process if CorelDRAW is not currently running.
/// </summary>
internal static class CorelDrawDockerBridge
{
    private const int CdrMillimeter = 3;
    private const int CdrTextShape = 6;
    private const int CdrGroupShape = 7;
    private const int CdrUniformFill = 1;
    private const int PdfWholeDocument = 0;
    private const int PdfCurrentPage = 1;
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

    public static IdCardDocumentSnapshot InspectActiveDocumentForIdCard(bool allPages)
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
            snapshot.BaseName = ReadDocumentBaseName(doc, "Untitled_IDCard");
            snapshot.DefaultOutputDir = ReadDefaultOutputDir(doc);
            snapshot.PageCount = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));

            dynamic? activePage = doc.ActivePage;
            snapshot.ActivePageIndex = activePage != null ? Math.Max(1, ReadInt(() => (int)activePage.Index, 1)) : 1;

            if (activePage != null)
            {
                snapshot.PageWidthMm = ToMillimeters(doc, ReadDouble(() => (double)activePage.SizeWidth));
                snapshot.PageHeightMm = ToMillimeters(doc, ReadDouble(() => (double)activePage.SizeHeight));
            }

            var index = 0;
            if (allPages)
            {
                for (var p = 1; p <= snapshot.PageCount; p++)
                {
                    dynamic? page = null;
                    try { page = doc.Pages(p); } catch { continue; }
                    if (page == null) continue;
                    CollectPageFields(doc, page, p, snapshot.Fields, ref index);
                }
            }
            else if (activePage != null)
            {
                CollectPageFields(doc, activePage, snapshot.ActivePageIndex, snapshot.Fields, ref index);
            }

            snapshot.StatusMessage = $"{snapshot.DocumentName} • Page {snapshot.ActivePageIndex}/{snapshot.PageCount} ({snapshot.PageWidthMm:0.#} × {snapshot.PageHeightMm:0.#} mm)";
        }
        catch (Exception ex)
        {
            snapshot.StatusMessage = $"Inspect error: {ex.Message}";
        }

        return snapshot;
    }

    public static bool SelectShapeOnActivePage(int staticId)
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

            var shapes = new List<dynamic>();
            CollectTextShapesRecursive(page.Shapes.All(), shapes, new HashSet<int>());
            foreach (dynamic shape in shapes)
            {
                if (ReadInt(() => (int)shape.StaticID) == staticId)
                {
                    shape.CreateSelection();
                    try { app.Refresh(); } catch { }
                    return true;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    public static bool RenameShapeOnActivePage(int staticId, string newName, out string message)
    {
        if (staticId <= 0 || string.IsNullOrWhiteSpace(newName))
        {
            message = "Select a field and enter a non-empty name.";
            return false;
        }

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

            dynamic? page = doc.ActivePage;
            if (page == null)
            {
                message = "No active page.";
                return false;
            }

            var shapes = new List<dynamic>();
            CollectTextShapesRecursive(page.Shapes.All(), shapes, new HashSet<int>());
            foreach (dynamic shape in shapes)
            {
                if (ReadInt(() => (int)shape.StaticID) == staticId)
                {
                    doc.BeginCommandGroup("CorelMate: Rename Field");
                    try
                    {
                        shape.Name = newName.Trim();
                    }
                    finally
                    {
                        doc.EndCommandGroup();
                        try { app.Refresh(); } catch { }
                    }

                    message = $"Renamed field to '{newName.Trim()}'.";
                    return true;
                }
            }

            message = "Selected field no longer exists on the active page.";
            return false;
        }
        catch (Exception ex)
        {
            message = $"Rename error: {ex.Message}";
            return false;
        }
    }

    public static IdCardExportResult ExportIdCardTemplate(
        string outputDirectory,
        bool exportPdf,
        bool exportJson,
        bool allPages)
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

            var outDir = string.IsNullOrWhiteSpace(outputDirectory)
                ? ReadDefaultOutputDir(doc)
                : outputDirectory.Trim();
            Directory.CreateDirectory(outDir);

            var snapshot = InspectActiveDocumentForIdCard(allPages);
            var pdfPath = Path.Combine(outDir, $"{snapshot.BaseName}_Template.pdf");
            var jsonPath = Path.Combine(outDir, $"{snapshot.BaseName}_Fields.json");

            if (exportJson)
            {
                var json = BuildIdCardFieldsJson(snapshot);
                File.WriteAllText(jsonPath, json, new UTF8Encoding(false));
                result.JsonPath = jsonPath;
            }

            if (exportPdf)
            {
                dynamic pdf = doc.PDFSettings;
                pdf.Reset();
                pdf.PublishRange = allPages && snapshot.PageCount > 1 ? PdfWholeDocument : PdfCurrentPage;
                if (!allPages || snapshot.PageCount <= 1)
                {
                    pdf.PageRange = snapshot.ActivePageIndex.ToString(CultureInfo.InvariantCulture);
                }
                pdf.ColorMode = PdfColorNative;
                pdf.TextAsCurves = false;
                pdf.EmbedBaseFonts = true;
                pdf.EmbedFonts = true;
                pdf.Linearize = false;
                doc.PublishToPDF(pdfPath);
                result.PdfPath = pdfPath;
            }

            result.Success = true;
            result.FieldCount = snapshot.Fields.Count;
            result.Message = $"Exported {snapshot.Fields.Count} field(s) to {Path.GetFileName(outDir)}.";
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Export failed: {ex.Message}";
            return result;
        }
    }

    public static DocumentFontsSnapshot InspectActiveDocumentFonts()
    {
        var snapshot = new DocumentFontsSnapshot();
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
                snapshot.StatusMessage = "No open document. Use Open .cdr below.";
                return snapshot;
            }

            snapshot.HasActiveDocument = true;
            snapshot.DocumentName = ReadDocumentName(doc);
            snapshot.DocumentFullPath = ReadString(() => (string)(doc.FullFileName ?? string.Empty));
            try { snapshot.IsDirty = (bool)doc.Dirty; } catch { }

            var installedFamilies = GoogleFontsInstaller.GetInstalledFontFamilySet();
            var countsByFont = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            var pageCount = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));
            for (var p = 1; p <= pageCount; p++)
            {
                dynamic? page = null;
                try { page = doc.Pages(p); } catch { continue; }
                if (page == null) continue;

                var textShapes = new List<dynamic>();
                CollectTextShapesRecursive(page.Shapes.All(), textShapes, new HashSet<int>());
                foreach (dynamic shape in textShapes)
                {
                    var fontName = ReadString(() => (string)(shape.Text.Story.Font ?? string.Empty)).Trim();
                    if (string.IsNullOrEmpty(fontName)) continue;

                    countsByFont[fontName] = countsByFont.TryGetValue(fontName, out var cur) ? cur + 1 : 1;
                }
            }

            // Include document.FontList entries that may sit on master layers or styles
            try
            {
                dynamic? fontList = doc.FontList;
                if (fontList != null)
                {
                    var flCount = ReadInt(() => (int)fontList.Count);
                    for (var i = 1; i <= flCount; i++)
                    {
                        var fName = ReadString(() => (string)(fontList.Item(i) ?? string.Empty)).Trim();
                        if (!string.IsNullOrEmpty(fName) && !countsByFont.ContainsKey(fName))
                        {
                            countsByFont[fName] = 0;
                        }
                    }
                }
            }
            catch
            {
            }

            var missingCount = 0;
            foreach (var kvp in countsByFont)
            {
                var isInstalled = GoogleFontsInstaller.IsFontInstalled(kvp.Key, installedFamilies);
                if (!isInstalled) missingCount++;

                snapshot.Fonts.Add(new DocumentFontEntry
                {
                    FontName = kvp.Key,
                    ShapeCount = kvp.Value,
                    IsInstalled = isInstalled,
                    SourceNote = isInstalled ? "Ready on Windows" : "Missing locally"
                });
            }

            snapshot.Fonts.Sort((a, b) =>
            {
                var byMissing = a.IsInstalled.CompareTo(b.IsInstalled);
                return byMissing != 0
                    ? byMissing
                    : string.Compare(a.FontName, b.FontName, StringComparison.OrdinalIgnoreCase);
            });

            snapshot.StatusMessage = $"{snapshot.DocumentName} • {snapshot.Fonts.Count} font(s), {missingCount} missing";
        }
        catch (Exception ex)
        {
            snapshot.StatusMessage = $"Scan error: {ex.Message}";
        }

        return snapshot;
    }

    public static bool ForceCorelFontTableRefresh()
    {
        var app = TryConnectRunningCorelDraw();
        if (app == null) return false;

        try
        {
            app.ForceUpdateFontTable();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool OpenCdrDocument(
        string filePath,
        bool curveAfterOpen,
        bool curveAllText,
        ISet<string>? targetMissingFonts,
        out CurveFontsResult curveResult,
        out string message)
    {
        curveResult = new CurveFontsResult();
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            message = "Selected .cdr file does not exist.";
            return false;
        }

        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            message = "CorelDRAW is not running.";
            return false;
        }

        try
        {
            ForceCorelFontTableRefresh();
            dynamic? openedDoc = app.OpenDocument(filePath, 0);
            if (openedDoc == null)
            {
                message = "CorelDRAW did not return an opened document.";
                return false;
            }

            try { app.Activate(); } catch { }

            if (curveAfterOpen)
            {
                curveResult = CurveDocumentFontsInternal(app, openedDoc, curveAllText, targetMissingFonts);
                message = $"Opened '{Path.GetFileName(filePath)}'. {curveResult.Message}";
            }
            else
            {
                message = $"Opened '{Path.GetFileName(filePath)}'.";
            }

            try { app.Refresh(); } catch { }
            return true;
        }
        catch (Exception ex)
        {
            message = $"Open failed: {ex.Message}";
            return false;
        }
    }

    public static CurveFontsResult CurveActiveDocumentFonts(bool curveAllText, ISet<string>? targetFontNames)
    {
        var app = TryConnectRunningCorelDraw();
        if (app == null)
        {
            return new CurveFontsResult { Message = "CorelDRAW is not running." };
        }

        try
        {
            dynamic? doc = app.ActiveDocument;
            if (doc == null)
            {
                return new CurveFontsResult { Message = "No active document." };
            }

            return CurveDocumentFontsInternal(app, doc, curveAllText, targetFontNames);
        }
        catch (Exception ex)
        {
            return new CurveFontsResult { Message = $"Curve failed: {ex.Message}" };
        }
    }

    public static bool ReloadActiveDocument(out string message)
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

            var fullPath = ReadString(() => (string)(doc.FullFileName ?? string.Empty));
            if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
            {
                message = "Save the document first before reloading.";
                return false;
            }

            var dirty = false;
            try { dirty = (bool)doc.Dirty; } catch { }
            if (dirty)
            {
                message = "Active document has unsaved changes; save or close it manually before reopening.";
                return false;
            }

            doc.Close();
            ForceCorelFontTableRefresh();
            app.OpenDocument(fullPath, 0);
            try { app.Refresh(); } catch { }
            message = $"Reloaded '{Path.GetFileName(fullPath)}' with refreshed fonts.";
            return true;
        }
        catch (Exception ex)
        {
            message = $"Reload failed: {ex.Message}";
            return false;
        }
    }

    private static CurveFontsResult CurveDocumentFontsInternal(
        dynamic app,
        dynamic doc,
        bool curveAllText,
        ISet<string>? targetFontNames)
    {
        var result = new CurveFontsResult();
        var targets = new List<dynamic>();

        var pageCount = Math.Max(1, ReadInt(() => (int)doc.Pages.Count, 1));
        for (var p = 1; p <= pageCount; p++)
        {
            dynamic? page = null;
            try { page = doc.Pages(p); } catch { continue; }
            if (page == null) continue;

            var pageShapes = new List<dynamic>();
            CollectTextShapesRecursive(page.Shapes.All(), pageShapes, new HashSet<int>());
            foreach (dynamic shape in pageShapes)
            {
                if (curveAllText)
                {
                    targets.Add(shape);
                    continue;
                }

                var shapeFont = ReadString(() => (string)(shape.Text.Story.Font ?? string.Empty)).Trim();
                if (targetFontNames != null && targetFontNames.Contains(shapeFont))
                {
                    targets.Add(shape);
                }
            }
        }

        if (targets.Count == 0)
        {
            result.Success = true;
            result.Message = curveAllText
                ? "No editable text shapes found to curve."
                : "No missing-font text shapes found to curve.";
            return result;
        }

        doc.BeginCommandGroup("CorelMate: Curve Document Fonts");
        try
        {
            for (var i = targets.Count - 1; i >= 0; i--)
            {
                dynamic shape = targets[i];
                try
                {
                    var isLocked = false;
                    try { isLocked = (bool)shape.Locked; } catch { }
                    if (isLocked)
                    {
                        shape.Locked = false;
                    }

                    shape.ConvertToCurves();
                    result.CurvedCount++;
                }
                catch
                {
                    result.SkippedCount++;
                }
            }
        }
        finally
        {
            doc.EndCommandGroup();
            try { app.Refresh(); } catch { }
        }

        result.Success = result.CurvedCount > 0 || result.SkippedCount == 0;
        result.Message = $"Curved {result.CurvedCount} text shape(s)" +
                         (result.SkippedCount > 0 ? $" ({result.SkippedCount} skipped)." : ".");
        return result;
    }

    private static void CollectPageFields(dynamic doc, dynamic page, int pageIndex, List<IdCardFieldItem> fields, ref int runningIndex)
    {
        var shapes = new List<dynamic>();
        CollectTextShapesRecursive(page.Shapes.All(), shapes, new HashSet<int>());

        foreach (dynamic shape in shapes)
        {
            runningIndex++;
            var id = ReadInt(() => (int)shape.StaticID);
            var name = ReadString(() => (string)(shape.Name ?? string.Empty));
            var text = ReadString(() => (string)(shape.Text.Story.Text ?? string.Empty));
            var font = ReadString(() => (string)(shape.Text.Story.Font ?? string.Empty));
            var sizePt = ReadDouble(() => (double)shape.Text.Story.Size, 10.0);
            var xMm = ToMillimeters(doc, ReadDouble(() => (double)shape.PositionX));
            var yMm = ToMillimeters(doc, ReadDouble(() => (double)shape.PositionY));
            var wMm = ToMillimeters(doc, ReadDouble(() => (double)shape.SizeWidth));
            var hMm = ToMillimeters(doc, ReadDouble(() => (double)shape.SizeHeight));

            fields.Add(new IdCardFieldItem
            {
                Index = runningIndex,
                PageIndex = pageIndex,
                StaticId = id,
                Name = name,
                Text = text,
                Font = font,
                SizePt = sizePt,
                XMm = xMm,
                YMm = yMm,
                WidthMm = wMm,
                HeightMm = hMm,
                ColorHex = ReadShapeRgbHex(shape)
            });
        }
    }

    internal static string BuildIdCardFieldsJson(IdCardDocumentSnapshot snapshot)
    {
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.Append("  \"document\": \"").Append(EscapeJson(snapshot.BaseName)).AppendLine("\",");
        sb.Append("  \"pageIndex\": ").Append(snapshot.ActivePageIndex.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("  \"pageWidthMm\": ").Append(snapshot.PageWidthMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("  \"pageHeightMm\": ").Append(snapshot.PageHeightMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.AppendLine("  \"fields\": [");

        for (var i = 0; i < snapshot.Fields.Count; i++)
        {
            var f = snapshot.Fields[i];
            var cleanText = (f.Text ?? string.Empty).Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ");
            sb.AppendLine("    {");
            sb.Append("      \"page\": ").Append(f.PageIndex.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"name\": \"").Append(EscapeJson(f.Name)).AppendLine("\",");
            sb.Append("      \"text\": \"").Append(EscapeJson(cleanText)).AppendLine("\",");
            sb.Append("      \"font\": \"").Append(EscapeJson(f.Font)).AppendLine("\",");
            sb.Append("      \"sizePt\": ").Append(f.SizePt.ToString("0.0", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"xMm\": ").Append(f.XMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"yMm\": ").Append(f.YMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"widthMm\": ").Append(f.WidthMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"heightMm\": ").Append(f.HeightMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"color\": \"").Append(EscapeJson(f.ColorHex)).AppendLine("\"");
            sb.Append("    }");
            sb.AppendLine(i < snapshot.Fields.Count - 1 ? "," : string.Empty);
        }

        sb.AppendLine("  ]");
        sb.Append("}");
        return sb.ToString();
    }

    private static string EscapeJson(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var sb = new StringBuilder(value!.Length + 8);
        foreach (var ch in value)
        {
            switch (ch)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (ch < ' ')
                    {
                        sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                    break;
            }
        }
        return sb.ToString();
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
        try
        {
            if ((int)shape.Fill.Type == CdrUniformFill)
            {
                dynamic color = shape.Fill.UniformColor;
                var r = Math.Max(0, Math.Min(255, ReadInt(() => (int)color.RGBRed)));
                var g = Math.Max(0, Math.Min(255, ReadInt(() => (int)color.RGBGreen)));
                var b = Math.Max(0, Math.Min(255, ReadInt(() => (int)color.RGBBlue)));
                return $"#{r:X2}{g:X2}{b:X2}";
            }
        }
        catch
        {
        }

        return "#000000";
    }

    private static double ToMillimeters(dynamic doc, double valueInDocUnits)
    {
        try
        {
            return (double)doc.ToUnits(valueInDocUnits, CdrMillimeter);
        }
        catch
        {
            return valueInDocUnits;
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

    private static dynamic? TryConnectRunningCorelDraw()
    {
        if (Process.GetProcessesByName("CorelDRW").Length == 0)
        {
            return null;
        }

        try
        {
            return Marshal.GetActiveObject("CorelDRAW.Application");
        }
        catch
        {
            try
            {
                var comType = Type.GetTypeFromProgID("CorelDRAW.Application");
                return comType != null ? Activator.CreateInstance(comType) : null;
            }
            catch
            {
                return null;
            }
        }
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
