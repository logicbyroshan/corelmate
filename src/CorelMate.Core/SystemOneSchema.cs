using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CorelMate.Core;

public sealed class SystemOneConfig
{
    public const string DefaultEndpointUrl = "http://localhost:8000/v1/systemone";
    public const string DefaultModel = "kev-0.8b";

    public string EndpointUrl { get; set; } = DefaultEndpointUrl;
    public string ModelName { get; set; } = DefaultModel;
    public string ApiKey { get; set; } = string.Empty;
}

public sealed class SystemOneDecisionEntry
{
    public string QuestionId { get; set; } = string.Empty;
    public string SelectedOption { get; set; } = string.Empty;
    public double Probability { get; set; } = 1.0;
}

public sealed class SystemOneApplyResult
{
    public bool Success { get; set; }
    public int HttpStatusCode { get; set; }
    public int UpdatedItemsCount { get; set; }
    public string ModelUsed { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public static class EndpointSecurityHelper
{
    public static bool TryValidateEndpointUrl(string? rawUrl, bool hasApiKey, out Uri? normalizedUri, out string error)
    {
        normalizedUri = null;
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            error = "Enter an API endpoint URL.";
            return false;
        }

        var trimmed = rawUrl!.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) || string.IsNullOrWhiteSpace(uri.Host))
        {
            error = "Endpoint URL is not valid.";
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            error = "Endpoint URL must use http:// or https://.";
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            error = "Credentials inside the endpoint URL are not allowed. Use the Key field instead.";
            return false;
        }

        if (hasApiKey &&
            !uri.IsLoopback &&
            string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            error = "Sending an API key to a non-local server requires https://.";
            return false;
        }

        normalizedUri = uri;
        error = string.Empty;
        return true;
    }

    public static string SanitizeErrorSnippet(string? text, int maxLength = 240)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var single = Regex.Replace(text!.Trim(), "\\s+", " ");
        return single.Length <= maxLength ? single : single.Substring(0, maxLength - 1) + "…";
    }
}

/// <summary>
/// Pure builder and response parser for the /v1/systemone Decision Model API standard
/// (compatible with Kev-0.8B/27B, H2O-Lightning-4B, Jev, and pplx-decider).
/// </summary>
public static class SystemOneSchema
{
    private static readonly Regex QuestionBlockRegex = new Regex(
        "\"((?:is_id_card|photo_frame_id|role_\\d+|tag_\\d+))\"\\s*:\\s*(\\{(?:[^{}]|\\{[^{}]*\\})*\\}|true|false|\"[^\"]*\")",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex StringAnswerFieldRegex = new Regex(
        "\"(?:choice|answer|decision|prediction|value|label)\"\\s*:\\s*(true|false|\"((?:\\\\.|[^\"\\\\])*)\")",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex ProbabilityFieldRegex = new Regex(
        "\"(?:probability|confidence|score)\"\\s*:\\s*([0-9]+(?:\\.[0-9]+)?)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex NoulNumericRegex = new Regex(
        "\"noul\"\\s*:\\s*([0-9]+(?:\\.[0-9]+)?)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex NumericEntryRegex = new Regex(
        "\"([^\"]+)\"\\s*:\\s*([0-9]+(?:\\.[0-9]+)?)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string BuildRequestJson(
        IdCardPageAnalysisInput input,
        IdCardTemplatePlan currentPlan,
        string modelName)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));
        if (currentPlan == null) throw new ArgumentNullException(nameof(currentPlan));

        var resolvedModel = string.IsNullOrWhiteSpace(modelName) ? SystemOneConfig.DefaultModel : modelName.Trim();
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.Append("  \"model\": \"").Append(EscapeJson(resolvedModel)).AppendLine("\",");

        // 1. State object containing full CorelDRAW geometry + preliminary rule tags
        sb.AppendLine("  \"state\": {");
        sb.AppendLine("    \"card\": {");
        sb.Append("      \"widthMm\": ").Append(input.PageWidthMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("      \"heightMm\": ").Append(input.PageHeightMm.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(",");
        sb.Append("      \"orientation\": \"").Append(input.PageWidthMm >= input.PageHeightMm ? "landscape" : "portrait").AppendLine("\"");
        sb.AppendLine("    },");

        var candidateGraphics = input.GraphicShapes
            .Where(g => g.ShapeType != "group" && g.WidthMm >= 8.0 && g.HeightMm >= 8.0 &&
                        !(g.WidthMm >= input.PageWidthMm * 0.72 && g.HeightMm >= input.PageHeightMm * 0.72))
            .Take(16)
            .ToList();

        sb.AppendLine("    \"graphics\": [");
        for (var i = 0; i < candidateGraphics.Count; i++)
        {
            var g = candidateGraphics[i];
            sb.Append("      { \"id\": ").Append(g.StaticId.ToString(CultureInfo.InvariantCulture))
              .Append(", \"type\": \"").Append(EscapeJson(g.ShapeType))
              .Append("\", \"x\": ").Append(g.XMm.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"y\": ").Append(g.YMm.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"w\": ").Append(g.WidthMm.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"h\": ").Append(g.HeightMm.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"outline\": ").Append(g.HasOutline ? "true" : "false")
              .Append(", \"powerClip\": ").Append(g.HasPowerClip ? "true" : "false")
              .Append(" }");
            sb.AppendLine(i < candidateGraphics.Count - 1 ? "," : string.Empty);
        }
        sb.AppendLine("    ],");

        var textItems = input.TextShapes.Take(40).ToList();
        var itemLookup = currentPlan.AllItems
            .Where(x => x.ShapeStaticId > 0 && !x.IsInlineKeyValuePart)
            .GroupBy(x => x.ShapeStaticId)
            .ToDictionary(g => g.Key, g => g.First());

        sb.AppendLine("    \"texts\": [");
        for (var i = 0; i < textItems.Count; i++)
        {
            var t = textItems[i];
            itemLookup.TryGetValue(t.StaticId, out var ruleItem);
            var singleText = SingleLine(t.Text);
            var belowPhoto = currentPlan.PhotoSlot.Found &&
                             t.YMm >= currentPlan.PhotoSlot.YMm + currentPlan.PhotoSlot.HeightMm - 2.0 &&
                             t.YMm <= currentPlan.PhotoSlot.YMm + currentPlan.PhotoSlot.HeightMm + 16.0;
            var hasLeftIcon = IdCardTemplateAnalyzer.HasLeftFieldIcon(t, input.GraphicShapes, currentPlan.PhotoSlot);
            var isCentered = IdCardTemplateAnalyzer.IsCenteredText(t, input.PageWidthMm, currentPlan.PhotoSlot);
            sb.Append("      { \"id\": ").Append(t.StaticId.ToString(CultureInfo.InvariantCulture))
              .Append(", \"x\": ").Append(t.XMm.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"y\": ").Append(t.YMm.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"w\": ").Append(t.WidthMm.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"h\": ").Append(t.HeightMm.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"pt\": ").Append(t.SizePt.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(", \"hasColon\": ").Append(singleText.Contains(":") ? "true" : "false")
              .Append(", \"hasLeftIcon\": ").Append(hasLeftIcon ? "true" : "false")
              .Append(", \"centered\": ").Append(isCentered ? "true" : "false")
              .Append(", \"belowPhoto\": ").Append(belowPhoto ? "true" : "false")
              .Append(", \"prelimRole\": \"").Append(EscapeJson(ruleItem?.Role.ToString() ?? "Unknown")).Append('"')
              .Append(", \"prelimTag\": \"").Append(EscapeJson(ruleItem?.Placeholder ?? string.Empty)).Append('"')
              .Append(", \"text\": \"").Append(EscapeJson(singleText))
              .Append("\" }");
            sb.AppendLine(i < textItems.Count - 1 ? "," : string.Empty);
        }
        sb.AppendLine("    ]");
        sb.AppendLine("  },");

        // 2. Typed SystemOne decision questions (single forward pass)
        sb.AppendLine("  \"questions\": {");

        var questionChunks = new List<string>();
        questionChunks.Add(
            "    \"is_id_card\": {\n" +
            "      \"type\": \"noul\",\n" +
            "      \"instructions\": \"Does state represent an ID card or badge layout meant for person records?\",\n" +
            "      \"criteria\": { \"true\": \"Yes, this is an ID card design\", \"false\": \"No, this is another type of document\" }\n" +
            "    }");

        if (candidateGraphics.Count > 0)
        {
            var criteriaSb = new StringBuilder();
            for (var i = 0; i < Math.Min(8, candidateGraphics.Count); i++)
            {
                var g = candidateGraphics[i];
                criteriaSb.Append("        \"id_").Append(g.StaticId.ToString(CultureInfo.InvariantCulture))
                          .Append("\": \"").Append(EscapeJson(g.ShapeType))
                          .Append(" at (").Append(g.XMm.ToString("0.#", CultureInfo.InvariantCulture)).Append(',')
                          .Append(g.YMm.ToString("0.#", CultureInfo.InvariantCulture)).Append(") ")
                          .Append(g.WidthMm.ToString("0.#", CultureInfo.InvariantCulture)).Append('x')
                          .Append(g.HeightMm.ToString("0.#", CultureInfo.InvariantCulture)).Append("mm")
                          .Append(g.HasPowerClip ? " PowerClip" : string.Empty)
                          .AppendLine("\",");
            }
            criteriaSb.Append("        \"none\": \"No person photo frame present\"");

            questionChunks.Add(
                "    \"photo_frame_id\": {\n" +
                "      \"type\": \"choice\",\n" +
                "      \"instructions\": \"Which graphic shape is the cardholder person photo frame (ignore school logos, ribbon banners, signatures, and full page backgrounds)?\",\n" +
                "      \"criteria\": {\n" +
                criteriaSb + "\n" +
                "      }\n" +
                "    }");
        }

        // Only evaluate whole-shape text objects for role + semantic placeholder classification
        foreach (var t in textItems)
        {
            var idStr = t.StaticId.ToString(CultureInfo.InvariantCulture);
            var preview = EscapeJson(SingleLine(t.Text));
            questionChunks.Add(
                $"    \"role_{idStr}\": {{\n" +
                $"      \"type\": \"choice\",\n" +
                $"      \"instructions\": \"Classify text shape id={idStr} ('{preview}' at y={t.YMm:0.#}mm, {t.SizePt:0.#}pt) on this ID card. 5 layout types: (1) key top + value bottom, (2) key left + value right, (3) small icon on left (hasLeftIcon=true) + value text on right, (4) centered no-key stack (centered=true: top is Name, then Class/Section, then Designation), (5) inline key:value.\",\n" +
                "      \"criteria\": {\n" +
                "        \"dynamic_value\": \"Placeholder mask (XXXX), standalone unkeyed field (Name, Designation, Teacher, Student, Phone/Mobile number, Class XII/X/10th/XII - A), or sample value paired with a label (Name, Ft's/Father/Mother/Guardian/Parents Name, DOB, Blood Grp, Mobile/Phone/Contact No, Class, Address)\",\n" +
                "        \"static_label\": \"Fixed field caption label kept in template (e.g. DATE OF BIRTH, FATHER/HUS., FT'S NAME, GUARDIAN NAME, PARENTS NAME, CLASS, SEC, BLOOD GR., MOBILE/PHONE/CONTACT NO, ADDRESS:)\",\n" +
                "        \"static_header_or_footer\": \"Institution name, school/hospital address/email footer, STAFF/ID CARD banner ribbon, or bottom AUTHORIZED SIGNATORY kept fixed across all cards\"\n" +
                "      }\n" +
                "    }");

            questionChunks.Add(
                $"    \"tag_{idStr}\": {{\n" +
                $"      \"type\": \"choice\",\n" +
                $"      \"instructions\": \"If text shape id={idStr} ('{preview}') is dynamic cardholder data, which canonical placeholder tag should print/export use?\",\n" +
                "      \"criteria\": {\n" +
                "        \"name\": \"Person full name (Student, Employee, Candidate or Staff name)\",\n" +
                "        \"designation\": \"Role, post, or job title (e.g. Teacher, Principal, Manager, Clerk, Student)\",\n" +
                "        \"dob\": \"Date of birth\",\n" +
                "        \"doj\": \"Date of joining\",\n" +
                "        \"father_husband_name\": \"Father name, Ft's name, F's name, S/O, D/O, or Husband name\",\n" +
                "        \"mother_name\": \"Mother name\",\n" +
                "        \"guardian_name\": \"Guardian name\",\n" +
                "        \"parents_name\": \"Parents name\",\n" +
                "        \"blood_group\": \"Blood group\",\n" +
                "        \"mobile\": \"Cardholder mobile number\",\n" +
                "        \"phone\": \"Cardholder phone or telephone number\",\n" +
                "        \"contact\": \"Cardholder contact number\",\n" +
                "        \"emergency_contact\": \"Emergency, alternate or parent contact number\",\n" +
                "        \"roll_no\": \"Roll number\",\n" +
                "        \"admission_no\": \"Admission number\",\n" +
                "        \"id_number\": \"Employee/Student/Reg/ID number\",\n" +
                "        \"class_section\": \"Class, Grade, Standard or Section (e.g. XII, X, 10, 10th, XII - A, X - B, LKG, UKG)\",\n" +
                "        \"department\": \"Department/Branch/Stream\",\n" +
                "        \"address\": \"Cardholder residential address\",\n" +
                "        \"email\": \"Cardholder email address\",\n" +
                "        \"valid_upto\": \"Validity or expiry date\",\n" +
                "        \"other\": \"Not dynamic or other custom field\"\n" +
                "      }\n" +
                "    }");
        }

        sb.AppendLine(string.Join(",\n", questionChunks));
        sb.AppendLine("  }");
        sb.Append("}");
        return sb.ToString();
    }

    public static Dictionary<string, SystemOneDecisionEntry> ParseResponseDecisions(string responseJson)
    {
        var map = new Dictionary<string, SystemOneDecisionEntry>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(responseJson)) return map;

        foreach (Match m in QuestionBlockRegex.Matches(responseJson))
        {
            var qId = m.Groups[1].Value;
            var rawVal = m.Groups[2].Value.Trim();

            var entry = new SystemOneDecisionEntry { QuestionId = qId };

            if (rawVal == "true" || rawVal == "false")
            {
                entry.SelectedOption = rawVal;
                entry.Probability = 1.0;
                map[qId] = entry;
                continue;
            }

            if (rawVal.StartsWith("\"", StringComparison.Ordinal) && rawVal.EndsWith("\"", StringComparison.Ordinal))
            {
                entry.SelectedOption = rawVal.Substring(1, rawVal.Length - 2);
                entry.Probability = 1.0;
                map[qId] = entry;
                continue;
            }

            var noulNumMatch = NoulNumericRegex.Match(rawVal);
            if (noulNumMatch.Success &&
                double.TryParse(noulNumMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pTrue))
            {
                entry.SelectedOption = pTrue >= 0.5 ? "true" : "false";
                entry.Probability = pTrue >= 0.5 ? pTrue : 1.0 - pTrue;
                map[qId] = entry;
                continue;
            }

            var ansMatch = StringAnswerFieldRegex.Match(rawVal);
            if (ansMatch.Success)
            {
                entry.SelectedOption = ansMatch.Groups[2].Success
                    ? ansMatch.Groups[2].Value
                    : ansMatch.Groups[1].Value;
            }

            // Prefer the winning option's explicit probability in "probabilities": { ... } if present
            double? winnerProb = null;
            if (!string.IsNullOrEmpty(entry.SelectedOption))
            {
                var optProbMatch = Regex.Match(
                    rawVal,
                    $"\"{Regex.Escape(entry.SelectedOption)}\"\\s*:\\s*([0-9]+(?:\\.[0-9]+)?)",
                    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
                if (optProbMatch.Success &&
                    double.TryParse(optProbMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var opVal) &&
                    opVal <= 1.0001)
                {
                    winnerProb = opVal;
                }
            }

            var probMatch = ProbabilityFieldRegex.Match(rawVal);
            if (winnerProb.HasValue)
            {
                entry.Probability = winnerProb.Value;
            }
            else if (probMatch.Success &&
                double.TryParse(probMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedProb))
            {
                entry.Probability = parsedProb;
            }

            if (string.IsNullOrEmpty(entry.SelectedOption))
            {
                // Pick highest-probability option from probability dictionary block if returned without explicit 'choice'
                var bestScore = -1.0;
                var bestOpt = string.Empty;
                foreach (Match numMatch in NumericEntryRegex.Matches(rawVal))
                {
                    var optName = numMatch.Groups[1].Value;
                    if (optName.Equals("probability", StringComparison.OrdinalIgnoreCase) ||
                        optName.Equals("confidence", StringComparison.OrdinalIgnoreCase) ||
                        optName.Equals("score", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (double.TryParse(numMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var score) &&
                        score > bestScore && score <= 1.0001)
                    {
                        bestScore = score;
                        bestOpt = optName;
                    }
                }

                if (!string.IsNullOrEmpty(bestOpt))
                {
                    entry.SelectedOption = bestOpt;
                    entry.Probability = Math.Max(0.0, Math.Min(1.0, bestScore));
                }
            }

            if (!string.IsNullOrEmpty(entry.SelectedOption))
            {
                map[qId] = entry;
            }
        }

        return map;
    }

    public static int ApplyDecisionsToPlan(
        IdCardPageAnalysisInput input,
        IdCardTemplatePlan plan,
        Dictionary<string, SystemOneDecisionEntry> decisions,
        double minConfidenceThreshold = 0.55)
    {
        if (plan == null || decisions == null || decisions.Count == 0) return 0;
        var updatedCount = 0;

        if (decisions.TryGetValue("is_id_card", out var cardDecision) && cardDecision.Probability >= minConfidenceThreshold)
        {
            if (string.Equals(cardDecision.SelectedOption, "true", StringComparison.OrdinalIgnoreCase))
            {
                plan.IsIdCardDetected = true;
                plan.DetectionConfidence = Math.Max(plan.DetectionConfidence, (int)Math.Round(cardDecision.Probability * 100));
                plan.DetectionReasons.Add($"System One AI confirmed ID card ({cardDecision.Probability:P0})");
            }
            else if (string.Equals(cardDecision.SelectedOption, "false", StringComparison.OrdinalIgnoreCase) &&
                     (!plan.IsIdCardDetected || cardDecision.Probability >= 0.90))
            {
                plan.IsIdCardDetected = false;
                plan.DetectionConfidence = (int)Math.Round((1.0 - cardDecision.Probability) * 100);
                plan.DetectionReasons.Add($"System One AI classified as non-ID-card ({cardDecision.Probability:P0})");
            }
        }

        if (decisions.TryGetValue("photo_frame_id", out var photoDecision) && photoDecision.Probability >= minConfidenceThreshold)
        {
            if (photoDecision.SelectedOption.StartsWith("id_", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(photoDecision.SelectedOption.Substring(3), NumberStyles.Integer, CultureInfo.InvariantCulture, out var photoId))
            {
                var graphic = input.GraphicShapes.FirstOrDefault(g => g.StaticId == photoId);
                if (graphic != null && plan.PhotoSlot.ShapeStaticId != photoId)
                {
                    plan.PhotoSlot.Found = true;
                    plan.PhotoSlot.ShapeStaticId = graphic.StaticId;
                    plan.PhotoSlot.ShapeType = graphic.ShapeType;
                    plan.PhotoSlot.XMm = graphic.XMm;
                    plan.PhotoSlot.YMm = graphic.YMm;
                    plan.PhotoSlot.WidthMm = graphic.WidthMm;
                    plan.PhotoSlot.HeightMm = graphic.HeightMm;
                    plan.PhotoSlot.CornerRadiusMm = graphic.CornerRadiusMm;
                    plan.PhotoSlot.BorderColorHex = graphic.BorderColorHex;
                    plan.PhotoSlot.BorderWidthMm = graphic.BorderWidthMm;
                    plan.PhotoSlot.HasPowerClip = graphic.HasPowerClip;

                    var photoItem = plan.AllItems.FirstOrDefault(x => x.Role == IdCardItemRole.PhotoFrame);
                    if (photoItem != null)
                    {
                        photoItem.ShapeStaticId = graphic.StaticId;
                        photoItem.XMm = graphic.XMm;
                        photoItem.YMm = graphic.YMm;
                        photoItem.WidthMm = graphic.WidthMm;
                        photoItem.HeightMm = graphic.HeightMm;
                        photoItem.Label = graphic.ShapeType;
                    }
                    updatedCount++;
                }
            }
        }

        foreach (var item in plan.AllItems)
        {
            if (item.Role == IdCardItemRole.PhotoFrame || item.IsInlineKeyValuePart || item.ShapeStaticId <= 0)
            {
                continue;
            }

            if (decisions.TryGetValue($"role_{item.ShapeStaticId}", out var roleDecision) &&
                roleDecision.Probability >= minConfidenceThreshold)
            {
                var isHighConfidenceRule =
                    item.PairingMode == "horizontal_key_value" ||
                    item.PairingMode == "stacked_key_above_value" ||
                    item.PairingMode == "paired_real_sample" ||
                    item.PairingMode == "inferred_below_photo" ||
                    item.PairingMode == "inferred_below_name" ||
                    item.PairingMode == "inferred_class_section" ||
                    item.PairingMode == "inferred_icon_value" ||
                    item.PairingMode == "keyword_standalone" ||
                    item.PairingMode == "explicit_tag" ||
                    item.PairingMode == "field_label";

                var newRole = string.Equals(roleDecision.SelectedOption, "dynamic_value", StringComparison.OrdinalIgnoreCase)
                    ? IdCardItemRole.DynamicValue
                    : IdCardItemRole.StaticKept;

                if (item.Role != newRole && (!isHighConfidenceRule || roleDecision.Probability >= 0.88))
                {
                    item.Role = newRole;
                    if (newRole == IdCardItemRole.DynamicValue && string.IsNullOrWhiteSpace(item.Placeholder))
                    {
                        item.Key = "custom_field";
                        item.Placeholder = "@Field";
                    }
                    updatedCount++;
                }

                var hasSpecificRuleTag = isHighConfidenceRule &&
                                         !string.IsNullOrWhiteSpace(item.Key) &&
                                         !string.Equals(item.Key, "custom_field", StringComparison.OrdinalIgnoreCase) &&
                                         !string.Equals(item.Key, "field", StringComparison.OrdinalIgnoreCase);

                if (newRole == IdCardItemRole.DynamicValue &&
                    decisions.TryGetValue($"tag_{item.ShapeStaticId}", out var tagDecision) &&
                    tagDecision.Probability >= Math.Min(0.32, minConfidenceThreshold) &&
                    !string.Equals(tagDecision.SelectedOption, "other", StringComparison.OrdinalIgnoreCase) &&
                    (!hasSpecificRuleTag || tagDecision.Probability >= 0.78))
                {
                    var mappedPlaceholder = IdCardTemplateAnalyzer.NormalizePlaceholderFromLabel(
                        tagDecision.SelectedOption.Replace('_', ' '),
                        out var key,
                        out var valType);
                    if (!string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase))
                    {
                        item.Key = key;
                        item.Placeholder = mappedPlaceholder;
                        item.ValueType = valType;
                        item.PairingMode = $"systemone_ai ({roleDecision.Probability:P0})";
                        updatedCount++;
                    }
                }
            }
        }

        if (updatedCount > 0)
        {
            IdCardTemplateAnalyzer.RebalanceAfterOverrides(plan);
        }

        return updatedCount;
    }

    private static string SingleLine(string? text)
        => Regex.Replace((text ?? string.Empty).Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " "), "\\s+", " ").Trim();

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
                    if (ch < ' ') sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                    else sb.Append(ch);
                    break;
            }
        }
        return sb.ToString();
    }
}
