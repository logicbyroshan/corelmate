using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CorelMate.Core;

public enum IdCardItemRole
{
    DynamicValue,
    StaticKept,
    PhotoFrame,
    SamplePhotoContent
}

public sealed class IdCardTextShapeInput
{
    public int PageIndex { get; set; } = 1;
    public int StaticId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Font { get; set; } = string.Empty;
    public double SizePt { get; set; } = 10.0;
    public string PrefixFont { get; set; } = string.Empty;
    public double PrefixSizePt { get; set; }
    public string SuffixFont { get; set; } = string.Empty;
    public double SuffixSizePt { get; set; }
    public bool Bold { get; set; }
    public bool Italic { get; set; }
    public string Alignment { get; set; } = "left";
    public string ColorHex { get; set; } = "#000000";
    public double OutlineWidthMm { get; set; }
    public string OutlineColorHex { get; set; } = string.Empty;
    public bool OutlineBehindFill { get; set; }
    public bool OutlineScaleWithObject { get; set; }
    public double XMm { get; set; }
    public double YMm { get; set; }
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }

    public double RightMm => XMm + WidthMm;
    public double BottomMm => YMm + HeightMm;
    public double CenterXMm => XMm + WidthMm / 2.0;
    public double CenterYMm => YMm + HeightMm / 2.0;
}

public sealed class IdCardGraphicShapeInput
{
    public int PageIndex { get; set; } = 1;
    public int StaticId { get; set; }
    public int ParentGroupStaticId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ShapeType { get; set; } = "rectangle"; // rectangle, roundedRectangle, ellipse, polygon, curve, bitmap, group
    public bool HasPowerClip { get; set; }
    public bool HasOutline { get; set; }
    public string BorderColorHex { get; set; } = "#000000";
    public double BorderWidthMm { get; set; }
    public double CornerRadiusMm { get; set; }
    public string FillColorHex { get; set; } = string.Empty;
    public bool HasFill { get; set; }
    public double XMm { get; set; }
    public double YMm { get; set; }
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }

    public double RightMm => XMm + WidthMm;
    public double BottomMm => YMm + HeightMm;
    public double CenterXMm => XMm + WidthMm / 2.0;
    public double CenterYMm => YMm + HeightMm / 2.0;
    public double AreaMm2 => Math.Max(0, WidthMm) * Math.Max(0, HeightMm);
}

public sealed class IdCardPageAnalysisInput
{
    public string DocumentName { get; set; } = "Untitled_IDCard";
    public int PageIndex { get; set; } = 1;
    public double PageWidthMm { get; set; }
    public double PageHeightMm { get; set; }
    public List<IdCardTextShapeInput> TextShapes { get; } = new List<IdCardTextShapeInput>();
    public List<IdCardGraphicShapeInput> GraphicShapes { get; } = new List<IdCardGraphicShapeInput>();
}

public sealed class IdCardPhotoSlotPlan
{
    public bool Found { get; set; }
    public int ShapeStaticId { get; set; }
    public string ShapeType { get; set; } = "rectangle";
    public double XMm { get; set; }
    public double YMm { get; set; }
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }
    public double CornerRadiusMm { get; set; }
    public string BorderColorHex { get; set; } = "#000000";
    public double BorderWidthMm { get; set; }
    public bool HasPowerClip { get; set; }
    public bool IsStandaloneBitmap { get; set; }
    public List<int> SampleContentShapeIds { get; } = new List<int>();

    public double RightMm => XMm + WidthMm;
    public double BottomMm => YMm + HeightMm;
}

public sealed class IdCardFieldPlanItem
{
    public string Id { get; set; } = string.Empty;
    public int PageIndex { get; set; } = 1;
    public int ShapeStaticId { get; set; }
    public string ShapeName { get; set; } = string.Empty;
    public IdCardItemRole Role { get; set; } = IdCardItemRole.StaticKept;
    public string Key { get; set; } = string.Empty;
    public string Placeholder { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string ValueType { get; set; } = "text";
    public string PairingMode { get; set; } = "static";
    public string OriginalText { get; set; } = string.Empty;
    public string SampleValue { get; set; } = string.Empty;
    public bool MultiLine { get; set; }
    public bool IsInlineKeyValuePart { get; set; }
    public string PrefixText { get; set; } = string.Empty;
    public string PrefixFont { get; set; } = string.Empty;
    public double PrefixSizePt { get; set; }
    public string SuffixText { get; set; } = string.Empty;
    public string SuffixFont { get; set; } = string.Empty;
    public double SuffixSizePt { get; set; }
    public int InlineLineStart { get; set; }
    public int InlineLineCount { get; set; }
    public double XMm { get; set; }
    public double YMm { get; set; }
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }
    public double? AnchorXMm { get; set; }
    public double? BaselineYMm { get; set; }
    public double CenterYMm => YMm + HeightMm / 2.0;
    public string Alignment { get; set; } = "left";
    public string Font { get; set; } = string.Empty;
    public double SizePt { get; set; }
    public bool Bold { get; set; }
    public bool Italic { get; set; }
    public string ColorHex { get; set; } = "#000000";
    public double OutlineWidthMm { get; set; }
    public string OutlineColorHex { get; set; } = string.Empty;
    public bool OutlineBehindFill { get; set; }
    public bool OutlineScaleWithObject { get; set; }

    public string DisplayTitle =>
        Role == IdCardItemRole.PhotoFrame ? "Photo Frame" :
        Role == IdCardItemRole.DynamicValue ? (!string.IsNullOrWhiteSpace(Placeholder) ? Placeholder : Label) :
        (!string.IsNullOrWhiteSpace(ShapeName) ? ShapeName : SingleLinePreview(OriginalText, 24));

    public string RoleBadge => Role switch
    {
        IdCardItemRole.DynamicValue => "Dynamic",
        IdCardItemRole.PhotoFrame => "Photo",
        IdCardItemRole.SamplePhotoContent => "SampleImg",
        _ => "Static"
    };

    public string PreviewLine =>
        Role == IdCardItemRole.PhotoFrame
            ? $"{WidthMm:0.#} × {HeightMm:0.#} mm"
            : SingleLinePreview(!string.IsNullOrWhiteSpace(SampleValue) ? SampleValue : OriginalText, 38);

    public string MetaLine =>
        Role == IdCardItemRole.PhotoFrame
            ? $"{Placeholder} ({(string.IsNullOrWhiteSpace(Label) ? "photo" : Label)})"
            : $"{(string.IsNullOrWhiteSpace(Font) ? "Default" : Font)} • {SizePt:0.#} pt" +
              (Role == IdCardItemRole.DynamicValue && !string.IsNullOrWhiteSpace(Label) ? $" • {Label}" : string.Empty);

    private static string SingleLinePreview(string? s, int maxLen)
    {
        var single = (s ?? string.Empty).Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Trim();
        return single.Length <= maxLen ? single : single.Substring(0, maxLen - 1) + "…";
    }
}

public sealed class IdCardTemplatePlan
{
    public string DocumentName { get; set; } = "Untitled_IDCard";
    public int PageIndex { get; set; } = 1;
    public double PageWidthMm { get; set; }
    public double PageHeightMm { get; set; }
    public string Orientation { get; set; } = "portrait";
    public bool IsIdCardDetected { get; set; }
    public int DetectionConfidence { get; set; }
    public List<string> DetectionReasons { get; } = new List<string>();
    public List<string> FontsUsed { get; } = new List<string>();
    public IdCardPhotoSlotPlan PhotoSlot { get; set; } = new IdCardPhotoSlotPlan();
    public List<IdCardFieldPlanItem> DynamicFields { get; } = new List<IdCardFieldPlanItem>();
    public List<IdCardFieldPlanItem> StaticElements { get; } = new List<IdCardFieldPlanItem>();
    public List<IdCardFieldPlanItem> AllItems { get; } = new List<IdCardFieldPlanItem>();
}

/// <summary>
/// Pure heuristic analyzer that determines whether a page contains an ID Card template,
/// locates the photo frame (and sample photo artwork inside it), differentiates static labels/headers/footers
/// from dynamic placeholder values (inline, horizontal, stacked key-over-value, and standalone Name/Designation),
/// and produces normalized PrintFlow v2.0 JSON metadata.
/// </summary>
public static class IdCardTemplateAnalyzer
{
    public static readonly string[] StandardTagOptions =
    {
        "@Name",
        "@Designation",
        "@FatherHusbandName",
        "@MotherName",
        "@GuardianName",
        "@ParentsName",
        "@DOB",
        "@DOJ",
        "@Class",
        "@Section",
        "@Department",
        "@RollNo",
        "@AdmissionNo",
        "@IdNumber",
        "@BloodGroup",
        "@Mobile",
        "@Phone",
        "@Contact",
        "@WhatsApp",
        "@EmergencyContact",
        "@Email",
        "@Address",
        "@City",
        "@Age",
        "@ValidUpto",
        "@House",
        "@BusRoute",
        "@Session",
        "@Photo",
        "@CustomField"
    };

    private static readonly Regex FillerMaskRegex = new Regex(
        "^(?:[Xx\\*#\\?\\._-]{3,}|[Xx\\?]{2}[-/][Xx\\?]{2}[-/][Xx\\?]{2,4}|[Dd]{2}[-/][Mm]{2}[-/][Yy]{2,4}|(?:\\+?91[\\s-]?)?[Xx90\\*#-]{3,}(?:[\\s-/]+[Xx0-9\\*#-]{2,})*|0{4,}|[@#]\\s*[A-Za-z][A-Za-z0-9_ ]{0,32}|<<[^>]+>>|\\{\\{[^}]+\\}\\}|\\[[^\\]]+\\]|\\s+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InlineColonLineRegex = new Regex(
        "^([^:\\u0903\\uFF1A%\\r\\n]{2,36}?)\\s*(?:[:\\u0903\\uFF1A]-?|%)\\s*(.*)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InlineDashLineRegex = new Regex(
        "^([A-Za-z][A-Za-z0-9./'& ]{1,30}?)\\s+[-–]\\s+(.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InlineMaskContentRegex = new Regex(
        "(?:[Xx]{3,}|_{3,}|[Xx]{2}[-/][Xx]{2}[-/][Xx]{2,4}|[Dd]{2}[-/][Mm]{2}[-/][Yy]{2,4}|(?<![A-Za-z0-9._%+-])[@#][A-Za-z][A-Za-z0-9_]*|<<[^>]+>>|\\{\\{[^}]+\\}\\}|\\[[^\\]]+\\])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ClassSectionValueRegex = new Regex(
        "^(?:CLASS\\s*[-:]?\\s*)?(?:XII|XI|IX|VIII|VII|VI|IV|III|II|V|X|1[0-2](?:TH)?|[1-9](?:ST|ND|RD|TH)|L\\.?K\\.?G\\.?|U\\.?K\\.?G\\.?|K\\.?G\\.(?:\\s*[-I12]+)?|NURSERY|NUR\\.?|PREP|PLAY(?:\\s*GROUP)?)(?:\\s*[-/]\\s*(?:[\"']?[A-Z][\"']?|\\([A-Z]\\)|[A-Z]{1,3})|\\s+[\"'][A-Z][\"']|\\s*\\([A-Z]\\))?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex PlainTwoDigitClassRegex = new Regex(
        "^1[0-2]$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> StandaloneDynamicKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "NAME", "FULL NAME", "STUDENT NAME", "EMPLOYEE NAME", "STAFF NAME", "MEMBER NAME", "CANDIDATE NAME",
        "DESIGNATION", "POST", "ROLE", "JOB TITLE", "DEPARTMENT", "DEPT", "CLASS", "GRADE",
        "SECTION", "BLOOD GROUP", "ROLL NO", "ID NO", "EMP CODE"
    };

    private static readonly HashSet<string> StandaloneDesignationTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "TEACHER", "ASST. TEACHER", "ASSISTANT TEACHER", "SENIOR TEACHER", "PGT", "TGT", "PRT",
        "LECTURER", "PROFESSOR", "H.O.D.", "HOD", "COORDINATOR", "VICE PRINCIPAL",
        "HEADMASTER", "HEADMISTRESS", "SUPERVISOR", "MANAGER", "ACCOUNTANT", "CLERK",
        "OFFICE ASSISTANT", "OPERATOR", "TECHNICIAN", "ENGINEER", "DOCTOR", "NURSE",
        "DRIVER", "PEON", "HELPER", "ATTENDANT", "SECURITY", "SECURITY GUARD", "GUARD",
        "CASHIER", "FACULTY", "INTERN", "TRAINEE", "VOLUNTEER"
    };

    private static readonly HashSet<string> StaticCardKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "ID CARD", "IDENTITY CARD", "STAFF", "STUDENT", "EMPLOYEE", "DESIGNATION",
        "DATE OF BIRTH", "DATE OF BITH", "DOB", "D.O.B", "DATE OF JOINING", "DOJ",
        "FATHER", "FATHER/HUS.", "FATHER HUSB NAME", "F'S NAME", "FT'S NAME", "FTS NAME",
        "GUARDIAN", "PARENTS", "PARENT'S NAME", "MOTHER", "BLOOD GR.", "BLOOD GROUP",
        "CLASS", "SECTION", "MOBILE NO", "PHONE NO", "CONTACT NO", "ADDRESS", "AUTHORIZED SIGNATORY", "AUTHORISED SIGNATORY", "VALID UPTO"
    };

    private static readonly HashSet<string> StaticFooterIndicators = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "AUTHORIZED SIGNATORY", "AUTHORISED SIGNATORY", "PRINCIPAL", "DIRECTOR", "REGISTRAR", "ISSUING AUTHORITY"
    };

    private static readonly HashSet<string> StaticBannerIndicators = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "STAFF", "ID CARD", "IDENTITY CARD", "STAFF ID CARD", "STUDENT ID CARD", "EMPLOYEE", "STUDENT", "VISITOR", "IDENTITY"
    };

    private static readonly HashSet<string> KnownKeyLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "DATE OF BIRTH", "DATE OF BITH", "D.O.B", "D O B", "DOB", "BIRTH DATE",
        "DATE OF JOINING", "D.O.J", "D O J", "DOJ", "JOINING DATE",
        "FATHER/HUS.", "FATHER HUS", "FATHER/HUS", "FATHER HUSB NAME", "FATHER/HUSBAND", "FATHER / HUSBAND",
        "FATHER NAME", "FATHER'S NAME", "FATHERS NAME", "FATHERS' NAME",
        "F'S NAME", "FS NAME", "FT'S NAME", "FTS NAME", "F. NAME", "F.NAME", "F/NAME", "F/H NAME",
        "HUSBAND NAME", "HUSBAND'S NAME", "SON OF", "DAUGHTER OF", "WIFE OF", "CARE OF", "S/O", "D/O", "W/O", "C/O",
        "GUARDIAN", "GUARDIAN NAME", "GUARDIAN'S NAME", "GUARDIANS NAME", "LOCAL GUARDIAN", "GARDIAN", "GARDIAN NAME",
        "PARENTS", "PARENTS NAME", "PARENTS' NAME", "PARENT NAME", "PARENT'S NAME", "PARENT / GUARDIAN", "PARENT/GUARDIAN NAME", "FATHER / MOTHER", "FATHER / GUARDIAN",
        "MOTHER NAME", "MOTHER'S NAME", "MOTHERS NAME", "M'S NAME", "M. NAME", "M/NAME",
        "BLOOD GR.", "BLOOD GR", "BLOOD GROUP", "B.G.", "B G", "BG",
        "MOBILE", "MOBILE NO", "MOBILE NO.", "MOBILE NUMBER", "MOB", "MOB NO", "MOB NO.", "MOB.", "MOB. NO.", "MOB.NO.",
        "PHONE", "PHONE NO", "PHONE NO.", "PHONE NUMBER", "PH", "PH.", "PH NO", "PH NO.", "PH. NO", "PH. NO.", "PH.NO.", "PH.NO",
        "CONTACT", "CONTACT NO", "CONTACT NO.", "CONTACT NUMBER", "CONT", "CONT.", "CONT NO", "CONT. NO", "CONT. NO.",
        "WHATSAPP", "WHATSAPP NO", "WHATSAPP NO.", "CELL", "CELL NO", "CELL NO.", "TELEPHONE", "TEL", "TEL.", "TEL NO", "TEL. NO.", "HELPLINE", "HELPLINE NO", "HELPLINE NO.",
        "EMERGENCY", "EMERGENCY NO", "EMERGENCY NO.", "EMERGENCY CONTACT", "EMERG. NO", "EMERG. CONTACT",
        "FATHER MOB", "FATHER MOB.", "FATHER'S MOB.", "FATHER PHONE", "PARENT MOB", "PARENT MOB.", "PARENTS MOB.", "PARENT CONTACT",
        "ALT NO", "ALT. NO.", "ALTERNATE NO", "ALTERNATE NO.", "HOME NO", "HOME NO.", "RES. NO.",
        "ADDRESS", "RES. ADDRESS", "PERMANENT ADDRESS", "ADD.",
        "CITY", "TOWN", "VILLAGE", "PLACE", "DISTRICT", "STATE", "PIN", "PIN CODE", "PINCODE", "NAGAR", "SHAHAR",
        "AGE", "आयु", "उम्र",
        "नगर", "ग्राम", "शहर", "जिला", "पता", "मोबाइल", "मो.नं.", "मो.नं", "मो नं", "मो.", "फ़ोन", "फोन", "नाम",
        "NAME", "FULL NAME", "STUDENT NAME", "EMPLOYEE NAME", "STAFF NAME", "EMP NAME", "EMP. NAME", "CANDIDATE NAME", "MEMBER NAME", "HOLDER NAME", "CARD HOLDER", "CARD HOLDER NAME",
        "DESIGNATION", "POST", "ROLE", "JOB TITLE",
        "DEPARTMENT", "DEPT.", "DEPT", "BRANCH", "STREAM", "COURSE", "BATCH", "SEMESTER", "SEM",
        "CLASS", "CLASS & SEC", "CLASS & SEC.", "CLASS & SECTION", "CLASS / SEC", "CLASS/SEC", "CLASS / SECTION", "CLASS-SEC",
        "STD", "STD.", "STANDARD", "GRADE", "GRADE / SEC",
        "SECTION", "SEC", "SEC.", "DIV", "DIV.", "DIVISION",
        "ROLL NO", "ROLL NO.", "ADMISSION NO", "ADM. NO", "ADM NO", "EMP ID", "EMP CODE", "STAFF ID", "ID NO", "ID NO.", "CARD NO", "REG NO", "SR NO", "SR. NO",
        "HOUSE", "BUS ROUTE", "BUS NO", "ROUTE", "SESSION", "ACADEMIC YEAR",
        "VALID UPTO", "VALIDITY", "EXPIRY", "EMAIL", "E-MAIL"
    };

    public static IdCardTemplatePlan AnalyzePage(IdCardPageAnalysisInput input)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));

        var plan = new IdCardTemplatePlan
        {
            DocumentName = string.IsNullOrWhiteSpace(input.DocumentName) ? "Untitled_IDCard" : input.DocumentName,
            PageIndex = Math.Max(1, input.PageIndex),
            PageWidthMm = input.PageWidthMm,
            PageHeightMm = input.PageHeightMm,
            Orientation = input.PageWidthMm >= input.PageHeightMm ? "landscape" : "portrait"
        };

        var fontSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ts in input.TextShapes)
        {
            if (!string.IsNullOrWhiteSpace(ts.Font) && fontSet.Add(ts.Font.Trim()))
            {
                plan.FontsUsed.Add(ts.Font.Trim());
            }
        }

        // 1. Detect Photo Frame + any inner/overlapping sample portrait objects
        plan.PhotoSlot = DetectPhotoSlot(input);

        // 2. Inspect text shapes -> split composite "KEY : VALUE" lines OR classify full shape
        var dynamicCandidates = new List<IdCardFieldPlanItem>();
        var candidateLabelShapes = new List<IdCardTextShapeInput>();
        var consumedLabelIds = new HashSet<int>();
        var consumedValueIds = new HashSet<int>();
        var rawStaticTexts = new List<IdCardTextShapeInput>();

        foreach (var ts in input.TextShapes)
        {
            var rawText = (ts.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(rawText)) continue;

            if (TryAnalyzeCompositeInlineLines(ts, input.PageHeightMm, out var inlineFields, out var staticLabelSummary))
            {
                dynamicCandidates.AddRange(inlineFields);
                consumedValueIds.Add(ts.StaticId);
                if (!string.IsNullOrWhiteSpace(staticLabelSummary))
                {
                    consumedLabelIds.Add(ts.StaticId);
                    rawStaticTexts.Add(new IdCardTextShapeInput
                    {
                        PageIndex = ts.PageIndex,
                        StaticId = ts.StaticId,
                        Name = ts.Name,
                        Text = staticLabelSummary,
                        Font = ts.Font,
                        SizePt = ts.SizePt,
                        Bold = ts.Bold,
                        Italic = ts.Italic,
                        Alignment = ts.Alignment,
                        ColorHex = ts.ColorHex,
                        OutlineWidthMm = ts.OutlineWidthMm,
                        OutlineColorHex = ts.OutlineColorHex,
                        OutlineBehindFill = ts.OutlineBehindFill,
                        OutlineScaleWithObject = ts.OutlineScaleWithObject,
                        XMm = ts.XMm,
                        YMm = ts.YMm,
                        WidthMm = ts.WidthMm,
                        HeightMm = ts.HeightMm
                    });
                }
                continue;
            }

            if (IsDefinitelyKeyLabel(ts, input.TextShapes, input.PageHeightMm))
            {
                candidateLabelShapes.Add(ts);
                rawStaticTexts.Add(ts);
            }
            else if (IsPlaceholderValueText(rawText) ||
                     IsStandaloneDynamicRoleKeyword(ts, input.TextShapes, input.PageHeightMm) ||
                     IsUnkeyedClassOrSectionShape(ts, input.PageHeightMm, plan.PhotoSlot))
            {
                consumedValueIds.Add(ts.StaticId);
                dynamicCandidates.Add(CreateDynamicItemFromWholeShape(ts, rawText));
            }
            else
            {
                candidateLabelShapes.Add(ts);
                rawStaticTexts.Add(ts);
            }
        }

        // 3. Pair dynamic value objects with left-aligned (Image 1) or stacked-above (Image 2) labels
        PairDynamicFieldsWithLabels(dynamicCandidates, candidateLabelShapes, plan.PhotoSlot, input, consumedLabelIds);

        // 3b. Promote unpaired real sample values sitting right next to / below a known Field Key (e.g. "DOB : 15-08-1998", "Class : XII - \"A\"")
        PromotePairedRealValuesForUnpairedKeys(dynamicCandidates, candidateLabelShapes, rawStaticTexts, plan.PhotoSlot, input, consumedLabelIds, consumedValueIds);

        // 3c. Promote body values that use a small left-side Icon Graphic as their key (e.g. Phone/Email/Pin/DOB icons)
        PromoteIconPairedValues(dynamicCandidates, rawStaticTexts, plan.PhotoSlot, input, consumedLabelIds, consumedValueIds);

        // 3d. Promote unkeyed real sample values (centered priority: Name first -> Class/Section -> Designation)
        PromoteUnkeyedRealSampleValues(dynamicCandidates, rawStaticTexts, plan.PhotoSlot, input, consumedLabelIds, consumedValueIds);

        // 4. Enforce strict 1-to-1 uniqueness (one shape once, never keep key label as dynamic value, no duplicate canonical fields)
        EnforceStrictFieldUniqueness(dynamicCandidates, consumedLabelIds);
        AssignUniquePlaceholders(dynamicCandidates);

        // 5. Sort dynamic fields top-to-bottom, left-to-right
        dynamicCandidates.Sort((a, b) =>
        {
            var yDiff = a.YMm.CompareTo(b.YMm);
            if (Math.Abs(a.YMm - b.YMm) > 2.5) return yDiff;
            return a.XMm.CompareTo(b.XMm);
        });
        for (var i = 0; i < dynamicCandidates.Count; i++)
        {
            dynamicCandidates[i].Id = $"field_{i + 1}";
        }

        plan.DynamicFields.AddRange(dynamicCandidates);

        // 6. Add remaining static elements (including labels kept in PDF)
        foreach (var st in rawStaticTexts)
        {
            var roleTag = st.YMm <= input.PageHeightMm * 0.25 ? "static_header" :
                          st.YMm >= input.PageHeightMm * 0.80 ? "static_footer" :
                          consumedLabelIds.Contains(st.StaticId) ? "field_label" : "static_text";

            plan.StaticElements.Add(new IdCardFieldPlanItem
            {
                Id = $"static_{st.StaticId}",
                PageIndex = st.PageIndex,
                ShapeStaticId = st.StaticId,
                ShapeName = st.Name,
                Role = IdCardItemRole.StaticKept,
                Label = roleTag,
                PairingMode = roleTag,
                OriginalText = st.Text,
                SampleValue = st.Text,
                XMm = st.XMm,
                YMm = st.YMm,
                WidthMm = st.WidthMm,
                HeightMm = st.HeightMm,
                Alignment = st.Alignment,
                Font = st.Font,
                SizePt = st.SizePt,
                Bold = st.Bold,
                Italic = st.Italic,
                ColorHex = st.ColorHex,
                OutlineWidthMm = st.OutlineWidthMm,
                OutlineColorHex = st.OutlineColorHex,
                OutlineBehindFill = st.OutlineBehindFill,
                OutlineScaleWithObject = st.OutlineScaleWithObject
            });
        }

        // Build unified AllItems list for UI (Photo first, then Dynamic, then Static)
        if (plan.PhotoSlot.Found)
        {
            plan.AllItems.Add(new IdCardFieldPlanItem
            {
                Id = "photo_slot",
                PageIndex = plan.PageIndex,
                ShapeStaticId = plan.PhotoSlot.ShapeStaticId,
                ShapeName = "Photo Frame",
                Role = IdCardItemRole.PhotoFrame,
                Key = "photo",
                Placeholder = "@Photo",
                Label = plan.PhotoSlot.ShapeType,
                ValueType = "image",
                PairingMode = plan.PhotoSlot.HasPowerClip ? "powerclip_frame" : "box_frame",
                XMm = plan.PhotoSlot.XMm,
                YMm = plan.PhotoSlot.YMm,
                WidthMm = plan.PhotoSlot.WidthMm,
                HeightMm = plan.PhotoSlot.HeightMm,
                ColorHex = plan.PhotoSlot.BorderColorHex
            });
        }

        plan.AllItems.AddRange(plan.DynamicFields);
        plan.AllItems.AddRange(plan.StaticElements);

        // 7. Compute ID Card confidence score & reasons
        EvaluateIsIdCardDesign(input, plan);

        return plan;
    }

    public static void RebalanceAfterOverrides(IdCardTemplatePlan plan)
    {
        if (plan == null) return;
        plan.DynamicFields.Clear();
        plan.StaticElements.Clear();

        var seenItemKeys = new HashSet<string>(StringComparer.Ordinal);
        var deduped = new List<IdCardFieldPlanItem>(plan.AllItems.Count);
        var hasPhoto = false;

        foreach (var item in plan.AllItems)
        {
            var uniqueKey = $"{item.ShapeStaticId}:{item.InlineLineStart}";
            if (item.ShapeStaticId > 0 && !seenItemKeys.Add(uniqueKey))
            {
                continue;
            }

            if (item.Role == IdCardItemRole.PhotoFrame)
            {
                if (hasPhoto)
                {
                    item.Role = IdCardItemRole.StaticKept;
                }
                else
                {
                    hasPhoto = true;
                    plan.PhotoSlot.Found = true;
                    plan.PhotoSlot.ShapeStaticId = item.ShapeStaticId;
                    plan.PhotoSlot.XMm = item.XMm;
                    plan.PhotoSlot.YMm = item.YMm;
                    plan.PhotoSlot.WidthMm = item.WidthMm;
                    plan.PhotoSlot.HeightMm = item.HeightMm;
                }
            }

            deduped.Add(item);
            if (item.Role == IdCardItemRole.DynamicValue)
            {
                plan.DynamicFields.Add(item);
            }
            else if (item.Role == IdCardItemRole.StaticKept)
            {
                plan.StaticElements.Add(item);
            }
        }

        if (!hasPhoto)
        {
            plan.PhotoSlot.Found = false;
            plan.PhotoSlot.ShapeStaticId = 0;
        }

        plan.AllItems.Clear();
        plan.AllItems.AddRange(deduped);

        for (var i = 0; i < plan.DynamicFields.Count; i++)
        {
            plan.DynamicFields[i].Id = $"field_{i + 1}";
        }
    }

    public static string GetStableColumnKey(IdCardFieldPlanItem? field)
    {
        if (field == null) return string.Empty;
        if (field.ShapeStaticId > 0)
        {
            return $"shape:{field.ShapeStaticId}:{field.InlineLineStart}";
        }
        if (!string.IsNullOrWhiteSpace(field.Placeholder))
        {
            return $"tag:{field.Placeholder.Trim()}";
        }
        return field.Id ?? string.Empty;
    }

    public static bool TryResolveSavedColumnChoice(
        IdCardFieldPlanItem? field,
        IReadOnlyDictionary<string, string>? savedChoices,
        IReadOnlyList<string> availableHeaders,
        string skipColumnOption,
        out string resolvedColumn,
        out bool migratedFromLegacyKey)
    {
        resolvedColumn = string.Empty;
        migratedFromLegacyKey = false;
        if (field == null || savedChoices == null || savedChoices.Count == 0 || availableHeaders.Count == 0)
        {
            return false;
        }

        bool IsValidChoice(string? candidate)
        {
            if (string.IsNullOrWhiteSpace(candidate)) return false;
            if (string.Equals(candidate, skipColumnOption, StringComparison.Ordinal)) return true;
            for (var i = 0; i < availableHeaders.Count; i++)
            {
                if (string.Equals(availableHeaders[i], candidate, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        var stableKey = GetStableColumnKey(field);
        if (!string.IsNullOrWhiteSpace(stableKey) &&
            savedChoices.TryGetValue(stableKey, out var direct) &&
            IsValidChoice(direct))
        {
            resolvedColumn = direct!;
            return true;
        }

        // Migrate legacy configs previously keyed by sequential field.Id or Placeholder.
        string?[] legacyKeys = { field.Id, field.Placeholder };
        foreach (var legacyKey in legacyKeys)
        {
            if (!string.IsNullOrWhiteSpace(legacyKey) &&
                !string.Equals(legacyKey, stableKey, StringComparison.OrdinalIgnoreCase) &&
                savedChoices.TryGetValue(legacyKey!, out var legacyVal) &&
                IsValidChoice(legacyVal))
            {
                resolvedColumn = legacyVal!;
                migratedFromLegacyKey = true;
                return true;
            }
        }

        return false;
    }

    public static bool IsMergedOutputLayerNames(IEnumerable<string>? layerNames)
    {
        if (layerNames == null) return false;
        var hasBackground = false;
        var hasMergedFields = false;
        foreach (var name in layerNames)
        {
            if (string.Equals(name, "Background", StringComparison.OrdinalIgnoreCase)) hasBackground = true;
            else if (string.Equals(name, "Merged Fields", StringComparison.OrdinalIgnoreCase)) hasMergedFields = true;
            if (hasBackground && hasMergedFields) return true;
        }
        return false;
    }

    public static string NormalizePlaceholderFromLabel(string labelText, out string canonicalKey, out string valueType)
    {
        var rawTrim = (labelText ?? string.Empty).Trim();
        if (ContainsAny(rawTrim, "पता"))
        {
            canonicalKey = "address";
            valueType = "address";
            return "@Address";
        }
        if (ContainsAny(rawTrim, "नगर", "शहर", "ग्राम"))
        {
            canonicalKey = "city";
            valueType = "text";
            return "@City";
        }
        if (ContainsAny(rawTrim, "मोबाइल", "मो.नं", "मो नं", "मो."))
        {
            canonicalKey = "mobile";
            valueType = "phone";
            return "@Mobile";
        }
        if (ContainsAny(rawTrim, "फ़ोन", "फोन"))
        {
            canonicalKey = "phone";
            valueType = "phone";
            return "@Phone";
        }
        if (ContainsAny(rawTrim, "आयु", "उम्र"))
        {
            canonicalKey = "age";
            valueType = "text";
            return "@Age";
        }
        if (ContainsAny(rawTrim, "नाम"))
        {
            canonicalKey = "name";
            valueType = "text";
            return "@Name";
        }

        var upper = Regex.Replace(rawTrim.ToUpperInvariant(), "[^A-Z0-9\\s/]+", " ");
        upper = Regex.Replace(upper, "\\s+", " ").Trim();
        if (ContainsWord(upper, "AGE") || ContainsAny(upper, "VK Q"))
        {
            canonicalKey = "age";
            valueType = "text";
            return "@Age";
        }

        if (ContainsAny(upper, "DATE OF BIRTH", "DATE OF BITH", "D O B", "DOB", "BIRTH"))
        {
            canonicalKey = "dob";
            valueType = "date";
            return "@DOB";
        }
        if (ContainsAny(upper, "DATE OF JOINING", "D O J", "DOJ", "JOINING"))
        {
            canonicalKey = "doj";
            valueType = "date";
            return "@DOJ";
        }
        if (ContainsAny(upper, "VALID UPTO", "VALIDITY", "EXPIRY", "ISSUE DATE"))
        {
            canonicalKey = "valid_upto";
            valueType = "date";
            return "@ValidUpto";
        }
        if (ContainsAny(upper, "PARENT"))
        {
            canonicalKey = "parents_name";
            valueType = "text";
            return "@ParentsName";
        }
        if (ContainsAny(upper, "GUARDIAN", "GARDIAN"))
        {
            canonicalKey = "guardian_name";
            valueType = "text";
            return "@GuardianName";
        }
        if (ContainsAny(upper, "FATHER", "HUS", "F S NAME", "FS NAME", "FT S NAME", "FTS NAME", "F NAME", "F/NAME", "F H NAME", "F/H NAME", "S/O", "D/O", "W/O", "C/O", "SON OF", "DAUGHTER OF", "WIFE OF", "CARE OF"))
        {
            canonicalKey = "father_husband_name";
            valueType = "text";
            return "@FatherHusbandName";
        }
        if (ContainsAny(upper, "MOTHER", "M S NAME", "M NAME", "M/NAME"))
        {
            canonicalKey = "mother_name";
            valueType = "text";
            return "@MotherName";
        }
        if (ContainsAny(upper, "BLOOD", "B G") || ContainsWord(upper, "BG"))
        {
            canonicalKey = "blood_group";
            valueType = "blood_group";
            return "@BloodGroup";
        }
        if (ContainsAny(upper, "EMERG", "ALT NO", "ALTERNATE NO", "HOME NO", "RES NO"))
        {
            canonicalKey = "emergency_contact";
            valueType = "phone";
            return "@EmergencyContact";
        }
        if (ContainsAny(upper, "WHATSAPP"))
        {
            canonicalKey = "whatsapp";
            valueType = "phone";
            return "@WhatsApp";
        }
        if (ContainsAny(upper, "CONTACT", "CONT NO", "HELPLINE") || ContainsWord(upper, "CONT"))
        {
            canonicalKey = "contact";
            valueType = "phone";
            return "@Contact";
        }
        if (ContainsAny(upper, "PHONE", "TELEPHONE", "PH NO") || ContainsWord(upper, "PH", "TEL"))
        {
            canonicalKey = "phone";
            valueType = "phone";
            return "@Phone";
        }
        if (ContainsAny(upper, "MOBILE", "MOB") || ContainsWord(upper, "CELL"))
        {
            canonicalKey = "mobile";
            valueType = "phone";
            return "@Mobile";
        }
        if (ContainsAny(upper, "ADDRESS", "RESIDENCE", "LOCATION", "पता") || ContainsWord(upper, "ADD"))
        {
            canonicalKey = "address";
            valueType = "address";
            return "@Address";
        }
        if (ContainsAny(upper, "CITY", "TOWN", "VILLAGE", "NAGAR", "SHAHAR", "नगर", "शहर", "ग्राम") || ContainsWord(upper, "PLACE", "UXJ"))
        {
            canonicalKey = "city";
            valueType = "text";
            return "@City";
        }
        if (ContainsAny(upper, "DESIGNATION", "JOB TITLE") || ContainsWord(upper, "POST", "ROLE"))
        {
            canonicalKey = "designation";
            valueType = "text";
            return "@Designation";
        }
        if (ContainsAny(upper, "DEPARTMENT", "DEPT", "BRANCH", "STREAM", "COURSE", "BATCH", "SEMESTER") || ContainsWord(upper, "SEM"))
        {
            canonicalKey = "department";
            valueType = "text";
            return "@Department";
        }
        if (ContainsAny(upper, "CLASS", "STANDARD", "GRADE") || ContainsWord(upper, "STD"))
        {
            canonicalKey = "class_section";
            valueType = "text";
            return "@Class";
        }
        if (ContainsAny(upper, "SECTION", "DIVISION") || ContainsWord(upper, "SEC", "DIV"))
        {
            canonicalKey = "section";
            valueType = "text";
            return "@Section";
        }
        if (ContainsAny(upper, "ROLL"))
        {
            canonicalKey = "roll_no";
            valueType = "text";
            return "@RollNo";
        }
        if (ContainsAny(upper, "ADMISSION", "ADM NO"))
        {
            canonicalKey = "admission_no";
            valueType = "text";
            return "@AdmissionNo";
        }
        if (ContainsAny(upper, "EMP ID", "EMP CODE", "STAFF ID", "ID NO", "ID NUMBER", "CARD NO", "REG NO", "SR NO"))
        {
            canonicalKey = "id_number";
            valueType = "text";
            return "@IdNumber";
        }
        if (ContainsAny(upper, "HOUSE"))
        {
            canonicalKey = "house";
            valueType = "text";
            return "@House";
        }
        if (ContainsAny(upper, "BUS", "ROUTE"))
        {
            canonicalKey = "bus_route";
            valueType = "text";
            return "@BusRoute";
        }
        if (ContainsAny(upper, "SESSION", "ACADEMIC YEAR"))
        {
            canonicalKey = "session";
            valueType = "text";
            return "@Session";
        }
        if (ContainsAny(upper, "EMAIL", "E MAIL") || ContainsWord(upper, "MAIL"))
        {
            canonicalKey = "email";
            valueType = "email";
            return "@Email";
        }
        if (ContainsAny(upper, "NAME"))
        {
            canonicalKey = "name";
            valueType = "text";
            return "@Name";
        }

        // Custom unknown key -> sanitize cleanly into snake_case & @PascalCase tag
        var words = upper.Split(new[] { ' ', '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            canonicalKey = "field";
            valueType = "text";
            return "@Field";
        }

        var keySb = new StringBuilder();
        var tagSb = new StringBuilder("@");
        for (var i = 0; i < words.Length && i < 4; i++)
        {
            var w = words[i].ToLowerInvariant();
            if (i > 0) keySb.Append('_');
            keySb.Append(w);
            tagSb.Append(char.ToUpperInvariant(w[0]));
            if (w.Length > 1) tagSb.Append(w.Substring(1));
        }
        canonicalKey = keySb.ToString();
        valueType = "text";
        return tagSb.ToString();
    }

    /// <summary>
    /// Formats a user-entered or inferred tag name into canonical <c>@TagName</c> form.
    /// </summary>
    public static string FormatTagToken(string? rawName)
    {
        var stripped = Regex.Replace(
            (rawName ?? string.Empty).Trim(),
            "^(?:[@#]+|<<|\\{\\{|\\[)+|(?:>>|\\}\\}|\\])+$",
            string.Empty).Trim();
        var cleaned = Regex.Replace(stripped, "[^A-Za-z0-9_\\s-]+", " ").Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return "@Field";
        }

        var parts = cleaned.Split(new[] { ' ', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
        var sb = new StringBuilder("@");
        foreach (var part in parts)
        {
            sb.Append(char.ToUpperInvariant(part[0]));
            if (part.Length > 1)
            {
                sb.Append(part.Substring(1));
            }
        }
        return sb.Length > 1 ? sb.ToString() : "@Field";
    }

    /// <summary>
    /// Infers a clean canonical <c>@Tag</c>, snake_case key, and value type when a user
    /// manually selects a CorelDRAW text object and clicks <c>+ Add Field</c>.
    /// </summary>
    public static string InferTagForManualSelection(
        string? shapeName,
        string? text,
        out string canonicalKey,
        out string valueType)
    {
        var trimmedText = (text ?? string.Empty).Trim();
        var explicitMatch = Regex.Match(
            trimmedText,
            "^(?:[@#]\\s*([A-Za-z][A-Za-z0-9_ ]{0,32})|(?:<<|\\{\\{|\\[)\\s*([^>\\}\\]]+?)\\s*(?:>>|\\}\\}|\\]))$");
        if (explicitMatch.Success)
        {
            var isPrefix = explicitMatch.Groups[1].Success;
            var inner = (isPrefix ? explicitMatch.Groups[1].Value : explicitMatch.Groups[2].Value).Trim();
            var normalized = NormalizePlaceholderFromLabel(inner, out canonicalKey, out valueType);
            if (!isPrefix)
            {
                return normalized;
            }

            var formatted = FormatTagToken(inner);
            var snakeFromTag = Regex.Replace(formatted.TrimStart('@'), "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(snakeFromTag))
            {
                canonicalKey = snakeFromTag;
            }
            return formatted;
        }

        if (!string.IsNullOrWhiteSpace(shapeName))
        {
            var fromName = NormalizePlaceholderFromLabel(shapeName!, out canonicalKey, out valueType);
            if (canonicalKey != "field")
            {
                return fromName;
            }
        }

        if (!string.IsNullOrWhiteSpace(trimmedText) &&
            !FillerMaskRegex.IsMatch(trimmedText) &&
            trimmedText.IndexOf(':') < 0 &&
            (IsKnownFieldKey(trimmedText) || StandaloneDynamicKeywords.Contains(CleanLabelText(trimmedText))))
        {
            return NormalizePlaceholderFromLabel(trimmedText, out canonicalKey, out valueType);
        }

        canonicalKey = "custom_field";
        valueType = "text";
        return "@CustomField";
    }

    public static string BuildPrintFlowTemplateJson(IdCardTemplatePlan plan)
    {
        if (plan == null) throw new ArgumentNullException(nameof(plan));

        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine("  \"schemaVersion\": \"2.0\",");
        sb.AppendLine("  \"generator\": \"CorelMate\",");
        sb.Append("  \"document\": \"").Append(EscapeJson(plan.DocumentName)).AppendLine("\",");
        sb.Append("  \"pageIndex\": ").Append(plan.PageIndex.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("  \"isIdCardDetected\": ").Append(plan.IsIdCardDetected ? "true" : "false").AppendLine(",");
        sb.Append("  \"detectionConfidence\": ").Append(plan.DetectionConfidence.ToString(CultureInfo.InvariantCulture)).AppendLine(",");

        sb.Append("  \"detectionReasons\": [");
        for (var i = 0; i < plan.DetectionReasons.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append('"').Append(EscapeJson(plan.DetectionReasons[i])).Append('"');
        }
        sb.AppendLine("],");

        sb.AppendLine("  \"card\": {");
        sb.Append("    \"widthMm\": ").Append(plan.PageWidthMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"heightMm\": ").Append(plan.PageHeightMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"orientation\": \"").Append(EscapeJson(plan.Orientation)).AppendLine("\",");
        sb.AppendLine("    \"unit\": \"mm\",");
        sb.AppendLine("    \"origin\": \"top-left\"");
        sb.AppendLine("  },");

        sb.Append("  \"fontsUsed\": [");
        for (var i = 0; i < plan.FontsUsed.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append('"').Append(EscapeJson(plan.FontsUsed[i])).Append('"');
        }
        sb.AppendLine("],");

        sb.AppendLine("  \"photoSlot\": {");
        sb.Append("    \"found\": ").Append(plan.PhotoSlot.Found ? "true" : "false").AppendLine(",");
        sb.Append("    \"shapeId\": ").Append(plan.PhotoSlot.ShapeStaticId.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"shapeType\": \"").Append(EscapeJson(plan.PhotoSlot.ShapeType)).AppendLine("\",");
        sb.Append("    \"xMm\": ").Append(plan.PhotoSlot.XMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"yMm\": ").Append(plan.PhotoSlot.YMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"widthMm\": ").Append(plan.PhotoSlot.WidthMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"heightMm\": ").Append(plan.PhotoSlot.HeightMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"cornerRadiusMm\": ").Append(plan.PhotoSlot.CornerRadiusMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"borderColor\": \"").Append(EscapeJson(plan.PhotoSlot.BorderColorHex)).AppendLine("\",");
        sb.Append("    \"borderWidthMm\": ").Append(plan.PhotoSlot.BorderWidthMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("    \"hasSampleImageStripped\": ").Append((plan.PhotoSlot.HasPowerClip || plan.PhotoSlot.SampleContentShapeIds.Count > 0) ? "true" : "false").AppendLine();
        sb.AppendLine("  },");

        sb.AppendLine("  \"dynamicFields\": [");
        for (var i = 0; i < plan.DynamicFields.Count; i++)
        {
            var f = plan.DynamicFields[i];
            sb.AppendLine("    {");
            sb.Append("      \"id\": \"").Append(EscapeJson(f.Id)).AppendLine("\",");
            sb.Append("      \"shapeId\": ").Append(f.ShapeStaticId.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"page\": ").Append(f.PageIndex.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"key\": \"").Append(EscapeJson(f.Key)).AppendLine("\",");
            sb.Append("      \"placeholder\": \"").Append(EscapeJson(f.Placeholder)).AppendLine("\",");
            sb.Append("      \"label\": \"").Append(EscapeJson(f.Label)).AppendLine("\",");
            sb.Append("      \"valueType\": \"").Append(EscapeJson(f.ValueType)).AppendLine("\",");
            sb.Append("      \"pairingMode\": \"").Append(EscapeJson(f.PairingMode)).AppendLine("\",");
            if (!string.IsNullOrEmpty(f.PrefixText))
            {
                sb.Append("      \"prefixText\": \"").Append(EscapeJson(f.PrefixText)).AppendLine("\",");
            }
            if (!string.IsNullOrWhiteSpace(f.PrefixFont))
            {
                sb.Append("      \"prefixFont\": \"").Append(EscapeJson(f.PrefixFont)).AppendLine("\",");
            }
            if (f.PrefixSizePt > 1.0)
            {
                sb.Append("      \"prefixSizePt\": ").Append(f.PrefixSizePt.ToString("0.0", CultureInfo.InvariantCulture)).AppendLine(",");
            }
            if (!string.IsNullOrEmpty(f.SuffixText))
            {
                sb.Append("      \"suffixText\": \"").Append(EscapeJson(f.SuffixText)).AppendLine("\",");
            }
            if (!string.IsNullOrWhiteSpace(f.SuffixFont))
            {
                sb.Append("      \"suffixFont\": \"").Append(EscapeJson(f.SuffixFont)).AppendLine("\",");
            }
            if (f.SuffixSizePt > 1.0)
            {
                sb.Append("      \"suffixSizePt\": ").Append(f.SuffixSizePt.ToString("0.0", CultureInfo.InvariantCulture)).AppendLine(",");
            }
            sb.Append("      \"sampleValue\": \"").Append(EscapeJson(SingleLine(f.SampleValue))).AppendLine("\",");
            sb.Append("      \"multiLine\": ").Append(f.MultiLine ? "true" : "false").AppendLine(",");
            sb.Append("      \"xMm\": ").Append(f.XMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"yMm\": ").Append(f.YMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"widthMm\": ").Append(f.WidthMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"heightMm\": ").Append(f.HeightMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            if (f.AnchorXMm.HasValue)
            {
                sb.Append("      \"anchorXMm\": ").Append(f.AnchorXMm.Value.ToString("0.000", CultureInfo.InvariantCulture)).AppendLine(",");
            }
            if (f.BaselineYMm.HasValue)
            {
                sb.Append("      \"baselineYMm\": ").Append(f.BaselineYMm.Value.ToString("0.000", CultureInfo.InvariantCulture)).AppendLine(",");
            }
            sb.Append("      \"alignment\": \"").Append(EscapeJson(f.Alignment)).AppendLine("\",");
            sb.Append("      \"font\": \"").Append(EscapeJson(f.Font)).AppendLine("\",");
            sb.Append("      \"sizePt\": ").Append(f.SizePt.ToString("0.0", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"bold\": ").Append(f.Bold ? "true" : "false").AppendLine(",");
            sb.Append("      \"italic\": ").Append(f.Italic ? "true" : "false").AppendLine(",");
            if (f.OutlineWidthMm > 0.001 && !string.IsNullOrWhiteSpace(f.OutlineColorHex))
            {
                sb.Append("      \"outlineWidthMm\": ").Append(f.OutlineWidthMm.ToString("0.000", CultureInfo.InvariantCulture)).AppendLine(",");
                sb.Append("      \"outlineColor\": \"").Append(EscapeJson(f.OutlineColorHex)).AppendLine("\",");
                sb.Append("      \"outlineBehindFill\": ").Append(f.OutlineBehindFill ? "true" : "false").AppendLine(",");
                sb.Append("      \"outlineScaleWithObject\": ").Append(f.OutlineScaleWithObject ? "true" : "false").AppendLine(",");
            }
            sb.Append("      \"color\": \"").Append(EscapeJson(f.ColorHex)).AppendLine("\"");
            sb.Append("    }");
            sb.AppendLine(i < plan.DynamicFields.Count - 1 ? "," : string.Empty);
        }
        sb.AppendLine("  ],");

        sb.AppendLine("  \"staticElements\": [");
        for (var i = 0; i < plan.StaticElements.Count; i++)
        {
            var s = plan.StaticElements[i];
            sb.AppendLine("    {");
            sb.Append("      \"shapeId\": ").Append(s.ShapeStaticId.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"page\": ").Append(s.PageIndex.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"role\": \"").Append(EscapeJson(s.Label)).AppendLine("\",");
            sb.Append("      \"text\": \"").Append(EscapeJson(SingleLine(s.OriginalText))).AppendLine("\",");
            sb.Append("      \"xMm\": ").Append(s.XMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"yMm\": ").Append(s.YMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"widthMm\": ").Append(s.WidthMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"heightMm\": ").Append(s.HeightMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"font\": \"").Append(EscapeJson(s.Font)).AppendLine("\",");
            sb.Append("      \"sizePt\": ").Append(s.SizePt.ToString("0.0", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("      \"color\": \"").Append(EscapeJson(s.ColorHex)).AppendLine("\"");
            sb.Append("    }");
            sb.AppendLine(i < plan.StaticElements.Count - 1 ? "," : string.Empty);
        }
        sb.AppendLine("  ]");
        sb.Append("}");
        return sb.ToString();
    }

    private static IdCardPhotoSlotPlan DetectPhotoSlot(IdCardPageAnalysisInput input)
    {
        var result = new IdCardPhotoSlotPlan();
        var cardW = Math.Max(1.0, input.PageWidthMm);
        var cardH = Math.Max(1.0, input.PageHeightMm);

        var parentById = new Dictionary<int, int>();
        foreach (var g in input.GraphicShapes)
        {
            if (g.StaticId != 0 && g.ParentGroupStaticId != 0)
            {
                parentById[g.StaticId] = g.ParentGroupStaticId;
            }
        }

        IdCardGraphicShapeInput? bestFrame = null;
        var bestScore = int.MinValue;

        foreach (var gs in input.GraphicShapes)
        {
            // Exclude full-card backgrounds/borders and tiny decorative shapes
            if (gs.WidthMm >= cardW * 0.72 && gs.HeightMm >= cardH * 0.72) continue;
            if (gs.WidthMm < 10.0 || gs.HeightMm < 11.0 || gs.AreaMm2 < 140.0) continue;

            var aspect = gs.WidthMm / Math.Max(0.1, gs.HeightMm);
            if (aspect < 0.40 || aspect > 2.20) continue;

            var isFrameType = gs.ShapeType == "rectangle" ||
                              gs.ShapeType == "roundedRectangle" ||
                              gs.ShapeType == "ellipse" ||
                              gs.ShapeType == "polygon" ||
                              gs.ShapeType == "curve";

            var score = 0;
            if (isFrameType) score += 20;
            else if (gs.ShapeType == "bitmap") score += 8;
            else continue; // standalone generic group without container shouldn't steal frame identity

            if (gs.HasPowerClip) score += 45;

            var hasInnerContent = input.GraphicShapes.Any(other =>
                other.StaticId != gs.StaticId &&
                !IsAncestorOf(other.StaticId, gs.StaticId, parentById) &&
                other.WidthMm <= gs.WidthMm * 1.12 &&
                other.HeightMm <= gs.HeightMm * 1.12 &&
                other.AreaMm2 >= gs.AreaMm2 * 0.12 &&
                IsCenterInside(other, gs));
            if (hasInnerContent) score += 35;

            if (gs.HasOutline) score += 25;
            if (aspect >= 0.65 && aspect <= 1.35) score += 20;
            else if (aspect >= 0.50 && aspect <= 1.60) score += 10;

            if (gs.WidthMm >= 15.0 && gs.WidthMm <= 38.0 && gs.HeightMm >= 17.0 && gs.HeightMm <= 46.0)
            {
                score += 25;
            }

            if (cardH >= cardW)
            {
                // Portrait card: photo typically sits centered horizontally in upper-mid band
                if (Math.Abs(gs.CenterXMm - cardW / 2.0) <= cardW * 0.18) score += 20;
                if (gs.YMm <= cardH * 0.18 && gs.HeightMm <= cardH * 0.22) score -= 35; // top logo/badge header
                if (gs.YMm >= cardH * 0.70) score -= 35; // bottom signature/stamp
            }
            else
            {
                // Landscape card: photo usually sits in middle Y band on left or right side
                if (gs.YMm >= cardH * 0.12 && gs.BottomMm <= cardH * 0.90) score += 15;
            }

            if (score > bestScore && score >= 45)
            {
                bestScore = score;
                bestFrame = gs;
            }
        }

        if (bestFrame == null) return result;

        result.Found = true;
        result.ShapeStaticId = bestFrame.StaticId;
        result.ShapeType = bestFrame.ShapeType;
        result.XMm = bestFrame.XMm;
        result.YMm = bestFrame.YMm;
        result.WidthMm = bestFrame.WidthMm;
        result.HeightMm = bestFrame.HeightMm;
        result.CornerRadiusMm = bestFrame.CornerRadiusMm;
        result.BorderColorHex = bestFrame.HasOutline ? bestFrame.BorderColorHex : "#000000";
        result.BorderWidthMm = bestFrame.BorderWidthMm;
        result.HasPowerClip = bestFrame.HasPowerClip;
        result.IsStandaloneBitmap = bestFrame.ShapeType == "bitmap";

        if (result.IsStandaloneBitmap)
        {
            result.SampleContentShapeIds.Add(bestFrame.StaticId);
        }

        var selectedSampleIds = new HashSet<int>(result.SampleContentShapeIds);
        foreach (var gs in input.GraphicShapes)
        {
            if (gs.StaticId == bestFrame.StaticId) continue;
            if (IsAncestorOf(gs.StaticId, bestFrame.StaticId, parentById)) continue;
            if (HasAnySelectedAncestor(gs.StaticId, parentById, selectedSampleIds)) continue;

            if (gs.WidthMm <= bestFrame.WidthMm * 1.15 &&
                gs.HeightMm <= bestFrame.HeightMm * 1.15 &&
                gs.AreaMm2 >= bestFrame.AreaMm2 * 0.04 &&
                IsCenterInside(gs, bestFrame))
            {
                result.SampleContentShapeIds.Add(gs.StaticId);
                selectedSampleIds.Add(gs.StaticId);
            }
        }

        return result;
    }

    private static bool IsAncestorOf(int potentialAncestorId, int shapeId, Dictionary<int, int> parentById)
    {
        var cur = shapeId;
        var steps = 0;
        while (parentById.TryGetValue(cur, out var parentId) && parentId != 0 && steps++ < 32)
        {
            if (parentId == potentialAncestorId) return true;
            cur = parentId;
        }
        return false;
    }

    private static bool HasAnySelectedAncestor(int shapeId, Dictionary<int, int> parentById, HashSet<int> selectedIds)
    {
        var cur = shapeId;
        var steps = 0;
        while (parentById.TryGetValue(cur, out var parentId) && parentId != 0 && steps++ < 32)
        {
            if (selectedIds.Contains(parentId)) return true;
            cur = parentId;
        }
        return false;
    }

    /// <summary>
    /// Extracts a connected inline prefix (e.g. <c>"नगर : "</c> or <c>"City : "</c>) when the user
    /// selects either a partial substring inside CorelDRAW's Text Tool or an inline key-value text shape,
    /// leaving only the selected/RHS portion as the template field's dynamic value.
    /// </summary>
    public static bool SplitManualSelectionInlinePrefix(
        string? fullText,
        int? partialSelStart,
        int? partialSelLength,
        out string prefixText,
        out string labelPart,
        out string valuePart,
        out int lineIndex,
        out int lineCount,
        string? exactSelectedText = null)
        => SplitManualSelectionInline(
            fullText,
            partialSelStart,
            partialSelLength,
            out prefixText,
            out _,
            out labelPart,
            out valuePart,
            out lineIndex,
            out lineCount,
            exactSelectedText);

    public static bool SplitManualSelectionInline(
        string? fullText,
        int? partialSelStart,
        int? partialSelLength,
        out string prefixText,
        out string suffixText,
        out string labelPart,
        out string valuePart,
        out int lineIndex,
        out int lineCount,
        string? exactSelectedText = null)
    {
        prefixText = string.Empty;
        suffixText = string.Empty;
        labelPart = string.Empty;
        valuePart = string.Empty;
        lineIndex = 0;

        var normalized = NormalizeLineBreaks(fullText).TrimEnd('\n');
        var lines = normalized.Split('\n');
        lineCount = Math.Max(1, lines.Length);

        // 1. Explicit partial Text Tool selection (left, middle, or right substring inside CorelDRAW text)
        if (partialSelStart.HasValue && partialSelLength.HasValue &&
            partialSelStart.Value >= 0 && partialSelLength.Value > 0 &&
            partialSelStart.Value < normalized.Length)
        {
            var start = partialSelStart.Value;
            var len = Math.Min(partialSelLength.Value, normalized.Length - start);
            var selectedSlice = normalized.Substring(start, len);
            var exactTrimmed = (exactSelectedText ?? string.Empty).Trim();

            if ((!string.IsNullOrWhiteSpace(selectedSlice) || !string.IsNullOrEmpty(exactTrimmed)) &&
                selectedSlice.IndexOf('\n') < 0)
            {
                var lineStartOffset = 0;
                for (var i = 0; i < lines.Length; i++)
                {
                    var lineEndOffset = lineStartOffset + lines[i].Length;
                    if (start >= lineStartOffset && start <= lineEndOffset)
                    {
                        lineIndex = i;
                        var colStart = start - lineStartOffset;

                        if (!string.IsNullOrEmpty(exactTrimmed) &&
                            !string.Equals(selectedSlice.Trim(), exactTrimmed, StringComparison.Ordinal))
                        {
                            var searchFrom = Math.Max(0, colStart - 4);
                            var exactIdx = lines[i].IndexOf(exactTrimmed, searchFrom, StringComparison.Ordinal);
                            if (exactIdx < 0) exactIdx = lines[i].IndexOf(exactTrimmed, StringComparison.Ordinal);
                            if (exactIdx >= 0)
                            {
                                colStart = exactIdx;
                                len = exactTrimmed.Length;
                                selectedSlice = lines[i].Substring(colStart, len);
                            }
                        }

                        var rawPrefix = lines[i].Substring(0, Math.Min(colStart, lines[i].Length));
                        var rawAfter = colStart + len < lines[i].Length
                            ? lines[i].Substring(colStart + len)
                            : string.Empty;

                        var trimmedSel = selectedSlice.Trim();
                        if (trimmedSel.Length > 0 && trimmedSel.Length < lines[i].Trim().Length)
                        {
                            var leadWs = rawPrefix.Length == 0 || char.IsWhiteSpace(rawPrefix[rawPrefix.Length - 1])
                                ? string.Empty
                                : new string(selectedSlice.TakeWhile(char.IsWhiteSpace).ToArray());
                            var trailWs = rawAfter.Length == 0 || char.IsWhiteSpace(rawAfter[0])
                                ? string.Empty
                                : new string(selectedSlice.Reverse().TakeWhile(char.IsWhiteSpace).Reverse().ToArray());
                            prefixText = rawPrefix + leadWs;
                            suffixText = trailWs + rawAfter;
                            valuePart = trimmedSel;
                            labelPart = !string.IsNullOrEmpty(prefixText)
                                ? CleanLabelText(Regex.Replace(prefixText, "[\\s:\\u0903\\uFF1A%–-]+$", string.Empty))
                                : string.Empty;
                            return true;
                        }
                        break;
                    }
                    lineStartOffset = lineEndOffset + 1;
                }
            }
        }

        // 2. Pick-tool selection of a single-line "Label : Value" (or KrutiDev "uxj % vgenkckn") or "29 वर्ष"
        if (lines.Length == 1)
        {
            var line0 = lines[0];
            if (TryMatchInlineKeyValueLine(line0.Trim(), out var parsedLabel, out var parsedRhs) &&
                !string.IsNullOrWhiteSpace(parsedRhs))
            {
                var trimmedRhs = parsedRhs.Trim();
                if (!trimmedRhs.StartsWith("@", StringComparison.Ordinal) || line0.IndexOf(':') >= 0 || line0.IndexOf('%') >= 0)
                {
                    if (TrySplitTrailingUnitSuffix(line0, trimmedRhs, out var coreVal, out var autoSuffix))
                    {
                        var valIdx = line0.LastIndexOf(trimmedRhs, StringComparison.Ordinal);
                        prefixText = valIdx >= 0 ? line0.Substring(0, valIdx) : parsedLabel + " : ";
                        suffixText = autoSuffix;
                        valuePart = coreVal;
                    }
                    else
                    {
                        prefixText = line0.Length > trimmedRhs.Length && line0.EndsWith(trimmedRhs, StringComparison.Ordinal)
                            ? line0.Substring(0, line0.Length - trimmedRhs.Length)
                            : parsedLabel + " : ";
                        valuePart = trimmedRhs;
                    }
                    labelPart = CleanLabelText(parsedLabel);
                    lineIndex = 0;
                    return true;
                }
            }
            else if (TrySplitTrailingUnitSuffix(line0, line0.Trim(), out var standaloneCore, out var standaloneSuffix))
            {
                var leadIdx = line0.IndexOf(line0.Trim(), StringComparison.Ordinal);
                prefixText = leadIdx > 0 ? line0.Substring(0, leadIdx) : string.Empty;
                suffixText = standaloneSuffix;
                valuePart = standaloneCore;
                labelPart = "Age";
                lineIndex = 0;
                return true;
            }
        }

        return false;
    }

    private static readonly Regex TrailingUnitRegex = new Regex(
        "^([0-9Xx?]{1,4})(\\s+(?:वर्ष|साल|माह|महीने|दिन|बजे|yrs?\\.?|years?|y\\.?|o\\s*[\"']?kZ))$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static bool TrySplitTrailingUnitSuffix(string fullLine, string rhs, out string coreValue, out string suffixText)
    {
        var m = TrailingUnitRegex.Match((rhs ?? string.Empty).Trim());
        if (m.Success)
        {
            coreValue = m.Groups[1].Value;
            suffixText = m.Groups[2].Value;
            return true;
        }
        coreValue = rhs ?? string.Empty;
        suffixText = string.Empty;
        return false;
    }

    private static bool TryAnalyzeCompositeInlineLines(
        IdCardTextShapeInput ts,
        double pageHeightMm,
        out List<IdCardFieldPlanItem> inlineFields,
        out string staticLabelsJoined)
    {
        inlineFields = new List<IdCardFieldPlanItem>();
        staticLabelsJoined = string.Empty;

        var lines = NormalizeLineBreaks(ts.Text).TrimEnd('\n').Split('\n');
        var hasColonFieldLine = false;
        var inCardBody = ts.YMm >= pageHeightMm * 0.20 && ts.YMm < pageHeightMm * 0.90;
        foreach (var line in lines)
        {
            if (!TryMatchInlineKeyValueLine(line.Trim(), out var labelPart, out var rhs)) continue;
            if (string.IsNullOrEmpty(rhs)) continue;

            if (IsPlaceholderValueText(rhs) ||
                (inCardBody && IsKnownFieldKey(CleanLabelText(labelPart)) && !IsStaticFooterOrContactValue(labelPart, rhs)))
            {
                hasColonFieldLine = true;
                break;
            }
        }

        if (!hasColonFieldLine) return false;

        // Protect footer banners containing concrete real school/company addresses (not masks).
        var singleText = NormalizeLineBreaks(ts.Text);
        if (ts.YMm >= pageHeightMm * 0.80 &&
            !InlineMaskContentRegex.IsMatch(singleText) &&
            (singleText.IndexOf('|') >= 0 || Regex.IsMatch(singleText, "\\b\\d{6}\\b")))
        {
            return false;
        }

        var lineCount = Math.Max(1, lines.Length);
        var lineHeightMm = ts.HeightMm / lineCount;
        var labelLines = new List<string>();
        IdCardFieldPlanItem? currentInline = null;

        for (var i = 0; i < lines.Length; i++)
        {
            var lineText = lines[i].Trim();
            if (string.IsNullOrEmpty(lineText)) continue;

            if (TryMatchInlineKeyValueLine(lineText, out var labelPart, out var rhsPart))
            {
                var treatAsInlineField = !string.IsNullOrEmpty(rhsPart) &&
                                         (IsPlaceholderValueText(rhsPart) ||
                                          (inCardBody && IsKnownFieldKey(CleanLabelText(labelPart)) && !IsStaticFooterOrContactValue(labelPart, rhsPart)));
                if (treatAsInlineField)
                {
                    var keyPlaceholder = NormalizePlaceholderFromLabel(labelPart, out var key, out var valueType);
                    var hasUnitSuffix = TrySplitTrailingUnitSuffix(lineText, rhsPart, out var coreRhs, out var unitSuffix);
                    var rhsIdx = lineText.LastIndexOf(rhsPart, StringComparison.Ordinal);
                    var prefixText = rhsIdx >= 0 ? lineText.Substring(0, rhsIdx) : labelPart + " : ";
                    var suffixText = hasUnitSuffix ? unitSuffix : string.Empty;

                    currentInline = new IdCardFieldPlanItem
                    {
                        PageIndex = ts.PageIndex,
                        ShapeStaticId = ts.StaticId,
                        ShapeName = ts.Name,
                        Role = IdCardItemRole.DynamicValue,
                        Key = key,
                        Placeholder = keyPlaceholder,
                        Label = labelPart,
                        ValueType = valueType,
                        PairingMode = "inline_key_value",
                        OriginalText = lineText,
                        SampleValue = hasUnitSuffix ? coreRhs : rhsPart,
                        IsInlineKeyValuePart = true,
                        PrefixText = prefixText,
                        SuffixText = suffixText,
                        InlineLineStart = i,
                        InlineLineCount = 1,
                        XMm = ts.XMm,
                        YMm = ts.YMm + i * lineHeightMm,
                        WidthMm = ts.WidthMm,
                        HeightMm = lineHeightMm,
                        Alignment = ts.Alignment,
                        Font = ts.Font,
                        SizePt = ts.SizePt,
                        Bold = ts.Bold,
                        Italic = ts.Italic,
                        ColorHex = ts.ColorHex,
                        OutlineWidthMm = ts.OutlineWidthMm,
                        OutlineColorHex = ts.OutlineColorHex,
                        OutlineBehindFill = ts.OutlineBehindFill,
                        OutlineScaleWithObject = ts.OutlineScaleWithObject
                    };
                    inlineFields.Add(currentInline);
                    labelLines.Add(labelPart);
                    continue;
                }
            }

            if (currentInline != null &&
                (IsPlaceholderValueText(lineText) ||
                 (string.Equals(currentInline.ValueType, "phone", StringComparison.OrdinalIgnoreCase) && IsPhoneMask(lineText))))
            {
                currentInline.MultiLine = true;
                currentInline.InlineLineCount++;
                currentInline.HeightMm += lineHeightMm;
                currentInline.SampleValue += " " + lineText;
            }
            else
            {
                currentInline = null;
                labelLines.Add(lineText);
            }
        }

        staticLabelsJoined = string.Join(" | ", labelLines);
        return inlineFields.Count > 0;
    }

    private static IdCardFieldPlanItem CreateDynamicItemFromWholeShape(IdCardTextShapeInput ts, string rawText)
    {
        var lineCount = rawText.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n')
            .Count(l => !string.IsNullOrWhiteSpace(l));

        var item = new IdCardFieldPlanItem
        {
            PageIndex = ts.PageIndex,
            ShapeStaticId = ts.StaticId,
            ShapeName = ts.Name,
            Role = IdCardItemRole.DynamicValue,
            OriginalText = ts.Text,
            SampleValue = rawText,
            MultiLine = lineCount > 1,
            XMm = ts.XMm,
            YMm = ts.YMm,
            WidthMm = ts.WidthMm,
            HeightMm = ts.HeightMm,
            Alignment = ts.Alignment,
            Font = ts.Font,
            SizePt = ts.SizePt,
            Bold = ts.Bold,
            Italic = ts.Italic,
            ColorHex = ts.ColorHex,
            OutlineWidthMm = ts.OutlineWidthMm,
            OutlineColorHex = ts.OutlineColorHex,
            OutlineBehindFill = ts.OutlineBehindFill,
            OutlineScaleWithObject = ts.OutlineScaleWithObject
        };

        // Handle explicit @Tag, #Tag, or <<Placeholder>> written directly by designer
        var explicitMatch = Regex.Match(
            rawText,
            "^(?:[@#]\\s*([A-Za-z][A-Za-z0-9_ ]{0,32})|(?:<<|\\{\\{|\\[)\\s*([^>\\}\\]]+?)\\s*(?:>>|\\}\\}|\\]))$");
        if (explicitMatch.Success)
        {
            var isPrefixTag = explicitMatch.Groups[1].Success;
            var inner = (isPrefixTag ? explicitMatch.Groups[1].Value : explicitMatch.Groups[2].Value).Trim();
            var normalizedTag = NormalizePlaceholderFromLabel(inner, out var key, out var valType);
            if (isPrefixTag)
            {
                var formatted = FormatTagToken(inner);
                item.Placeholder = formatted;
                var snakeFromTag = Regex.Replace(formatted.TrimStart('@'), "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
                item.Key = string.IsNullOrWhiteSpace(snakeFromTag) ? key : snakeFromTag;
                item.ValueType = valType;
            }
            else
            {
                item.Placeholder = normalizedTag;
                item.Key = key;
                item.ValueType = valType;
            }
            item.Label = inner;
            item.PairingMode = "explicit_tag";
        }
        else if (StandaloneDynamicKeywords.Contains(rawText))
        {
            item.Placeholder = NormalizePlaceholderFromLabel(rawText, out var key, out var valType);
            item.Key = key;
            item.ValueType = valType;
            item.Label = rawText;
            item.PairingMode = "keyword_standalone";
        }

        return item;
    }

    private static void PairDynamicFieldsWithLabels(
        List<IdCardFieldPlanItem> dynamicCandidates,
        List<IdCardTextShapeInput> candidateLabels,
        IdCardPhotoSlotPlan photoSlot,
        IdCardPageAnalysisInput input,
        HashSet<int> consumedLabelIds)
    {
        foreach (var dyn in dynamicCandidates)
        {
            if (dyn.IsInlineKeyValuePart || !string.IsNullOrEmpty(dyn.Key)) continue;
            var isClassValue = IsClassOrSectionValueText(dyn.SampleValue, allowPlainSingleDigit: false);

            // 1. Look to the LEFT on same baseline/center row (Image 1 style)
            var horizontalMatch = candidateLabels
                .Where(lbl => !consumedLabelIds.Contains(lbl.StaticId))
                .Where(lbl => !isClassValue || IsKnownFieldKey(lbl.Text))
                .Where(lbl => !IsPurePunctuation(lbl.Text))
                .Where(lbl => !StaticBannerIndicators.Contains(CleanLabelText(lbl.Text)))
                .Where(lbl => !StaticFooterIndicators.Contains(CleanLabelText(lbl.Text)))
                .Where(lbl => lbl.YMm >= (photoSlot.Found ? photoSlot.YMm - 5.0 : input.PageHeightMm * 0.16))
                .Where(lbl => lbl.YMm < input.PageHeightMm * 0.88)
                .Where(lbl => lbl.CenterXMm < dyn.XMm && lbl.RightMm <= dyn.XMm + 8.0)
                .Where(lbl =>
                    Math.Abs(lbl.CenterYMm - dyn.CenterYMm) <= Math.Max(lbl.HeightMm, 4.0) * 0.85 ||
                    Math.Abs(lbl.YMm - dyn.YMm) <= 3.5)
                .OrderByDescending(lbl => lbl.RightMm)
                .FirstOrDefault();

            if (horizontalMatch != null)
            {
                var cleanLbl = CleanLabelText(horizontalMatch.Text);
                dyn.Label = cleanLbl;
                dyn.Placeholder = NormalizePlaceholderFromLabel(cleanLbl, out var key, out var valType);
                dyn.Key = key;
                dyn.ValueType = valType;
                dyn.PairingMode = "horizontal_key_value";
                consumedLabelIds.Add(horizontalMatch.StaticId);
                continue;
            }

            // 2. Unkeyed Name priority directly below Photo Frame before stacked label search
            var isBelowPhoto = photoSlot.Found &&
                               dyn.YMm >= photoSlot.BottomMm - 2.0 &&
                               dyn.YMm <= photoSlot.BottomMm + 16.0 &&
                               !dynamicCandidates.Any(d => d.Key == "name") &&
                               !IsDateOrPhoneMask(dyn.SampleValue) &&
                               !IsClassOrSectionValueText(dyn.SampleValue, allowPlainSingleDigit: false);

            if (isBelowPhoto)
            {
                dyn.Key = "name";
                dyn.Placeholder = "@Name";
                dyn.Label = "Name";
                dyn.ValueType = "text";
                dyn.PairingMode = "inferred_below_photo";
                continue;
            }

            // 3. Look directly ABOVE (Stacked Key-over-Value, Image 2 style)
            var stackedMatch = candidateLabels
                .Where(lbl => !consumedLabelIds.Contains(lbl.StaticId))
                .Where(lbl => !isClassValue || IsKnownFieldKey(lbl.Text))
                .Where(lbl => !photoSlot.Found || IsKnownFieldKey(lbl.Text) || lbl.YMm > photoSlot.BottomMm + 8.0)
                .Where(lbl => !IsPurePunctuation(lbl.Text))
                .Where(lbl => !StaticFooterIndicators.Contains(CleanLabelText(lbl.Text)))
                .Where(lbl => !StaticBannerIndicators.Contains(CleanLabelText(lbl.Text)))
                .Where(lbl => lbl.Text.Trim().Length <= 32)
                .Where(lbl => dyn.YMm - lbl.BottomMm >= -1.8 && dyn.YMm - lbl.BottomMm <= 6.5)
                .Select(lbl => new
                {
                    Label = lbl,
                    Overlap = HorizontalOverlapMm(lbl.XMm, lbl.RightMm, dyn.XMm, dyn.XMm + dyn.WidthMm),
                    LeftDiff = Math.Abs(lbl.XMm - dyn.XMm),
                    CenterDiff = Math.Abs(lbl.CenterXMm - (dyn.XMm + dyn.WidthMm / 2.0)),
                    VertGap = Math.Abs(dyn.YMm - lbl.BottomMm)
                })
                .Where(x => x.Overlap > 0.5 || x.LeftDiff <= 6.0 || x.CenterDiff <= 6.0)
                .OrderBy(x => x.LeftDiff <= 6.0 ? x.VertGap : x.VertGap + 2.0)
                .ThenBy(x => x.LeftDiff)
                .FirstOrDefault();

            if (stackedMatch != null)
            {
                var cleanLbl = CleanLabelText(stackedMatch.Label.Text);
                dyn.Label = cleanLbl;
                dyn.Placeholder = NormalizePlaceholderFromLabel(cleanLbl, out var key, out var valType);
                dyn.Key = key;
                dyn.ValueType = valType;
                dyn.PairingMode = "stacked_key_above_value";
                consumedLabelIds.Add(stackedMatch.Label.StaticId);
                continue;
            }

            // 4. Unkeyed inference (Class/Section, Date pattern, Phone mask, or Custom field)
            if (IsClassOrSectionValueText(dyn.SampleValue, allowPlainSingleDigit: false))
            {
                dyn.Key = "class_section";
                dyn.Placeholder = "@Class";
                dyn.Label = "Class & Section";
                dyn.ValueType = "text";
                dyn.PairingMode = "inferred_class_section";
            }
            else if (IsDateMask(dyn.SampleValue))
            {
                dyn.Key = "date";
                dyn.Placeholder = "@Date";
                dyn.Label = "Date";
                dyn.ValueType = "date";
                dyn.PairingMode = "inferred_date_mask";
            }
            else if (IsPhoneMask(dyn.SampleValue))
            {
                dyn.Key = "mobile";
                dyn.Placeholder = "@Mobile";
                dyn.Label = "Mobile";
                dyn.ValueType = "phone";
                dyn.PairingMode = "inferred_phone_mask";
            }
            else
            {
                dyn.Key = "custom_field";
                dyn.Placeholder = "@Field";
                dyn.Label = "Custom Field";
                dyn.ValueType = "text";
                dyn.PairingMode = "inferred_unkeyed";
            }
        }
    }

    private static void PromotePairedRealValuesForUnpairedKeys(
        List<IdCardFieldPlanItem> dynamicCandidates,
        List<IdCardTextShapeInput> candidateLabels,
        List<IdCardTextShapeInput> rawStaticTexts,
        IdCardPhotoSlotPlan photoSlot,
        IdCardPageAnalysisInput input,
        HashSet<int> consumedLabelIds,
        HashSet<int> consumedValueIds)
    {
        var minY = photoSlot.Found ? photoSlot.YMm - 5.0 : input.PageHeightMm * 0.22;
        var maxY = input.PageHeightMm * 0.94;

        foreach (var lbl in candidateLabels)
        {
            if (consumedLabelIds.Contains(lbl.StaticId) || consumedValueIds.Contains(lbl.StaticId)) continue;
            if (lbl.YMm < minY || lbl.YMm > maxY) continue;
            if (!IsKnownFieldKey(lbl.Text)) continue;

            var cleanKey = CleanLabelText(lbl.Text);
            if (StaticBannerIndicators.Contains(cleanKey) || StaticFooterIndicators.Contains(cleanKey)) continue;

            // Look for an adjacent short static text shape that holds sample person data (right or stacked below)
            var pairedValue = rawStaticTexts
                .Where(val => val.StaticId != lbl.StaticId &&
                              !consumedValueIds.Contains(val.StaticId) &&
                              !consumedLabelIds.Contains(val.StaticId) &&
                              !IsPurePunctuation(val.Text) &&
                              !IsKnownFieldKey(val.Text) &&
                              !StaticBannerIndicators.Contains(CleanLabelText(val.Text)) &&
                              !StaticFooterIndicators.Contains(CleanLabelText(val.Text)) &&
                              val.YMm >= minY && val.YMm <= maxY &&
                              !IsStaticFooterOrContactValue(cleanKey, val.Text) &&
                              val.Text.Trim().Length <= 90)
                .Where(val =>
                    (val.XMm >= lbl.RightMm - 2.0 && val.XMm - lbl.RightMm <= 36.0 &&
                     (Math.Abs(val.CenterYMm - lbl.CenterYMm) <= Math.Max(lbl.HeightMm, 4.0) * 0.85 || Math.Abs(val.YMm - lbl.YMm) <= 3.5)) ||
                    (val.YMm - lbl.BottomMm >= -1.8 && val.YMm - lbl.BottomMm <= 6.5 &&
                     (HorizontalOverlapMm(lbl.XMm, lbl.RightMm, val.XMm, val.RightMm) > 0.5 || Math.Abs(lbl.XMm - val.XMm) <= 6.0)))
                .OrderBy(val => Math.Abs(val.YMm - lbl.YMm))
                .ThenBy(val => val.XMm)
                .FirstOrDefault();

            if (pairedValue == null) continue;

            var placeholder = NormalizePlaceholderFromLabel(cleanKey, out var key, out var valType);
            if (valType != "phone" && key != "custom_field" &&
                dynamicCandidates.Any(d => string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var lineCount = NormalizeLineBreaks(pairedValue.Text).Split('\n')
                .Count(l => !string.IsNullOrWhiteSpace(l));

            dynamicCandidates.Add(new IdCardFieldPlanItem
            {
                PageIndex = pairedValue.PageIndex,
                ShapeStaticId = pairedValue.StaticId,
                ShapeName = pairedValue.Name,
                Role = IdCardItemRole.DynamicValue,
                Key = key,
                Placeholder = placeholder,
                Label = cleanKey,
                ValueType = valType,
                PairingMode = "paired_real_sample",
                OriginalText = pairedValue.Text,
                SampleValue = pairedValue.Text.Trim(),
                MultiLine = lineCount > 1,
                XMm = pairedValue.XMm,
                YMm = pairedValue.YMm,
                WidthMm = pairedValue.WidthMm,
                HeightMm = pairedValue.HeightMm,
                Alignment = pairedValue.Alignment,
                Font = pairedValue.Font,
                SizePt = pairedValue.SizePt,
                Bold = pairedValue.Bold,
                Italic = pairedValue.Italic,
                ColorHex = pairedValue.ColorHex
            });

            consumedLabelIds.Add(lbl.StaticId);
            consumedValueIds.Add(pairedValue.StaticId);
        }

        rawStaticTexts.RemoveAll(s => consumedValueIds.Contains(s.StaticId) && !consumedLabelIds.Contains(s.StaticId));
    }

    private static void PromoteIconPairedValues(
        List<IdCardFieldPlanItem> dynamicCandidates,
        List<IdCardTextShapeInput> rawStaticTexts,
        IdCardPhotoSlotPlan photoSlot,
        IdCardPageAnalysisInput input,
        HashSet<int> consumedLabelIds,
        HashSet<int> consumedValueIds)
    {
        if (input.GraphicShapes.Count == 0) return;

        var minBodyY = photoSlot.Found ? Math.Max(photoSlot.YMm, input.PageHeightMm * 0.25) : input.PageHeightMm * 0.25;
        var maxBodyY = input.PageHeightMm * 0.92;

        foreach (var ts in rawStaticTexts.ToList())
        {
            if (consumedValueIds.Contains(ts.StaticId) || consumedLabelIds.Contains(ts.StaticId)) continue;
            if (ts.YMm < minBodyY || ts.YMm >= maxBodyY) continue;
            if (IsPurePunctuation(ts.Text) || IsKnownFieldKey(ts.Text)) continue;

            var trimmed = (ts.Text ?? string.Empty).Trim();
            var clean = CleanLabelText(trimmed);
            if (trimmed.Length < 2 ||
                trimmed.EndsWith(":", StringComparison.Ordinal) ||
                trimmed.IndexOf('|') >= 0 ||
                StaticBannerIndicators.Contains(clean) ||
                StaticFooterIndicators.Contains(clean))
            {
                continue;
            }

            if (!HasLeftFieldIcon(ts, input.GraphicShapes, photoSlot)) continue;
            if (IsStaticFooterOrContactValue("ADDRESS", trimmed) && ts.YMm >= input.PageHeightMm * 0.80) continue;

            ClassifyIconPairedValue(trimmed, ts, photoSlot, input.PageHeightMm, dynamicCandidates, out var key, out var placeholder, out var label, out var valType);
            if (string.IsNullOrEmpty(key)) continue;

            var item = CreatePromotedRealItem(ts, key, placeholder, label, valType, "inferred_icon_value");
            var lineCount = NormalizeLineBreaks(ts.Text).Split('\n').Count(l => !string.IsNullOrWhiteSpace(l));
            item.MultiLine = lineCount > 1;
            dynamicCandidates.Add(item);
            consumedValueIds.Add(ts.StaticId);
        }

        rawStaticTexts.RemoveAll(s => consumedValueIds.Contains(s.StaticId) && !consumedLabelIds.Contains(s.StaticId));
    }

    private static void ClassifyIconPairedValue(
        string trimmed,
        IdCardTextShapeInput ts,
        IdCardPhotoSlotPlan photoSlot,
        double pageHeightMm,
        List<IdCardFieldPlanItem> existingDynamic,
        out string key,
        out string placeholder,
        out string label,
        out string valueType)
    {
        var lines = NormalizeLineBreaks(trimmed).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (lines.Count > 0 && lines.All(IsPhoneMask))
        {
            key = "phone";
            placeholder = "@Phone";
            label = "Phone (Icon)";
            valueType = "phone";
            return;
        }
        if (IsDateMask(trimmed))
        {
            key = "dob";
            placeholder = "@DOB";
            label = "DOB (Icon)";
            valueType = "date";
            return;
        }
        if (Regex.IsMatch(trimmed, "^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\\.[A-Za-z]{2,}$"))
        {
            if (ts.YMm >= pageHeightMm * 0.84)
            {
                key = string.Empty; placeholder = string.Empty; label = string.Empty; valueType = string.Empty;
                return;
            }
            key = "email";
            placeholder = "@Email";
            label = "Email (Icon)";
            valueType = "email";
            return;
        }
        if (Regex.IsMatch(trimmed, "^(?:A|B|AB|O)\\s*[+-](?:ve)?$", RegexOptions.IgnoreCase))
        {
            key = "blood_group";
            placeholder = "@BloodGroup";
            label = "Blood Group (Icon)";
            valueType = "blood_group";
            return;
        }
        if (IsClassOrSectionValueText(trimmed, allowPlainSingleDigit: false))
        {
            key = "class_section";
            placeholder = "@Class";
            label = "Class (Icon)";
            valueType = "text";
            return;
        }

        var upper = trimmed.ToUpperInvariant();
        var looksAddress = lines.Count > 1 || trimmed.IndexOf(',') >= 0 ||
                           ContainsAny(upper, "PLOT", "FLAT", "ROAD", "STREET", "NAGAR", "COLONY", "VIHAR", "SECTOR", "DIST", "PIN", "STATE", "HOUSE", "WARD", "H.NO");
        if (looksAddress && ts.YMm < pageHeightMm * 0.88)
        {
            key = "address";
            placeholder = "@Address";
            label = "Address (Icon)";
            valueType = "address";
            return;
        }

        if (photoSlot.Found &&
            ts.YMm >= photoSlot.BottomMm - 2.0 &&
            ts.YMm <= photoSlot.BottomMm + 16.0 &&
            !existingDynamic.Any(d => string.Equals(d.Key, "name", StringComparison.OrdinalIgnoreCase)))
        {
            key = "name";
            placeholder = "@Name";
            label = "Name (Icon)";
            valueType = "text";
            return;
        }

        key = "custom_field";
        placeholder = "@CustomField";
        label = "Icon Field";
        valueType = "text";
    }

    private static void PromoteUnkeyedRealSampleValues(
        List<IdCardFieldPlanItem> dynamicCandidates,
        List<IdCardTextShapeInput> rawStaticTexts,
        IdCardPhotoSlotPlan photoSlot,
        IdCardPageAnalysisInput input,
        HashSet<int> consumedLabelIds,
        HashSet<int> consumedValueIds)
    {
        var allTexts = input.TextShapes;
        var maxBodyY = input.PageHeightMm * 0.84;

        // 1. Unkeyed Name (99% topmost centered field directly below photo, or centered hero line if no photo)
        if (!dynamicCandidates.Any(d => string.Equals(d.Key, "name", StringComparison.OrdinalIgnoreCase)))
        {
            var minNameY = photoSlot.Found ? photoSlot.BottomMm - 2.0 : input.PageHeightMm * 0.22;
            var maxNameY = photoSlot.Found ? photoSlot.BottomMm + 16.0 : input.PageHeightMm * 0.62;

            var realNameCandidate = rawStaticTexts
                .Where(ts => !consumedValueIds.Contains(ts.StaticId) && !consumedLabelIds.Contains(ts.StaticId))
                .Where(ts => ts.YMm >= minNameY && ts.YMm <= maxNameY && ts.YMm < maxBodyY)
                .Where(ts => photoSlot.Found || (ts.SizePt >= 9.0 && IsCenteredText(ts, input.PageWidthMm, photoSlot)))
                .Where(ts => !IsPurePunctuation(ts.Text) && !IsKnownFieldKey(ts.Text))
                .Where(ts => !StaticBannerIndicators.Contains(CleanLabelText(ts.Text)) && !StaticFooterIndicators.Contains(CleanLabelText(ts.Text)))
                .Where(ts => !IsUnkeyedClassOrSectionShape(ts, input.PageHeightMm, photoSlot))
                .Where(ts => !IsDateOrPhoneMask(ts.Text))
                .Where(ts => !HasSiblingAdjacentValue(ts, allTexts))
                .Where(ts => !HasLeftFieldIcon(ts, input.GraphicShapes, photoSlot))
                .Where(ts =>
                {
                    var trimmed = (ts.Text ?? string.Empty).Trim();
                    return trimmed.Length >= 2 && trimmed.Length <= 42 &&
                           trimmed.IndexOf('\n') < 0 && trimmed.IndexOf('\r') < 0 &&
                           !trimmed.EndsWith(":", StringComparison.Ordinal) &&
                           !InlineColonLineRegex.IsMatch(trimmed);
                })
                .OrderByDescending(ts => IsCenteredText(ts, input.PageWidthMm, photoSlot) ? 1 : 0)
                .ThenBy(ts => photoSlot.Found ? Math.Abs(ts.YMm - photoSlot.BottomMm) : ts.YMm)
                .ThenByDescending(ts => ts.SizePt)
                .FirstOrDefault();

            if (realNameCandidate != null)
            {
                dynamicCandidates.Add(CreatePromotedRealItem(
                    realNameCandidate, "name", "@Name", "Name", "text", "inferred_below_photo"));
                consumedValueIds.Add(realNameCandidate.StaticId);
            }
        }

        // 2. Unkeyed Designation directly below Name (or below Class when centered stack is Name -> Class -> Designation)
        if (!dynamicCandidates.Any(d => string.Equals(d.Key, "designation", StringComparison.OrdinalIgnoreCase)))
        {
            var nameField = dynamicCandidates.FirstOrDefault(d => string.Equals(d.Key, "name", StringComparison.OrdinalIgnoreCase));
            IdCardTextShapeInput? realDesigCandidate = null;

            if (nameField != null)
            {
                var nameBottom = nameField.YMm + nameField.HeightMm;
                var nameCenterX = nameField.XMm + nameField.WidthMm / 2.0;
                var classBelowName = dynamicCandidates.FirstOrDefault(d =>
                    string.Equals(d.Key, "class_section", StringComparison.OrdinalIgnoreCase) &&
                    d.YMm >= nameBottom - 1.0 &&
                    d.YMm - nameBottom <= 8.0);
                var anchorBottom = classBelowName != null
                    ? classBelowName.YMm + classBelowName.HeightMm
                    : nameBottom;

                realDesigCandidate = rawStaticTexts
                    .Where(ts => !consumedValueIds.Contains(ts.StaticId) && !consumedLabelIds.Contains(ts.StaticId))
                    .Where(ts => ts.YMm < maxBodyY)
                    .Where(ts =>
                        (ts.YMm - nameBottom >= -1.5 && ts.YMm - nameBottom <= 7.5) ||
                        (classBelowName != null && ts.YMm - anchorBottom >= -1.5 && ts.YMm - anchorBottom <= 7.5))
                    .Where(ts => IsCenteredText(ts, input.PageWidthMm, photoSlot) ||
                                 HorizontalOverlapMm(ts.XMm, ts.RightMm, nameField.XMm, nameField.XMm + nameField.WidthMm) > 0.5 ||
                                 Math.Abs(ts.CenterXMm - nameCenterX) <= 12.0)
                    .Where(ts => !IsPurePunctuation(ts.Text) && !IsKnownFieldKey(ts.Text))
                    .Where(ts =>
                    {
                        var clean = CleanLabelText(ts.Text);
                        var isSignatoryFooter = string.Equals(clean, "AUTHORIZED SIGNATORY", StringComparison.OrdinalIgnoreCase) ||
                                                string.Equals(clean, "AUTHORISED SIGNATORY", StringComparison.OrdinalIgnoreCase) ||
                                                string.Equals(clean, "ISSUING AUTHORITY", StringComparison.OrdinalIgnoreCase);
                        return !isSignatoryFooter &&
                               (!StaticFooterIndicators.Contains(clean) || ts.YMm < input.PageHeightMm * 0.72);
                    })
                    .Where(ts => !IsClassOrSectionValueText(ts.Text, allowPlainSingleDigit: false))
                    .Where(ts => !IsDateOrPhoneMask(ts.Text))
                    .Where(ts => !HasSiblingAdjacentValue(ts, allTexts))
                    .Where(ts => !HasLeftFieldIcon(ts, input.GraphicShapes, photoSlot))
                    .Where(ts =>
                    {
                        var trimmed = (ts.Text ?? string.Empty).Trim();
                        var clean = CleanLabelText(trimmed);
                        var isBannerOnly = StaticBannerIndicators.Contains(clean) && !string.Equals(clean, "STUDENT", StringComparison.OrdinalIgnoreCase) && !string.Equals(clean, "STAFF", StringComparison.OrdinalIgnoreCase);
                        return trimmed.Length >= 2 && trimmed.Length <= 40 &&
                               !isBannerOnly &&
                               trimmed.IndexOf('\n') < 0 && trimmed.IndexOf('\r') < 0 &&
                               !trimmed.EndsWith(":", StringComparison.Ordinal) &&
                               !InlineColonLineRegex.IsMatch(trimmed);
                    })
                    .OrderByDescending(ts => IsCenteredText(ts, input.PageWidthMm, photoSlot) ? 1 : 0)
                    .ThenBy(ts => Math.Abs(ts.YMm - anchorBottom))
                    .FirstOrDefault();
            }

            if (realDesigCandidate == null)
            {
                var minBodyY = photoSlot.Found ? Math.Max(photoSlot.YMm, input.PageHeightMm * 0.30) : input.PageHeightMm * 0.30;
                realDesigCandidate = rawStaticTexts
                    .Where(ts => !consumedValueIds.Contains(ts.StaticId) && !consumedLabelIds.Contains(ts.StaticId))
                    .Where(ts => ts.YMm >= minBodyY && ts.YMm < input.PageHeightMm * 0.78)
                    .Where(ts => StandaloneDesignationTitles.Contains(CleanLabelText(ts.Text)))
                    .Where(ts => !HasSiblingAdjacentValue(ts, allTexts))
                    .Where(ts => !HasLeftFieldIcon(ts, input.GraphicShapes, photoSlot))
                    .OrderByDescending(ts => IsCenteredText(ts, input.PageWidthMm, photoSlot) ? 1 : 0)
                    .ThenBy(ts => ts.YMm)
                    .FirstOrDefault();
            }

            if (realDesigCandidate != null)
            {
                dynamicCandidates.Add(CreatePromotedRealItem(
                    realDesigCandidate, "designation", "@Designation", "Designation", "text", "inferred_below_name"));
                consumedValueIds.Add(realDesigCandidate.StaticId);
            }
        }

        // 3. Unkeyed standalone phone/contact number lines in the card body (e.g. "98765 43210", "+91 9876543210")
        var minPhoneY = photoSlot.Found ? Math.Max(photoSlot.YMm, input.PageHeightMm * 0.30) : input.PageHeightMm * 0.30;
        var maxPhoneY = input.PageHeightMm * 0.90;
        foreach (var ts in rawStaticTexts.ToList())
        {
            if (consumedValueIds.Contains(ts.StaticId) || consumedLabelIds.Contains(ts.StaticId)) continue;
            if (ts.YMm < minPhoneY || ts.YMm >= maxPhoneY) continue;
            if (IsKnownFieldKey(ts.Text)) continue;

            var phoneLines = NormalizeLineBreaks(ts.Text).Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .ToList();
            if (phoneLines.Count > 0 && phoneLines.All(IsPhoneMask) && ts.Text.IndexOf('|') < 0)
            {
                var phoneItem = CreatePromotedRealItem(
                    ts, "mobile", "@Mobile", "Phone / Contact", "phone", "inferred_phone_mask");
                phoneItem.MultiLine = phoneLines.Count > 1;
                dynamicCandidates.Add(phoneItem);
                consumedValueIds.Add(ts.StaticId);
            }
        }

        rawStaticTexts.RemoveAll(s => consumedValueIds.Contains(s.StaticId) && !consumedLabelIds.Contains(s.StaticId));
    }

    private static IdCardFieldPlanItem CreatePromotedRealItem(
        IdCardTextShapeInput ts,
        string key,
        string placeholder,
        string label,
        string valueType,
        string pairingMode)
    {
        return new IdCardFieldPlanItem
        {
            PageIndex = ts.PageIndex,
            ShapeStaticId = ts.StaticId,
            ShapeName = ts.Name,
            Role = IdCardItemRole.DynamicValue,
            Key = key,
            Placeholder = placeholder,
            Label = label,
            ValueType = valueType,
            PairingMode = pairingMode,
            OriginalText = ts.Text,
            SampleValue = (ts.Text ?? string.Empty).Trim(),
            XMm = ts.XMm,
            YMm = ts.YMm,
            WidthMm = ts.WidthMm,
            HeightMm = ts.HeightMm,
            Alignment = ts.Alignment,
            Font = ts.Font,
            SizePt = ts.SizePt,
            Bold = ts.Bold,
            Italic = ts.Italic,
            ColorHex = ts.ColorHex,
            OutlineWidthMm = ts.OutlineWidthMm,
            OutlineColorHex = ts.OutlineColorHex,
            OutlineBehindFill = ts.OutlineBehindFill,
            OutlineScaleWithObject = ts.OutlineScaleWithObject
        };
    }

    private static void EnforceStrictFieldUniqueness(List<IdCardFieldPlanItem> dynamicFields, HashSet<int> consumedLabelIds)
    {
        var seenShapeIds = new HashSet<int>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = dynamicFields.Count - 1; i >= 0; i--)
        {
            var f = dynamicFields[i];
            if (!f.IsInlineKeyValuePart && consumedLabelIds.Contains(f.ShapeStaticId))
            {
                dynamicFields.RemoveAt(i);
                continue;
            }

            if (!f.IsInlineKeyValuePart && !seenShapeIds.Add(f.ShapeStaticId))
            {
                dynamicFields.RemoveAt(i);
                continue;
            }
        }

        // Guarantee one canonical key only for singleton fields while keeping distinct or secondary phone/contact/custom fields
        var kept = new List<IdCardFieldPlanItem>(dynamicFields.Count);
        foreach (var f in dynamicFields)
        {
            var isMultiAllowed = string.Equals(f.ValueType, "phone", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(f.Key, "custom_field", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(f.Key, "field", StringComparison.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(f.Key) || isMultiAllowed || seenKeys.Add(f.Key))
            {
                kept.Add(f);
            }
        }
        dynamicFields.Clear();
        dynamicFields.AddRange(kept);
    }

    private static void AssignUniquePlaceholders(List<IdCardFieldPlanItem> dynamicFields)
    {
        var usedKeys = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in dynamicFields)
        {
            var baseKey = string.IsNullOrWhiteSpace(f.Key) ? "field" : f.Key;
            var baseTag = string.IsNullOrWhiteSpace(f.Placeholder) ? "@Field" : FormatTagToken(f.Placeholder);

            if (!usedKeys.TryGetValue(baseKey, out var count))
            {
                usedKeys[baseKey] = 1;
                f.Key = baseKey;
                f.Placeholder = baseTag;
            }
            else
            {
                count++;
                usedKeys[baseKey] = count;
                f.Key = $"{baseKey}_{count}";
                f.Placeholder = baseTag + count;
            }
        }
    }

    private static void EvaluateIsIdCardDesign(IdCardPageAnalysisInput input, IdCardTemplatePlan plan)
    {
        var score = 0;
        var w = input.PageWidthMm;
        var h = input.PageHeightMm;
        var longSide = Math.Max(w, h);
        var shortSide = Math.Min(w, h);

        if (shortSide >= 45.0 && shortSide <= 78.0 && longSide >= 72.0 && longSide <= 120.0)
        {
            score += 40;
            plan.DetectionReasons.Add($"{(plan.Orientation == "portrait" ? "Portrait" : "Landscape")} ID card dimensions ({w:0.#} × {h:0.#} mm)");
        }

        if (plan.PhotoSlot.Found)
        {
            score += 25;
            plan.DetectionReasons.Add($"Photo frame detected ({plan.PhotoSlot.ShapeType})");
        }

        if (plan.DynamicFields.Count > 0)
        {
            score += Math.Min(30, plan.DynamicFields.Count * 8);
            plan.DetectionReasons.Add($"{plan.DynamicFields.Count} dynamic field(s) mapped");
        }

        var keywordHits = input.TextShapes.Count(ts =>
            StaticCardKeywords.Any(kw => (ts.Text ?? string.Empty).IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0));
        if (keywordHits > 0)
        {
            score += Math.Min(20, keywordHits * 6);
        }

        plan.DetectionConfidence = Math.Min(100, score);
        plan.IsIdCardDetected = score >= 45;
    }

    private static bool IsPlaceholderValueText(string rawText)
    {
        var lines = rawText.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToList();

        if (lines.Count == 0) return false;

        // Every non-empty line must look like placeholder filler (e.g. XXXXX, XX-XX-XXXX, _____, <<Tag>>)
        return lines.All(l => FillerMaskRegex.IsMatch(l));
    }

    private static bool IsDefinitelyKeyLabel(IdCardTextShapeInput ts, List<IdCardTextShapeInput> allTexts, double pageHeightMm)
    {
        var raw = (ts.Text ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(raw)) return false;

        // Pure trailing-colon label like "NAME :", "DOB :", "ADDRESS :" is always a key, never a value
        if (raw.EndsWith(":", StringComparison.Ordinal) && raw.IndexOf(':') == raw.Length - 1)
        {
            return true;
        }

        var clean = CleanLabelText(raw);
        if (StaticBannerIndicators.Contains(clean) || StaticFooterIndicators.Contains(clean))
        {
            return true;
        }

        if (!KnownKeyLabels.Contains(clean))
        {
            return false;
        }

        // If standalone role keyword ("DESIGNATION", "POST", "ROLE"), only lock it as a key if an unpaired non-key shape sits to its right or directly below with no closer key label
        if (StandaloneDynamicKeywords.Contains(clean) &&
            ts.YMm >= pageHeightMm * 0.25 && ts.YMm <= pageHeightMm * 0.85)
        {
            var hasAdjacentValue = allTexts.Any(other =>
                other.StaticId != ts.StaticId &&
                !IsKnownFieldKey(other.Text) &&
                !IsPurePunctuation(other.Text) &&
                !StaticFooterIndicators.Contains(CleanLabelText(other.Text)) &&
                !StaticBannerIndicators.Contains(CleanLabelText(other.Text)) &&
                ((other.XMm >= ts.RightMm - 2.0 && other.XMm - ts.RightMm <= 24.0 &&
                  (Math.Abs(other.CenterYMm - ts.CenterYMm) <= Math.Max(ts.HeightMm, 4.0) * 0.85 || Math.Abs(other.YMm - ts.YMm) <= 3.5)) ||
                 (other.YMm - ts.BottomMm >= -1.8 && other.YMm - ts.BottomMm <= 6.5 &&
                  (HorizontalOverlapMm(ts.XMm, ts.RightMm, other.XMm, other.RightMm) > 0.5 || Math.Abs(ts.XMm - other.XMm) <= 6.0) &&
                  !HasHorizontalLeftKeyLabel(other, allTexts) &&
                  !HasCloserVerticalKeyLabel(ts, other, allTexts))));
            return hasAdjacentValue;
        }

        return true;
    }

    private static bool HasHorizontalLeftKeyLabel(IdCardTextShapeInput val, List<IdCardTextShapeInput> allTexts)
        => allTexts.Any(lbl =>
            lbl.StaticId != val.StaticId &&
            !IsPurePunctuation(lbl.Text) &&
            lbl.CenterXMm < val.XMm &&
            lbl.RightMm <= val.XMm + 8.0 &&
            (Math.Abs(lbl.CenterYMm - val.CenterYMm) <= Math.Max(lbl.HeightMm, 4.0) * 0.85 || Math.Abs(lbl.YMm - val.YMm) <= 3.5));

    private static bool HasCloserVerticalKeyLabel(IdCardTextShapeInput currentKey, IdCardTextShapeInput val, List<IdCardTextShapeInput> allTexts)
    {
        var currentGap = Math.Abs(val.YMm - currentKey.BottomMm);
        return allTexts.Any(otherLbl =>
            otherLbl.StaticId != currentKey.StaticId &&
            otherLbl.StaticId != val.StaticId &&
            IsKnownFieldKey(otherLbl.Text) &&
            val.YMm - otherLbl.BottomMm >= -1.8 &&
            Math.Abs(val.YMm - otherLbl.BottomMm) < currentGap &&
            (HorizontalOverlapMm(otherLbl.XMm, otherLbl.RightMm, val.XMm, val.RightMm) > 0.5 || Math.Abs(otherLbl.XMm - val.XMm) <= 6.0));
    }

    private static bool IsKnownFieldKey(string? text)
    {
        var raw = (text ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(raw)) return false;
        if (raw.EndsWith(":", StringComparison.Ordinal) && raw.IndexOf(':') == raw.Length - 1) return true;
        var clean = CleanLabelText(raw);
        return KnownKeyLabels.Contains(clean);
    }

    private static bool IsStandaloneDynamicRoleKeyword(IdCardTextShapeInput ts, List<IdCardTextShapeInput> allTexts, double pageHeightMm)
    {
        var clean = CleanLabelText(ts.Text);
        if (!StandaloneDynamicKeywords.Contains(clean)) return false;
        if (IsDefinitelyKeyLabel(ts, allTexts, pageHeightMm)) return false;

        // Ensure top header keywords ("STAFF") aren't hijacked unless listed in StandaloneDynamicKeywords
        return ts.YMm >= pageHeightMm * 0.25 && ts.YMm <= pageHeightMm * 0.85;
    }

    private static bool IsDateMask(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var t = value!.Trim();
        return Regex.IsMatch(t, "^(?:[Xx]{2}[-/][Xx]{2}[-/][Xx]{2,4}|[Dd]{2}[-/][Mm]{2}[-/][Yy]{2,4}|(?:0?[1-9]|[12][0-9]|3[01])[-/.](?:0?[1-9]|1[0-2])[-/.](?:19|20)?\\d{2})$");
    }

    private static bool IsPhoneMask(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var t = value!.Trim();
        if (IsDateMask(t)) return false;

        if (Regex.IsMatch(t, "^(?:\\+?91[\\s-]?)?[Xx0-9]{2,}(?:[\\s-/]+[Xx0-9]{2,})+$") &&
            Regex.Matches(t, "[0-9Xx]").Count >= 10)
        {
            return true;
        }

        return Regex.IsMatch(t, "^(?:\\+?91[\\s-]?)?(?:[0-9]{10,12}|[Xx]{3,}-[Xx]{3,}-[Xx]{4})$");
    }

    private static string NormalizeLineBreaks(string? raw)
        => (raw ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n").Replace('\u000b', '\n').Replace('\u0003', '\n');

    private static bool TryMatchInlineKeyValueLine(string lineText, out string labelPart, out string rhsPart)
    {
        var colonMatch = InlineColonLineRegex.Match(lineText);
        if (colonMatch.Success)
        {
            labelPart = colonMatch.Groups[1].Value.Trim();
            rhsPart = colonMatch.Groups[2].Value.Trim();
            // Reject percentages like "90% off"; accept KrutiDev/Abbasi " % " key:value separators (e.g. "uxj % vgenkckn")
            if (lineText.IndexOf('%') < 0 ||
                (!double.TryParse(labelPart, NumberStyles.Any, CultureInfo.InvariantCulture, out _) &&
                 (lineText.IndexOf(" % ", StringComparison.Ordinal) >= 0 ||
                  (labelPart.Length > 0 && !char.IsDigit(labelPart[labelPart.Length - 1])))))
            {
                return true;
            }
        }

        var dashMatch = InlineDashLineRegex.Match(lineText);
        if (dashMatch.Success && IsKnownFieldKey(CleanLabelText(dashMatch.Groups[1].Value)))
        {
            labelPart = dashMatch.Groups[1].Value.Trim();
            rhsPart = dashMatch.Groups[2].Value.Trim();
            return true;
        }

        labelPart = string.Empty;
        rhsPart = string.Empty;
        return false;
    }

    private static bool IsClassOrSectionValueText(string? value, bool allowPlainSingleDigit)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var t = value!.Trim();
        if (t.Length > 24 || t.IndexOf('\n') >= 0 || t.IndexOf('\r') >= 0) return false;
        if (ClassSectionValueRegex.IsMatch(t)) return true;
        return allowPlainSingleDigit
            ? Regex.IsMatch(t, "^(?:1[0-2]|[1-9])$")
            : PlainTwoDigitClassRegex.IsMatch(t);
    }

    private static bool IsUnkeyedClassOrSectionShape(IdCardTextShapeInput ts, double pageHeightMm, IdCardPhotoSlotPlan photoSlot)
    {
        var minBodyY = photoSlot.Found
            ? Math.Max(photoSlot.YMm, pageHeightMm * 0.28)
            : pageHeightMm * 0.30;
        if (ts.YMm < minBodyY || ts.YMm >= pageHeightMm * 0.85) return false;
        if (IsKnownFieldKey(ts.Text)) return false;
        return IsClassOrSectionValueText(ts.Text, allowPlainSingleDigit: false);
    }

    private static bool HasSiblingAdjacentValue(IdCardTextShapeInput candidate, List<IdCardTextShapeInput> allTexts)
    {
        return allTexts.Any(other =>
            other.StaticId != candidate.StaticId &&
            !IsPurePunctuation(other.Text) &&
            !IsKnownFieldKey(other.Text) &&
            !StaticFooterIndicators.Contains(CleanLabelText(other.Text)) &&
            !StaticBannerIndicators.Contains(CleanLabelText(other.Text)) &&
            ((other.XMm >= candidate.RightMm - 2.0 && other.XMm - candidate.RightMm <= 24.0 &&
              (Math.Abs(other.CenterYMm - candidate.CenterYMm) <= Math.Max(candidate.HeightMm, 4.0) * 0.85 || Math.Abs(other.YMm - candidate.YMm) <= 3.5)) ||
             (other.YMm - candidate.BottomMm >= -1.8 && other.YMm - candidate.BottomMm <= 6.5 &&
              (HorizontalOverlapMm(candidate.XMm, candidate.RightMm, other.XMm, other.RightMm) > 0.5 || Math.Abs(candidate.XMm - other.XMm) <= 6.0) &&
              IsPlaceholderValueText(other.Text))));
    }

    private static bool IsStaticFooterOrContactValue(string labelPart, string rhs)
    {
        var cleanLabel = CleanLabelText(labelPart);
        if (string.Equals(cleanLabel, "EMAIL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(cleanLabel, "E-MAIL", StringComparison.OrdinalIgnoreCase))
        {
            // School/institute real email stays static unless filled with XXX or @Tag
            return !Regex.IsMatch(rhs.Trim(), "^(?:[@#][A-Za-z]|[Xx]{3,})");
        }
        return rhs.IndexOf('|') >= 0 || Regex.IsMatch(rhs, "\\b\\d{6}\\b");
    }

    private static bool IsDateOrPhoneMask(string? value)
        => IsDateMask(value) || IsPhoneMask(value);

    public static bool HasLeftFieldIcon(
        IdCardTextShapeInput textShape,
        List<IdCardGraphicShapeInput> graphicShapes,
        IdCardPhotoSlotPlan? photoSlot)
    {
        if (textShape == null || graphicShapes == null || graphicShapes.Count == 0) return false;

        var sampleIds = photoSlot?.SampleContentShapeIds;
        var photoId = photoSlot != null && photoSlot.Found ? photoSlot.ShapeStaticId : 0;

        foreach (var g in graphicShapes)
        {
            if (g.StaticId != 0 && (g.StaticId == photoId || (sampleIds != null && sampleIds.Contains(g.StaticId))))
            {
                continue;
            }
            if (g.WidthMm < 1.2 || g.WidthMm > 9.5 || g.HeightMm < 1.2 || g.HeightMm > 9.5)
            {
                continue;
            }
            var maxDim = Math.Max(g.WidthMm, g.HeightMm);
            var minDim = Math.Max(0.2, Math.Min(g.WidthMm, g.HeightMm));
            if (maxDim / minDim > 2.4)
            {
                continue;
            }

            if (g.CenterXMm >= textShape.XMm) continue;
            var gapMm = textShape.XMm - g.RightMm;
            if (gapMm < -1.5 || gapMm > 9.0) continue;

            var alignedCenter = Math.Abs(g.CenterYMm - textShape.CenterYMm) <= Math.Max(Math.Max(textShape.HeightMm, g.HeightMm), 4.0) * 0.85;
            var alignedFirstLine = g.YMm >= textShape.YMm - 2.0 && g.BottomMm <= textShape.YMm + Math.Min(textShape.HeightMm, 8.0) + 2.0;
            if (alignedCenter || alignedFirstLine)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsCenteredText(
        IdCardTextShapeInput textShape,
        double pageWidthMm,
        IdCardPhotoSlotPlan? photoSlot)
    {
        if (textShape == null) return false;
        if (string.Equals(textShape.Alignment, "center", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        var cardMid = pageWidthMm / 2.0;
        if (Math.Abs(textShape.CenterXMm - cardMid) <= pageWidthMm * 0.14)
        {
            return true;
        }
        if (photoSlot != null && photoSlot.Found)
        {
            var photoMid = photoSlot.XMm + photoSlot.WidthMm / 2.0;
            return Math.Abs(textShape.CenterXMm - photoMid) <= Math.Max(6.0, photoSlot.WidthMm * 0.35);
        }
        return false;
    }

    private static bool IsCenterInside(IdCardGraphicShapeInput inner, IdCardGraphicShapeInput outer)
        => inner.CenterXMm >= outer.XMm &&
           inner.CenterXMm <= outer.RightMm &&
           inner.CenterYMm >= outer.YMm &&
           inner.CenterYMm <= outer.BottomMm;

    private static double HorizontalOverlapMm(double aStart, double aEnd, double bStart, double bEnd)
        => Math.Max(0, Math.Min(aEnd, bEnd) - Math.Max(aStart, bStart));

    private static bool IsPurePunctuation(string? text)
    {
        var t = (text ?? string.Empty).Trim();
        return t == ":" || t == "-" || t == "|" || t == "/";
    }

    private static string CleanLabelText(string? raw)
        => Regex.Replace((raw ?? string.Empty).Replace("\r", " ").Replace("\n", " "), "[\\s:]+$", string.Empty).Trim();

    private static bool ContainsAny(string haystack, params string[] needles)
        => needles.Any(n => haystack.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0);

    private static bool ContainsWord(string haystack, params string[] words)
        => words.Any(w => Regex.IsMatch(haystack, $"\\b{Regex.Escape(w)}\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

    private static string SingleLine(string? text)
        => (text ?? string.Empty).Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Trim();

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
}
