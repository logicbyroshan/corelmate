using System;
using System.Collections.Generic;
using System.Windows;
using CorelMate.Core;

namespace CorelMate.UI;

internal sealed class ConfirmSummaryRow
{
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}

public partial class IdCardConfirmWindow : Window
{
    public IdCardConfirmWindow(
        IdCardTemplatePlan plan,
        bool exportPdf,
        bool exportJson,
        bool useMappingTagsInPdf)
    {
        if (plan == null) throw new ArgumentNullException(nameof(plan));
        InitializeComponent();

        var pdfLabel = !exportPdf
            ? "JSON only"
            : (useMappingTagsInPdf ? "Mapping Tags PDF (@Tag)" : "Clean Empty PDF");
        var outLabel = exportJson ? $"{pdfLabel} + PrintFlow JSON" : pdfLabel;
        var cardStatus = plan.IsIdCardDetected
            ? $"ID Card ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.Orientation})"
            : $"Unconfirmed Card Size ({plan.PageWidthMm:0.#} × {plan.PageHeightMm:0.#} mm • {plan.DetectionConfidence}%)";

        SubtitleText.Text = $"{plan.DocumentName} • Page {plan.PageIndex} • {cardStatus} • Output: {outLabel}";

        if (plan.PhotoSlot.Found)
        {
            var stripNote = plan.PhotoSlot.HasPowerClip || plan.PhotoSlot.SampleContentShapeIds.Count > 0
                ? "Sample portrait stripped (frame kept)"
                : "Empty photo frame kept";
            PhotoSummaryText.Text = $"Photo Slot: {plan.PhotoSlot.ShapeType} ({plan.PhotoSlot.WidthMm:0.#} × {plan.PhotoSlot.HeightMm:0.#} mm) — {stripNote}";
        }
        else
        {
            PhotoSummaryText.Text = "Photo Slot: None detected (all non-text artwork stays intact)";
        }

        var dynamicRows = new List<ConfirmSummaryRow>();
        foreach (var f in plan.DynamicFields)
        {
            var labelPart = !string.IsNullOrWhiteSpace(f.Label) &&
                            !string.Equals(f.Label, f.Placeholder.Trim('<', '>', '@', '#'), StringComparison.OrdinalIgnoreCase)
                ? $"Label: {f.Label}  •  "
                : string.Empty;
            var samplePart = string.IsNullOrWhiteSpace(f.SampleValue) ? f.OriginalText : f.SampleValue;
            dynamicRows.Add(new ConfirmSummaryRow
            {
                Title = $"{f.Placeholder} ({f.Font}, {f.SizePt:0.#}pt)",
                Detail = $"{labelPart}Value: {Compact(samplePart)}"
            });
        }

        DynamicListBox.ItemsSource = dynamicRows;
        var actionWord = useMappingTagsInPdf ? "Tagged as @Field" : "Stripped in PDF";
        DynamicHeaderText.Text = $"Dynamic — {actionWord} ({dynamicRows.Count})";

        var staticRows = new List<ConfirmSummaryRow>();
        foreach (var s in plan.StaticElements)
        {
            staticRows.Add(new ConfirmSummaryRow
            {
                Title = Compact(s.OriginalText),
                Detail = $"{s.Label} • {s.Font} {s.SizePt:0.#}pt"
            });
        }

        StaticListBox.ItemsSource = staticRows;
        StaticHeaderText.Text = $"Static — Kept in Background PDF ({staticRows.Count})";
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private static string Compact(string? text)
    {
        var single = (text ?? string.Empty).Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Trim();
        return single.Length <= 48 ? single : single.Substring(0, 47) + "…";
    }
}
