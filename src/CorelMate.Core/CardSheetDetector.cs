using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CorelMate.Core;

public enum SheetScopeMode
{
    AllPages,
    CurrentPage,
    Selection
}

public sealed class SheetShapeInput
{
    public int PageIndex { get; set; } = 1;
    public int StaticId { get; set; }
    public string ShapeType { get; set; } = "rectangle";
    public string Name { get; set; } = string.Empty;
    public bool HasPowerClip { get; set; }
    public bool HasOutline { get; set; }
    public bool HasFill { get; set; }
    public string PreviewText { get; set; } = string.Empty;
    public double XMm { get; set; }
    public double YMm { get; set; }
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }

    public double RightMm => XMm + WidthMm;
    public double BottomMm => YMm + HeightMm;
    public double CenterXMm => XMm + WidthMm / 2.0;
    public double CenterYMm => YMm + HeightMm / 2.0;
    public double AreaMm2 => Math.Max(0.0, WidthMm) * Math.Max(0.0, HeightMm);
}

public sealed class SheetPageInput
{
    public int PageIndex { get; set; } = 1;
    public double PageWidthMm { get; set; }
    public double PageHeightMm { get; set; }
    public List<SheetShapeInput> Shapes { get; } = new List<SheetShapeInput>();
}

public sealed class DetectedSheetCard
{
    public int CardIndex { get; set; }
    public int SourcePageIndex { get; set; } = 1;
    public double XMm { get; set; }
    public double YMm { get; set; }
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }
    public double CenterXMm => XMm + WidthMm / 2.0;
    public double CenterYMm => YMm + HeightMm / 2.0;
    public int ContainerShapeStaticId { get; set; }
    public List<int> ShapeStaticIds { get; } = new List<int>();
    public string PreviewLabel { get; set; } = string.Empty;
    public string DetectionMethod { get; set; } = "frame";

    public string DisplayTitle => $"Card #{CardIndex} • Page {SourcePageIndex}";
    public string DisplayMeta =>
        string.IsNullOrWhiteSpace(PreviewLabel)
            ? $"{WidthMm:0.#} × {HeightMm:0.#} mm • {ShapeStaticIds.Count} item(s)"
            : $"{WidthMm:0.#} × {HeightMm:0.#} mm • {PreviewLabel}";
}

public sealed class DetectedSheetPageSummary
{
    public int PageIndex { get; set; } = 1;
    public double PageWidthMm { get; set; }
    public double PageHeightMm { get; set; }
    public bool AlreadySingleCardPage { get; set; }
    public int ColumnCount { get; set; }
    public int RowCount { get; set; }
    public List<DetectedSheetCard> Cards { get; } = new List<DetectedSheetCard>();
    public List<int> OrphanSheetShapeIds { get; } = new List<int>();
}

public sealed class CardSheetPlan
{
    public SheetScopeMode Scope { get; set; } = SheetScopeMode.AllPages;
    public string DocumentName { get; set; } = "Untitled Document";
    public int TotalSourcePages { get; set; }
    public int PagesWithCards { get; set; }
    public int NeedsSplitPageCount { get; set; }
    public int TotalCards { get; set; }
    public int SplitCandidateCards { get; set; }
    public double CanonicalCardWidthMm { get; set; }
    public double CanonicalCardHeightMm { get; set; }
    public string CardOrientation { get; set; } = "landscape";
    public bool HasMixedSizes { get; set; }
    public string StatusSummary { get; set; } = string.Empty;
    public List<DetectedSheetPageSummary> PageSummaries { get; } = new List<DetectedSheetPageSummary>();
    public List<DetectedSheetCard> Cards { get; } = new List<DetectedSheetCard>();
}

public sealed class CardSheetSplitOptions
{
    public bool ResizePageToCardSize { get; set; } = true;
    public bool CenterCardOnPage { get; set; } = true;
    public bool GroupEachCard { get; set; }
    public bool RemoveOrphanSheetChrome { get; set; } = true;
}

/// <summary>
/// Pure geometric analyzer that detects repeating ID cards, outpasses, or badges
/// laid out across one or more CorelDRAW sheet pages (grouped, PowerClipped, framed,
/// or ungrouped grid layouts) and orders them cleanly in reading order for splitting.
/// </summary>
public static class CardSheetDetector
{
    private const double MinCardDimMm = 18.0;
    private const double MinCardSmallerDimMm = 12.0;

    private sealed class SlotBox
    {
        public double XMm { get; set; }
        public double YMm { get; set; }
        public double WidthMm { get; set; }
        public double HeightMm { get; set; }
        public double RightMm => XMm + WidthMm;
        public double BottomMm => YMm + HeightMm;
        public double CenterXMm => XMm + WidthMm / 2.0;
        public double CenterYMm => YMm + HeightMm / 2.0;
        public double AreaMm2 => Math.Max(0.0, WidthMm) * Math.Max(0.0, HeightMm);
        public int ContainerShapeStaticId { get; set; }
        public string Method { get; set; } = "frame";
        public HashSet<int> SeedShapeIds { get; } = new HashSet<int>();
    }

    public static CardSheetPlan AnalyzeDocument(
        string documentName,
        IList<SheetPageInput> pages,
        SheetScopeMode scope)
    {
        var plan = new CardSheetPlan
        {
            Scope = scope,
            DocumentName = string.IsNullOrWhiteSpace(documentName) ? "Untitled Document" : documentName,
            TotalSourcePages = pages?.Count ?? 0
        };

        if (pages == null || pages.Count == 0)
        {
            plan.StatusSummary = "No pages found to scan.";
            return plan;
        }

        // Pass 1: Detect per-page card slots independently to establish canonical card dimensions.
        var pass1Summaries = new List<DetectedSheetPageSummary>(pages.Count);
        foreach (var page in pages)
        {
            pass1Summaries.Add(AnalyzeSinglePage(page, scope, hintWidthMm: 0, hintHeightMm: 0));
        }

        // Determine canonical (dominant) card size across multi-card pages first, then all detected cards.
        var multiPageCards = pass1Summaries
            .Where(p => p.Cards.Count >= 2)
            .SelectMany(p => p.Cards)
            .ToList();
        var sizeSourceCards = multiPageCards.Count > 0
            ? multiPageCards
            : pass1Summaries.SelectMany(p => p.Cards).ToList();

        double hintW = 0;
        double hintH = 0;
        if (sizeSourceCards.Count > 0)
        {
            var dominantCluster = BuildSizeClustersFromCards(sizeSourceCards)
                .OrderByDescending(c => c.Count)
                .ThenByDescending(c => c.WidthMm * c.HeightMm)
                .FirstOrDefault();

            if (dominantCluster != null)
            {
                hintW = dominantCluster.WidthMm;
                hintH = dominantCluster.HeightMm;
            }
        }

        // Pass 2: Re-evaluate pages that had <= 1 detected cards using canonical hint (catches 1 leftover card on last page)
        // and mark pages that already equal a single card-sized page.
        var finalSummaries = new List<DetectedSheetPageSummary>(pages.Count);
        for (var i = 0; i < pages.Count; i++)
        {
            var pInput = pages[i];
            var p1 = pass1Summaries[i];

            var matchesHintPageSize = hintW > 0 && hintH > 0 &&
                IsSameDimPair(pInput.PageWidthMm, pInput.PageHeightMm, hintW, hintH, tolMm: 2.0);
            var isStandaloneCardPage = p1.Cards.Count == 0 &&
                pInput.Shapes != null && pInput.Shapes.Count > 0 &&
                pInput.PageWidthMm >= MinCardSmallerDimMm && pInput.PageHeightMm >= MinCardSmallerDimMm &&
                Math.Max(pInput.PageWidthMm, pInput.PageHeightMm) <= 155.0 &&
                Math.Min(pInput.PageWidthMm, pInput.PageHeightMm) <= 115.0;

            if (scope != SheetScopeMode.Selection && (matchesHintPageSize || isStandaloneCardPage))
            {
                var single = new DetectedSheetPageSummary
                {
                    PageIndex = pInput.PageIndex,
                    PageWidthMm = pInput.PageWidthMm,
                    PageHeightMm = pInput.PageHeightMm,
                    AlreadySingleCardPage = true,
                    ColumnCount = 1,
                    RowCount = 1
                };
                finalSummaries.Add(single);
                continue;
            }

            if (p1.Cards.Count <= 1 && hintW > 0 && hintH > 0)
            {
                var p2 = AnalyzeSinglePage(pInput, scope, hintW, hintH);
                finalSummaries.Add(p2.Cards.Count >= p1.Cards.Count ? p2 : p1);
            }
            else
            {
                finalSummaries.Add(p1);
            }
        }

        var globalCardIdx = 1;
        var allCards = new List<DetectedSheetCard>();
        foreach (var summary in finalSummaries)
        {
            plan.PageSummaries.Add(summary);
            if (summary.Cards.Count > 0)
            {
                plan.PagesWithCards++;
                if (!summary.AlreadySingleCardPage &&
                    (summary.Cards.Count >= 2 ||
                     scope == SheetScopeMode.Selection ||
                     (summary.Cards.Count == 1 && !IsSameDimPair(summary.PageWidthMm, summary.PageHeightMm, summary.Cards[0].WidthMm, summary.Cards[0].HeightMm, 2.0))))
                {
                    plan.NeedsSplitPageCount++;
                    plan.SplitCandidateCards += summary.Cards.Count;
                }
            }

            foreach (var card in summary.Cards)
            {
                card.CardIndex = globalCardIdx++;
                allCards.Add(card);
            }
        }

        plan.Cards.AddRange(allCards);
        plan.TotalCards = allCards.Count;

        if (allCards.Count > 0)
        {
            var widths = allCards.Select(c => c.WidthMm).OrderBy(x => x).ToList();
            var heights = allCards.Select(c => c.HeightMm).OrderBy(x => x).ToList();
            plan.CanonicalCardWidthMm = Math.Round(Median(widths), 2);
            plan.CanonicalCardHeightMm = Math.Round(Median(heights), 2);
            plan.CardOrientation = plan.CanonicalCardWidthMm >= plan.CanonicalCardHeightMm ? "landscape" : "portrait";

            plan.HasMixedSizes = allCards.Any(c =>
                !IsSizeMatch(c.WidthMm, c.HeightMm, plan.CanonicalCardWidthMm, plan.CanonicalCardHeightMm));
        }

        if (plan.TotalCards == 0)
        {
            var alreadyCount = finalSummaries.Count(s => s.AlreadySingleCardPage);
            plan.StatusSummary = alreadyCount > 0
                ? $"Pages already sized to single cards ({hintW:0.#} × {hintH:0.#} mm)."
                : "No repeating multi-card layout detected.";
        }
        else if (plan.NeedsSplitPageCount == 0)
        {
            plan.StatusSummary = "All detected cards are already on card-sized pages.";
        }
        else
        {
            var sizeStr = $"{plan.CanonicalCardWidthMm:0.#} × {plan.CanonicalCardHeightMm:0.#} mm";
            plan.StatusSummary = plan.NeedsSplitPageCount == 1
                ? $"{plan.SplitCandidateCards} card(s) detected on Page {finalSummaries.First(s => s.Cards.Count > 0 && !s.AlreadySingleCardPage).PageIndex} ({sizeStr})."
                : $"{plan.SplitCandidateCards} card(s) detected across {plan.NeedsSplitPageCount} page(s) ({sizeStr}).";
        }

        return plan;
    }

    private static DetectedSheetPageSummary AnalyzeSinglePage(
        SheetPageInput page,
        SheetScopeMode scope,
        double hintWidthMm,
        double hintHeightMm)
    {
        var summary = new DetectedSheetPageSummary
        {
            PageIndex = page.PageIndex,
            PageWidthMm = page.PageWidthMm,
            PageHeightMm = page.PageHeightMm
        };

        var shapes = page.Shapes ?? new List<SheetShapeInput>();
        if (shapes.Count == 0) return summary;

        var pageArea = Math.Max(1.0, page.PageWidthMm * page.PageHeightMm);
        var hasHint = hintWidthMm > 0 && hintHeightMm > 0;

        // Exclude giant sheet-covering backgrounds (>= 85% of BOTH page axes or >= 72% of page area when smaller shapes exist)
        var nonFullPageShapes = FilterSheetBackgrounds(shapes, page.PageWidthMm, page.PageHeightMm, pageArea);
        if (nonFullPageShapes.Count == 0) return summary;

        // Tier 1: Repeating top-level Groups or PowerClip containers
        var tier1Candidates = nonFullPageShapes
            .Where(s => s.ShapeType == "group" || s.HasPowerClip)
            .ToList();
        var slots = FindBestRepeatingContainerSlots(
            tier1Candidates,
            nonFullPageShapes,
            pageArea,
            hasHint,
            hintWidthMm,
            hintHeightMm,
            allowSingleIfHinted: scope == SheetScopeMode.Selection || hasHint,
            method: "group",
            minCoverageRatio: 0.65);

        // Tier 2: Repeating outer graphic card frames (e.g., ungrouped rounded rectangles containing headers + text + photo)
        if (slots.Count == 0)
        {
            var tier2Candidates = nonFullPageShapes
                .Where(s => s.ShapeType != "text" &&
                            s.WidthMm >= MinCardDimMm &&
                            s.HeightMm >= MinCardSmallerDimMm)
                .ToList();

            slots = FindBestRepeatingContainerSlots(
                tier2Candidates,
                nonFullPageShapes,
                pageArea,
                hasHint,
                hintWidthMm,
                hintHeightMm,
                allowSingleIfHinted: scope == SheetScopeMode.Selection || hasHint,
                method: "frame",
                minCoverageRatio: 0.60);
        }

        // Tier 2b: Borderless cards anchored by repeating top/bottom bars or badges (e.g. header bar per card, no outer box)
        if (slots.Count == 0)
        {
            slots = FindRepeatingAnchorGridSlots(
                nonFullPageShapes,
                page.PageWidthMm,
                page.PageHeightMm,
                pageArea,
                hasHint,
                hintWidthMm,
                hintHeightMm);
        }

        // Tier 3: Borderless ungrouped cards separated by whitespace gutters (2D X/Y projections)
        if (slots.Count == 0)
        {
            slots = FindWhitespaceGridSlots(
                nonFullPageShapes,
                page.PageWidthMm,
                page.PageHeightMm,
                hasHint,
                hintWidthMm,
                hintHeightMm,
                allowSingleCardOnOversizedPage: scope == SheetScopeMode.Selection || hasHint);
        }

        // Tier 4: Connected-component clusters fallback for staggered ungrouped cards without outer frame
        if (slots.Count == 0 && nonFullPageShapes.Count >= 2)
        {
            slots = FindConnectedComponentSlots(
                nonFullPageShapes,
                page.PageWidthMm,
                page.PageHeightMm,
                hasHint,
                hintWidthMm,
                hintHeightMm);
        }

        if (slots.Count == 0) return summary;

        // Deduplicate any overlapping slots that represent the same card location, then sort top-to-bottom, left-to-right.
        slots = SortSlotsInReadingOrder(DeduplicateOverlappingSlots(slots), out var rows, out var cols);
        summary.RowCount = rows;
        summary.ColumnCount = cols;

        AssignShapesToSlots(shapes, slots, summary);
        return summary;
    }

    private static List<SheetShapeInput> FilterSheetBackgrounds(
        List<SheetShapeInput> shapes,
        double pageW,
        double pageH,
        double pageArea)
    {
        if (shapes.Count <= 1) return shapes.ToList();

        var filtered = shapes.Where(s =>
        {
            var coversAlmostWholePage = pageW > 0 && pageH > 0 &&
                ((s.WidthMm >= pageW * 0.88 && s.HeightMm >= pageH * 0.88) ||
                 s.AreaMm2 >= pageArea * 0.72);
            if (!coversAlmostWholePage) return true;

            // Only drop full-page shapes when multiple smaller interior shapes exist inside it
            var interiorCount = shapes.Count(other =>
                other.StaticId != s.StaticId &&
                other.AreaMm2 < s.AreaMm2 * 0.5 &&
                IsCenterInside(other.CenterXMm, other.CenterYMm, s.XMm, s.YMm, s.RightMm, s.BottomMm, 1.0));
            return interiorCount < 2;
        }).ToList();

        return filtered.Count > 0 ? filtered : shapes.ToList();
    }

    private static List<SlotBox> FindBestRepeatingContainerSlots(
        List<SheetShapeInput> candidates,
        List<SheetShapeInput> allNonBgShapes,
        double pageArea,
        bool hasHint,
        double hintW,
        double hintH,
        bool allowSingleIfHinted,
        string method,
        double minCoverageRatio)
    {
        if (candidates.Count == 0) return new List<SlotBox>();

        // Cluster shapes that have similar Width × Height
        var validCandidates = candidates
            .Where(c => c.WidthMm >= MinCardDimMm &&
                        c.HeightMm >= MinCardSmallerDimMm &&
                        c.AreaMm2 < pageArea * 0.68)
            .OrderByDescending(c => c.AreaMm2)
            .ToList();

        if (validCandidates.Count == 0) return new List<SlotBox>();

        var sizeClusters = new List<List<SheetShapeInput>>();
        foreach (var cand in validCandidates)
        {
            var placed = false;
            foreach (var cluster in sizeClusters)
            {
                var rep = cluster[0];
                if (IsSizeMatch(cand.WidthMm, cand.HeightMm, rep.WidthMm, rep.HeightMm))
                {
                    cluster.Add(cand);
                    placed = true;
                    break;
                }
            }

            if (!placed)
            {
                sizeClusters.Add(new List<SheetShapeInput> { cand });
            }
        }

        List<SlotBox>? bestSlots = null;
        double bestScore = -1;

        foreach (var cluster in sizeClusters)
        {
            // Group colocated shapes (e.g. stacked fill + outline card borders) into spatial slots
            var spatialSlots = BuildSpatialSlotsFromCluster(cluster, method);
            if (spatialSlots.Count == 0) continue;

            var matchesHint = hasHint && IsSizeMatch(
                spatialSlots[0].WidthMm, spatialSlots[0].HeightMm, hintW, hintH);

            if (spatialSlots.Count < 2 && !(allowSingleIfHinted && matchesHint))
            {
                continue;
            }

            // Verify this cluster actually encloses card contents (so inner header bars don't win over full card boxes)
            var coveredCount = CountCoveredShapes(allNonBgShapes, spatialSlots);
            var coverage = allNonBgShapes.Count > 0 ? (double)coveredCount / allNonBgShapes.Count : 0.0;
            if (coverage < minCoverageRatio && !(spatialSlots.Count >= 2 && coverage >= 0.45 && matchesHint))
            {
                continue;
            }

            // Reject if a smaller slot cluster sits cleanly INSIDE a larger already-viable cluster unless matching hint
            var medianArea = spatialSlots[0].WidthMm * spatialSlots[0].HeightMm;
            var score = (matchesHint ? 1_000_000.0 : 0.0)
                        + coverage * 100_000.0
                        + spatialSlots.Count * 1_000.0
                        + medianArea;

            if (score > bestScore)
            {
                bestScore = score;
                bestSlots = spatialSlots;
            }
        }

        return bestSlots ?? new List<SlotBox>();
    }

    private static List<SlotBox> BuildSpatialSlotsFromCluster(List<SheetShapeInput> cluster, string method)
    {
        var slots = new List<SlotBox>();
        foreach (var sh in cluster)
        {
            SlotBox? existing = null;
            foreach (var s in slots)
            {
                if (ComputeIoU(sh.XMm, sh.YMm, sh.RightMm, sh.BottomMm, s.XMm, s.YMm, s.RightMm, s.BottomMm) >= 0.65)
                {
                    existing = s;
                    break;
                }
            }

            if (existing != null)
            {
                existing.SeedShapeIds.Add(sh.StaticId);
                // Prefer group/filled/larger exact border as canonical container ID
                if (sh.ShapeType == "group" || sh.HasPowerClip)
                {
                    existing.ContainerShapeStaticId = sh.StaticId;
                }
            }
            else
            {
                var box = new SlotBox
                {
                    XMm = sh.XMm,
                    YMm = sh.YMm,
                    WidthMm = sh.WidthMm,
                    HeightMm = sh.HeightMm,
                    ContainerShapeStaticId = sh.StaticId,
                    Method = method
                };
                box.SeedShapeIds.Add(sh.StaticId);
                slots.Add(box);
            }
        }

        // Normalize card box size to median across slots for consistency when slight hairline differences exist
        if (slots.Count >= 2)
        {
            var medW = Median(slots.Select(s => s.WidthMm).OrderBy(x => x).ToList());
            var medH = Median(slots.Select(s => s.HeightMm).OrderBy(x => x).ToList());
            foreach (var s in slots)
            {
                if (Math.Abs(s.WidthMm - medW) <= 1.2 && Math.Abs(s.HeightMm - medH) <= 1.2)
                {
                    var cx = s.CenterXMm;
                    var cy = s.CenterYMm;
                    s.WidthMm = medW;
                    s.HeightMm = medH;
                    s.XMm = cx - medW / 2.0;
                    s.YMm = cy - medH / 2.0;
                }
            }
        }

        return slots;
    }

    private static List<SlotBox> FindRepeatingAnchorGridSlots(
        List<SheetShapeInput> nonBgShapes,
        double pageW,
        double pageH,
        double pageArea,
        bool hasHint,
        double hintW,
        double hintH)
    {
        var content = nonBgShapes.Where(s => !IsSheetSpanningCutline(s, pageW, pageH)).ToList();
        if (content.Count < 3) return new List<SlotBox>();

        var anchors = content
            .Where(s => s.ShapeType != "text" &&
                        s.WidthMm >= MinCardDimMm &&
                        s.HeightMm >= 3.0 &&
                        s.AreaMm2 < pageArea * 0.65)
            .OrderByDescending(s => s.WidthMm)
            .ThenByDescending(s => s.AreaMm2)
            .ToList();
        if (anchors.Count < 2) return new List<SlotBox>();

        var clusters = new List<List<SheetShapeInput>>();
        foreach (var sh in anchors)
        {
            var placed = false;
            foreach (var cl in clusters)
            {
                if (IsSizeMatch(sh.WidthMm, sh.HeightMm, cl[0].WidthMm, cl[0].HeightMm))
                {
                    cl.Add(sh);
                    placed = true;
                    break;
                }
            }
            if (!placed) clusters.Add(new List<SheetShapeInput> { sh });
        }

        var minContentY = content.Min(s => s.YMm);
        var maxContentBottom = content.Max(s => s.BottomMm);

        foreach (var cluster in clusters)
        {
            var distinctSlots = BuildSpatialSlotsFromCluster(cluster, "grid");
            if (distinctSlots.Count < 2) continue;

            var anchorMinY = distinctSlots.Min(s => s.YMm);
            var anchorMaxB = distinctSlots.Max(s => s.BottomMm);
            var isTopAnchor = anchorMinY <= minContentY + 2.5;
            var isBottomAnchor = anchorMaxB >= maxContentBottom - 2.5;
            if (!isTopAnchor && !isBottomAnchor) continue;

            // Column X bands from anchor slots
            var xCols = MergeIntervals(distinctSlots.Select(s => (s.XMm, s.RightMm)), gapToleranceMm: 1.5);
            if (xCols.Count == 0) continue;

            // Row Y boundaries from anchor slots
            var orderedYAnchors = distinctSlots.OrderBy(s => s.YMm).ToList();
            var anchorRowMedH = Median(orderedYAnchors.Select(s => s.HeightMm).OrderBy(x => x).ToList());
            var yBandEdges = new List<double>();
            foreach (var a in orderedYAnchors)
            {
                var refY = isTopAnchor ? a.YMm : a.BottomMm;
                if (yBandEdges.Count == 0 || Math.Abs(refY - yBandEdges[yBandEdges.Count - 1]) > Math.Max(4.0, anchorRowMedH))
                {
                    yBandEdges.Add(refY);
                }
            }

            if (yBandEdges.Count < 2 && xCols.Count < 2) continue;

            var cells = new List<SlotBox>();
            for (var r = 0; r < yBandEdges.Count; r++)
            {
                var yStart = isTopAnchor
                    ? (r == 0 ? double.NegativeInfinity : yBandEdges[r] - 2.0)
                    : (r == 0 ? double.NegativeInfinity : yBandEdges[r - 1] + 2.0);
                var yEnd = isTopAnchor
                    ? (r == yBandEdges.Count - 1 ? double.PositiveInfinity : yBandEdges[r + 1] - 2.0)
                    : (r == yBandEdges.Count - 1 ? double.PositiveInfinity : yBandEdges[r] + 2.0);

                for (var c = 0; c < xCols.Count; c++)
                {
                    var (x1, x2) = xCols[c];
                    var cellShapes = content.Where(s =>
                        s.CenterXMm >= x1 - 2.0 &&
                        s.CenterXMm <= x2 + 2.0 &&
                        s.CenterYMm >= yStart &&
                        s.CenterYMm < yEnd).ToList();
                    if (cellShapes.Count == 0) continue;

                    var minX = cellShapes.Min(s => s.XMm);
                    var minY = cellShapes.Min(s => s.YMm);
                    var maxR = cellShapes.Max(s => s.RightMm);
                    var maxB = cellShapes.Max(s => s.BottomMm);
                    var w = maxR - minX;
                    var h = maxB - minY;
                    if (w < MinCardDimMm || h < MinCardSmallerDimMm) continue;

                    var box = new SlotBox
                    {
                        XMm = minX,
                        YMm = minY,
                        WidthMm = w,
                        HeightMm = h,
                        ContainerShapeStaticId = 0,
                        Method = "grid"
                    };
                    foreach (var cs in cellShapes) box.SeedShapeIds.Add(cs.StaticId);
                    cells.Add(box);
                }
            }

            if (cells.Count < 2) continue;

            var medW = Median(cells.Select(c => c.WidthMm).OrderBy(x => x).ToList());
            var medH = Median(cells.Select(c => c.HeightMm).OrderBy(x => x).ToList());
            var targetW = hasHint && IsSizeMatch(medW, medH, hintW, hintH, 0.12) ? hintW : medW;
            var targetH = hasHint && IsSizeMatch(medW, medH, hintW, hintH, 0.12) ? hintH : medH;

            var validCells = cells.Where(c => IsSizeMatch(c.WidthMm, c.HeightMm, targetW, targetH, 0.18)).ToList();
            if (validCells.Count >= Math.Max(2, (int)Math.Ceiling(cells.Count * 0.70)))
            {
                return validCells;
            }
        }

        return new List<SlotBox>();
    }

    private static List<SlotBox> FindWhitespaceGridSlots(
        List<SheetShapeInput> nonBgShapes,
        double pageW,
        double pageH,
        bool hasHint,
        double hintW,
        double hintH,
        bool allowSingleCardOnOversizedPage)
    {
        // Strip thin page-spanning cutlines before computing X/Y whitespace projections
        var contentShapes = nonBgShapes.Where(s => !IsSheetSpanningCutline(s, pageW, pageH)).ToList();
        if (contentShapes.Count < 2) return new List<SlotBox>();

        var xIntervals = MergeIntervals(
            contentShapes.Select(s => (s.XMm, s.RightMm)),
            gapToleranceMm: 1.5);
        var yIntervals = MergeIntervals(
            contentShapes.Select(s => (s.YMm, s.BottomMm)),
            gapToleranceMm: 1.5);

        if (xIntervals.Count == 0 || yIntervals.Count == 0) return new List<SlotBox>();
        var totalCells = xIntervals.Count * yIntervals.Count;
        if (totalCells < 2 && !allowSingleCardOnOversizedPage) return new List<SlotBox>();

        var rawCells = new List<SlotBox>();
        foreach (var (y1, y2) in yIntervals)
        {
            foreach (var (x1, x2) in xIntervals)
            {
                var cellShapes = contentShapes.Where(s =>
                    IsCenterInside(s.CenterXMm, s.CenterYMm, x1, y1, x2, y2, 0.5)).ToList();
                if (cellShapes.Count == 0) continue;

                var minX = cellShapes.Min(s => s.XMm);
                var minY = cellShapes.Min(s => s.YMm);
                var maxR = cellShapes.Max(s => s.RightMm);
                var maxB = cellShapes.Max(s => s.BottomMm);
                var w = maxR - minX;
                var h = maxB - minY;
                if (w < MinCardDimMm || h < MinCardSmallerDimMm) continue;

                var box = new SlotBox
                {
                    XMm = minX,
                    YMm = minY,
                    WidthMm = w,
                    HeightMm = h,
                    ContainerShapeStaticId = 0,
                    Method = "grid"
                };
                foreach (var cs in cellShapes) box.SeedShapeIds.Add(cs.StaticId);
                rawCells.Add(box);
            }
        }

        if (rawCells.Count < 2 && !(allowSingleCardOnOversizedPage && rawCells.Count == 1 && hasHint &&
                                   IsSizeMatch(rawCells[0].WidthMm, rawCells[0].HeightMm, hintW, hintH)))
        {
            return new List<SlotBox>();
        }

        // Verify cell size uniformity across populated grid cells
        var medW = Median(rawCells.Select(c => c.WidthMm).OrderBy(x => x).ToList());
        var medH = Median(rawCells.Select(c => c.HeightMm).OrderBy(x => x).ToList());
        var targetW = hasHint && Math.Abs(medW - hintW) <= Math.Max(4.0, hintW * 0.12) ? hintW : medW;
        var targetH = hasHint && Math.Abs(medH - hintH) <= Math.Max(4.0, hintH * 0.12) ? hintH : medH;

        var consistentCells = rawCells.Where(c =>
            c.WidthMm >= targetW * 0.65 && c.WidthMm <= targetW * 1.25 &&
            c.HeightMm >= targetH * 0.65 && c.HeightMm <= targetH * 1.25).ToList();

        if (consistentCells.Count < Math.Max(2, (int)Math.Ceiling(rawCells.Count * 0.65)) &&
            !(allowSingleCardOnOversizedPage && consistentCells.Count == 1 && hasHint))
        {
            return new List<SlotBox>();
        }

        // Standardize cell dimensions around median / hinted card dimensions while keeping each cell centered
        foreach (var c in consistentCells)
        {
            var cx = c.CenterXMm;
            var cy = c.CenterYMm;
            c.WidthMm = Math.Max(c.WidthMm, targetW);
            c.HeightMm = Math.Max(c.HeightMm, targetH);
            c.XMm = cx - c.WidthMm / 2.0;
            c.YMm = cy - c.HeightMm / 2.0;
        }

        return consistentCells;
    }

    private static List<SlotBox> FindConnectedComponentSlots(
        List<SheetShapeInput> nonBgShapes,
        double pageW,
        double pageH,
        bool hasHint,
        double hintW,
        double hintH)
    {
        var content = nonBgShapes.Where(s => !IsSheetSpanningCutline(s, pageW, pageH)).ToList();
        if (content.Count < 2) return new List<SlotBox>();

        var n = content.Count;
        var parent = new int[n];
        for (var i = 0; i < n; i++) parent[i] = i;

        int Find(int x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }
            return x;
        }

        void Union(int a, int b)
        {
            var ra = Find(a);
            var rb = Find(b);
            if (ra != rb) parent[rb] = ra;
        }

        const double proxMm = 1.2;
        for (var i = 0; i < n; i++)
        {
            var a = content[i];
            for (var j = i + 1; j < n; j++)
            {
                var b = content[j];
                if (BoxesTouchOrOverlap(a.XMm, a.YMm, a.RightMm, a.BottomMm, b.XMm, b.YMm, b.RightMm, b.BottomMm, proxMm))
                {
                    Union(i, j);
                }
            }
        }

        var comps = new Dictionary<int, List<SheetShapeInput>>();
        for (var i = 0; i < n; i++)
        {
            var r = Find(i);
            if (!comps.TryGetValue(r, out var list))
            {
                list = new List<SheetShapeInput>();
                comps[r] = list;
            }
            list.Add(content[i]);
        }

        var boxes = new List<SlotBox>();
        foreach (var comp in comps.Values)
        {
            var minX = comp.Min(s => s.XMm);
            var minY = comp.Min(s => s.YMm);
            var maxR = comp.Max(s => s.RightMm);
            var maxB = comp.Max(s => s.BottomMm);
            var w = maxR - minX;
            var h = maxB - minY;
            if (w < MinCardDimMm || h < MinCardSmallerDimMm) continue;

            var b = new SlotBox
            {
                XMm = minX,
                YMm = minY,
                WidthMm = w,
                HeightMm = h,
                ContainerShapeStaticId = comp.Count == 1 ? comp[0].StaticId : 0,
                Method = "cluster"
            };
            foreach (var s in comp) b.SeedShapeIds.Add(s.StaticId);
            boxes.Add(b);
        }

        if (boxes.Count < 2) return new List<SlotBox>();
        var medW = Median(boxes.Select(b => b.WidthMm).OrderBy(x => x).ToList());
        var medH = Median(boxes.Select(b => b.HeightMm).OrderBy(x => x).ToList());
        var valid = boxes.Where(b =>
            (hasHint && IsSizeMatch(b.WidthMm, b.HeightMm, hintW, hintH, 0.12)) ||
            IsSizeMatch(b.WidthMm, b.HeightMm, medW, medH, 0.15)).ToList();

        return valid.Count >= 2 ? valid : new List<SlotBox>();
    }

    private static List<SlotBox> DeduplicateOverlappingSlots(List<SlotBox> slots)
    {
        var result = new List<SlotBox>();
        foreach (var s in slots.OrderByDescending(x => x.AreaMm2))
        {
            var duplicate = result.Any(r =>
                ComputeIoU(r.XMm, r.YMm, r.RightMm, r.BottomMm, s.XMm, s.YMm, s.RightMm, s.BottomMm) >= 0.55);
            if (!duplicate) result.Add(s);
        }
        return result;
    }

    private static List<SlotBox> SortSlotsInReadingOrder(
        List<SlotBox> slots,
        out int rowCount,
        out int colCount)
    {
        if (slots.Count == 0)
        {
            rowCount = 0;
            colCount = 0;
            return slots;
        }

        var medH = Median(slots.Select(s => s.HeightMm).OrderBy(x => x).ToList());
        var rowTol = Math.Max(4.0, medH * 0.40);

        var ySorted = slots.OrderBy(s => s.CenterYMm).ToList();
        var rowBands = new List<List<SlotBox>>();
        foreach (var s in ySorted)
        {
            var placed = false;
            foreach (var band in rowBands)
            {
                var bandAvgY = band.Average(b => b.CenterYMm);
                if (Math.Abs(s.CenterYMm - bandAvgY) <= rowTol)
                {
                    band.Add(s);
                    placed = true;
                    break;
                }
            }
            if (!placed) rowBands.Add(new List<SlotBox> { s });
        }

        rowCount = rowBands.Count;
        colCount = rowBands.Max(b => b.Count);

        var ordered = new List<SlotBox>(slots.Count);
        foreach (var band in rowBands.OrderBy(b => b.Average(x => x.CenterYMm)))
        {
            ordered.AddRange(band.OrderBy(x => x.CenterXMm));
        }

        return ordered;
    }

    private static void AssignShapesToSlots(
        List<SheetShapeInput> allShapes,
        List<SlotBox> orderedSlots,
        DetectedSheetPageSummary summary)
    {
        var cards = orderedSlots.Select(s => new DetectedSheetCard
        {
            SourcePageIndex = summary.PageIndex,
            XMm = Math.Round(s.XMm, 2),
            YMm = Math.Round(s.YMm, 2),
            WidthMm = Math.Round(s.WidthMm, 2),
            HeightMm = Math.Round(s.HeightMm, 2),
            ContainerShapeStaticId = s.ContainerShapeStaticId,
            DetectionMethod = s.Method
        }).ToList();

        var slotTexts = orderedSlots.Select(_ => new List<string>()).ToList();

        foreach (var shape in allShapes)
        {
            // Check seed ownership first (exact grouped/outer frame shape)
            var matchedIdx = -1;
            for (var i = 0; i < orderedSlots.Count; i++)
            {
                if (orderedSlots[i].SeedShapeIds.Contains(shape.StaticId))
                {
                    matchedIdx = i;
                    break;
                }
            }

            if (matchedIdx < 0)
            {
                // Sheet-wide chrome / border / cutlines spanning multiple cards belong to OrphanSheetShapeIds
                var touchedSlots = 0;
                for (var i = 0; i < orderedSlots.Count; i++)
                {
                    var sl = orderedSlots[i];
                    if (BoxesTouchOrOverlap(shape.XMm, shape.YMm, shape.RightMm, shape.BottomMm, sl.XMm, sl.YMm, sl.RightMm, sl.BottomMm, -0.5))
                    {
                        touchedSlots++;
                    }
                }

                var medCardArea = Math.Max(1.0, orderedSlots[0].AreaMm2);
                var isOversizedChrome = touchedSlots >= 2 ||
                                        shape.AreaMm2 > medCardArea * 1.85 ||
                                        IsSheetSpanningCutline(shape, summary.PageWidthMm, summary.PageHeightMm);

                if (isOversizedChrome)
                {
                    summary.OrphanSheetShapeIds.Add(shape.StaticId);
                    continue;
                }

                // Assign by center containment (with 1.5mm margin) or best overlap
                var bestDist = double.MaxValue;
                for (var i = 0; i < orderedSlots.Count; i++)
                {
                    var sl = orderedSlots[i];
                    if (IsCenterInside(shape.CenterXMm, shape.CenterYMm, sl.XMm, sl.YMm, sl.RightMm, sl.BottomMm, 1.8))
                    {
                        var dx = shape.CenterXMm - sl.CenterXMm;
                        var dy = shape.CenterYMm - sl.CenterYMm;
                        var dist = dx * dx + dy * dy;
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            matchedIdx = i;
                        }
                    }
                }

                if (matchedIdx < 0 && shape.AreaMm2 > 0)
                {
                    double bestOverlap = 0;
                    for (var i = 0; i < orderedSlots.Count; i++)
                    {
                        var sl = orderedSlots[i];
                        var ov = OverlapArea(shape.XMm, shape.YMm, shape.RightMm, shape.BottomMm, sl.XMm, sl.YMm, sl.RightMm, sl.BottomMm);
                        var ratio = ov / shape.AreaMm2;
                        if (ratio >= 0.40 && ratio > bestOverlap)
                        {
                            bestOverlap = ratio;
                            matchedIdx = i;
                        }
                    }
                }
            }

            if (matchedIdx >= 0)
            {
                if (!cards[matchedIdx].ShapeStaticIds.Contains(shape.StaticId))
                {
                    cards[matchedIdx].ShapeStaticIds.Add(shape.StaticId);
                }

                if (!string.IsNullOrWhiteSpace(shape.PreviewText))
                {
                    slotTexts[matchedIdx].Add(shape.PreviewText.Trim());
                }
            }
            else
            {
                summary.OrphanSheetShapeIds.Add(shape.StaticId);
            }
        }

        for (var i = 0; i < cards.Count; i++)
        {
            if (cards[i].ShapeStaticIds.Count == 0) continue;

            // Build concise card preview label (prefer shortest distinguishing lines / first 2 text lines)
            var snippets = slotTexts[i]
                .Select(t => t.Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Trim())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(2)
                .ToList();
            if (snippets.Count > 0)
            {
                var joined = string.Join(" • ", snippets);
                cards[i].PreviewLabel = joined.Length <= 42 ? joined : joined.Substring(0, 41) + "…";
            }

            summary.Cards.Add(cards[i]);
        }
    }

    private static int CountCoveredShapes(List<SheetShapeInput> nonBgShapes, List<SlotBox> slots)
    {
        var covered = 0;
        foreach (var sh in nonBgShapes)
        {
            var hit = false;
            for (var i = 0; i < slots.Count; i++)
            {
                var sl = slots[i];
                if (IsCenterInside(sh.CenterXMm, sh.CenterYMm, sl.XMm, sl.YMm, sl.RightMm, sl.BottomMm, 1.5))
                {
                    hit = true;
                    break;
                }
            }
            if (hit) covered++;
        }
        return covered;
    }

    private static bool IsSheetSpanningCutline(SheetShapeInput shape, double pageW, double pageH)
    {
        var tallCutline = shape.WidthMm <= 1.5 && pageH > 0 && shape.HeightMm >= pageH * 0.42;
        var wideCutline = shape.HeightMm <= 1.5 && pageW > 0 && shape.WidthMm >= pageW * 0.42;
        return tallCutline || wideCutline;
    }

    private static bool IsSizeMatch(double w1, double h1, double w2, double h2, double relTol = 0.045)
    {
        var tolW = Math.Max(1.8, Math.Max(w1, w2) * relTol);
        var tolH = Math.Max(1.8, Math.Max(h1, h2) * relTol);
        return Math.Abs(w1 - w2) <= tolW && Math.Abs(h1 - h2) <= tolH;
    }

    private static bool IsSameDimPair(double w1, double h1, double w2, double h2, double tolMm)
        => Math.Abs(w1 - w2) <= tolMm && Math.Abs(h1 - h2) <= tolMm;

    private static bool IsCenterInside(double cx, double cy, double x1, double y1, double x2, double y2, double marginMm)
        => cx >= x1 - marginMm && cx <= x2 + marginMm && cy >= y1 - marginMm && cy <= y2 + marginMm;

    private static bool BoxesTouchOrOverlap(
        double ax1, double ay1, double ax2, double ay2,
        double bx1, double by1, double bx2, double by2,
        double expandMm)
        => ax1 - expandMm <= bx2 && ax2 + expandMm >= bx1 &&
           ay1 - expandMm <= by2 && ay2 + expandMm >= by1;

    private static double OverlapArea(
        double ax1, double ay1, double ax2, double ay2,
        double bx1, double by1, double bx2, double by2)
    {
        var ox = Math.Max(0.0, Math.Min(ax2, bx2) - Math.Max(ax1, bx1));
        var oy = Math.Max(0.0, Math.Min(ay2, by2) - Math.Max(ay1, by1));
        return ox * oy;
    }

    private static double ComputeIoU(
        double ax1, double ay1, double ax2, double ay2,
        double bx1, double by1, double bx2, double by2)
    {
        var inter = OverlapArea(ax1, ay1, ax2, ay2, bx1, by1, bx2, by2);
        if (inter <= 0) return 0;
        var areaA = Math.Max(0.0, ax2 - ax1) * Math.Max(0.0, ay2 - ay1);
        var areaB = Math.Max(0.0, bx2 - bx1) * Math.Max(0.0, by2 - by1);
        var union = areaA + areaB - inter;
        return union > 0 ? inter / union : 0;
    }

    private static List<(double Start, double End)> MergeIntervals(IEnumerable<(double Start, double End)> intervals, double gapToleranceMm)
    {
        var sorted = intervals
            .Where(iv => iv.End >= iv.Start)
            .OrderBy(iv => iv.Start)
            .ToList();
        var merged = new List<(double Start, double End)>();
        foreach (var iv in sorted)
        {
            if (merged.Count == 0 || iv.Start > merged[merged.Count - 1].End + gapToleranceMm)
            {
                merged.Add(iv);
            }
            else
            {
                var last = merged[merged.Count - 1];
                merged[merged.Count - 1] = (last.Start, Math.Max(last.End, iv.End));
            }
        }
        return merged;
    }

    private sealed class CardSizeCluster
    {
        public double WidthMm { get; set; }
        public double HeightMm { get; set; }
        public int Count { get; set; }
    }

    private static List<CardSizeCluster> BuildSizeClustersFromCards(List<DetectedSheetCard> cards)
    {
        var clusters = new List<CardSizeCluster>();
        foreach (var c in cards)
        {
            var hit = clusters.FirstOrDefault(cl => IsSizeMatch(c.WidthMm, c.HeightMm, cl.WidthMm, cl.HeightMm));
            if (hit != null)
            {
                hit.WidthMm = (hit.WidthMm * hit.Count + c.WidthMm) / (hit.Count + 1);
                hit.HeightMm = (hit.HeightMm * hit.Count + c.HeightMm) / (hit.Count + 1);
                hit.Count++;
            }
            else
            {
                clusters.Add(new CardSizeCluster
                {
                    WidthMm = c.WidthMm,
                    HeightMm = c.HeightMm,
                    Count = 1
                });
            }
        }
        return clusters;
    }

    private static double Median(IList<double> sortedValues)
    {
        if (sortedValues.Count == 0) return 0;
        var mid = sortedValues.Count / 2;
        return sortedValues.Count % 2 == 1
            ? sortedValues[mid]
            : (sortedValues[mid - 1] + sortedValues[mid]) / 2.0;
    }
}
