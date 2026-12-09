using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace CorelMate.Core;

public sealed class ProPanelExpectedField
{
    public string FieldName { get; set; } = string.Empty;
    public string CanonicalKey { get; set; } = string.Empty;
    public string CanonicalTag { get; set; } = string.Empty;
    public string ValueType { get; set; } = "text";
    public bool IsChecked { get; set; } = true;
    public bool IsMatchedOnCard { get; set; }
    public int MatchedShapeId { get; set; }
    public string MatchedPlaceholder { get; set; } = string.Empty;

    public string DisplayLabel => string.IsNullOrWhiteSpace(FieldName)
        ? CanonicalTag
        : $"{FieldName} ({CanonicalTag})";
}

public sealed class ProPanelClientProfile
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public List<ProPanelExpectedField> Fields { get; } = new List<ProPanelExpectedField>();
}

public sealed class ProPanelCrossCheckResult
{
    public int TotalChecked { get; set; }
    public List<ProPanelExpectedField> MatchedFields { get; } = new List<ProPanelExpectedField>();
    public List<ProPanelExpectedField> MissingFields { get; } = new List<ProPanelExpectedField>();
    public bool IsAllMatched => MissingFields.Count == 0;
}

/// <summary>
/// Pure URL builder, response parser, and cross-check validator for ProPanel client ID-card field lists.
/// </summary>
public static class ProPanelSchemaHelper
{
    public const string DefaultEndpointTemplate = "http://localhost:5000/api/propanel/clients/{id}/fields";

    private static readonly Regex ClientNameRegex = new Regex(
        "\"(?:clientName|client_name|schoolName|organization|companyName|name)\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex FieldsArrayBlockRegex = new Regex(
        "\"(?:fields|idCardFields|cardFields|expectedFields|columns)\"\\s*:\\s*(\\[[\\s\\S]*\\])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex JsonObjectItemRegex = new Regex(
        "\\{[^{}]*\\}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex JsonStringItemRegex = new Regex(
        "\"((?:\\\\.|[^\"\\\\])*)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool TryBuildFetchUri(
        string? endpointTemplate,
        string? clientId,
        out Uri? uri,
        out string errorMessage)
        => TryBuildFetchUri(endpointTemplate, clientId, hasApiKey: false, out uri, out errorMessage);

    public static bool TryBuildFetchUri(
        string? endpointTemplate,
        string? clientId,
        bool hasApiKey,
        out Uri? uri,
        out string errorMessage)
    {
        uri = null;
        var cleanId = (clientId ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleanId))
        {
            errorMessage = "Enter a ProPanel Client / Order ID first.";
            return false;
        }

        var rawTemplate = string.IsNullOrWhiteSpace(endpointTemplate)
            ? DefaultEndpointTemplate
            : endpointTemplate!.Trim();

        var escapedId = Uri.EscapeDataString(cleanId);
        string resolvedUrl;
        if (rawTemplate.IndexOf("{id}", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            resolvedUrl = Regex.Replace(rawTemplate, "\\{id\\}", escapedId, RegexOptions.IgnoreCase);
        }
        else if (rawTemplate.IndexOf("{clientId}", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            resolvedUrl = Regex.Replace(rawTemplate, "\\{clientId\\}", escapedId, RegexOptions.IgnoreCase);
        }
        else
        {
            resolvedUrl = rawTemplate.TrimEnd('/') + "/" + escapedId;
        }

        return PrintFlowEndpointHelper.TryValidateEndpointUrl(resolvedUrl, hasApiKey, out uri, out errorMessage);
    }

    public static ProPanelClientProfile ParseClientFieldsResponse(string json, string? clientId = null)
    {
        var profile = new ProPanelClientProfile
        {
            ClientId = (clientId ?? string.Empty).Trim()
        };

        if (string.IsNullOrWhiteSpace(json))
        {
            return profile;
        }

        var trimmed = json.Trim();
        var clientNameMatch = ClientNameRegex.Match(trimmed);
        if (clientNameMatch.Success)
        {
            profile.ClientName = UnescapeJsonString(clientNameMatch.Groups[1].Value);
        }

        string? arrayContent = null;
        if (trimmed.StartsWith("[", StringComparison.Ordinal))
        {
            arrayContent = trimmed;
        }
        else
        {
            var blockMatch = FieldsArrayBlockRegex.Match(trimmed);
            if (blockMatch.Success)
            {
                arrayContent = blockMatch.Groups[1].Value;
            }
        }

        if (string.IsNullOrWhiteSpace(arrayContent))
        {
            return profile;
        }

        var objMatches = JsonObjectItemRegex.Matches(arrayContent);
        if (objMatches.Count > 0)
        {
            foreach (Match objMatch in objMatches)
            {
                var objText = objMatch.Value;
                var nameVal = ReadJsonProperty(objText, "label", "fieldName", "field_name", "name", "title", "key");
                var explicitTag = ReadJsonProperty(objText, "tag", "placeholder");
                var isChecked = ReadJsonBool(objText, defaultValue: true, "checked", "selected", "required", "enabled", "active");

                AddParsedField(profile.Fields, nameVal, explicitTag, isChecked);
            }
        }
        else
        {
            // Trim outer brackets and parse plain JSON string array ["Name", "Class", "Phone"]
            var inner = arrayContent!.Trim();
            if (inner.StartsWith("[", StringComparison.Ordinal)) inner = inner.Substring(1);
            if (inner.EndsWith("]", StringComparison.Ordinal)) inner = inner.Substring(0, inner.Length - 1);

            foreach (Match strMatch in JsonStringItemRegex.Matches(inner))
            {
                var nameVal = UnescapeJsonString(strMatch.Groups[1].Value);
                AddParsedField(profile.Fields, nameVal, explicitTag: string.Empty, isChecked: true);
            }
        }

        return profile;
    }

    public static ProPanelExpectedField CreateExpectedField(
        string fieldName,
        string? explicitTag = null,
        bool isChecked = true)
    {
        var cleanName = (fieldName ?? string.Empty).Trim();
        var lookupSource = !string.IsNullOrWhiteSpace(explicitTag) ? explicitTag! : cleanName;

        string key;
        string valueType;
        string tag;

        var stripped = lookupSource.Trim().TrimStart('@', '#').Trim('<', '>').Trim();
        var upper = Regex.Replace(stripped.ToUpperInvariant(), "[^A-Z0-9\\s/]+", " ");
        if (Regex.IsMatch(upper, "\\bPHOTO\\b|\\bIMAGE\\b|\\bPORTRAIT\\b|\\bPIC\\b"))
        {
            key = "photo";
            valueType = "image";
            tag = "@Photo";
        }
        else
        {
            tag = IdCardTemplateAnalyzer.NormalizePlaceholderFromLabel(stripped, out key, out valueType);
            if (!string.IsNullOrWhiteSpace(explicitTag))
            {
                var formattedExplicit = IdCardTemplateAnalyzer.FormatTagToken(explicitTag);
                if (!string.Equals(formattedExplicit, "@Field", StringComparison.OrdinalIgnoreCase))
                {
                    tag = formattedExplicit;
                }
            }
        }

        return new ProPanelExpectedField
        {
            FieldName = string.IsNullOrWhiteSpace(cleanName) ? tag.TrimStart('@') : cleanName,
            CanonicalKey = key,
            CanonicalTag = tag,
            ValueType = valueType,
            IsChecked = isChecked
        };
    }

    public static ProPanelCrossCheckResult EvaluateCrossCheck(
        IEnumerable<ProPanelExpectedField>? targetFields,
        IdCardTemplatePlan? plan)
    {
        var result = new ProPanelCrossCheckResult();
        if (targetFields == null || plan == null) return result;

        var checkedFields = targetFields.Where(f => f.IsChecked).ToList();
        result.TotalChecked = checkedFields.Count;

        var claimedShapeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var target in checkedFields)
        {
            target.IsMatchedOnCard = false;
            target.MatchedShapeId = 0;
            target.MatchedPlaceholder = string.Empty;

            if (string.Equals(target.CanonicalKey, "photo", StringComparison.OrdinalIgnoreCase))
            {
                if (plan.PhotoSlot.Found)
                {
                    target.IsMatchedOnCard = true;
                    target.MatchedShapeId = plan.PhotoSlot.ShapeStaticId;
                    target.MatchedPlaceholder = "@Photo";
                    result.MatchedFields.Add(target);
                }
                else
                {
                    result.MissingFields.Add(target);
                }
                continue;
            }

            IdCardFieldPlanItem? exactMatch = null;
            IdCardFieldPlanItem? compatibleMatch = null;
            foreach (var dyn in plan.DynamicFields)
            {
                var uid = $"{dyn.ShapeStaticId}:{dyn.InlineLineStart}";
                if (claimedShapeIds.Contains(uid)) continue;

                var dynTag = IdCardTemplateAnalyzer.FormatTagToken(dyn.Placeholder);
                var targetTag = IdCardTemplateAnalyzer.FormatTagToken(target.CanonicalTag);
                if (string.Equals(dyn.Key, target.CanonicalKey, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(dynTag, targetTag, StringComparison.OrdinalIgnoreCase))
                {
                    exactMatch = dyn;
                    break;
                }

                if (compatibleMatch == null && AreTargetKeysCompatible(dyn, target))
                {
                    compatibleMatch = dyn;
                }
            }

            var match = exactMatch ?? compatibleMatch;
            if (match != null)
            {
                claimedShapeIds.Add($"{match.ShapeStaticId}:{match.InlineLineStart}");
                target.IsMatchedOnCard = true;
                target.MatchedShapeId = match.ShapeStaticId;
                target.MatchedPlaceholder = match.Placeholder;
                result.MatchedFields.Add(target);
            }
            else
            {
                result.MissingFields.Add(target);
            }
        }

        return result;
    }

    internal static bool AreTargetKeysCompatible(IdCardFieldPlanItem candidate, ProPanelExpectedField target)
    {
        if (string.Equals(candidate.Key, target.CanonicalKey, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(target.ValueType, "phone", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(candidate.ValueType, "phone", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var idFamily = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "roll_no", "admission_no", "id_number" };
        if (idFamily.Contains(candidate.Key) && idFamily.Contains(target.CanonicalKey))
        {
            return true;
        }

        var classFamily = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "class_section", "section" };
        if (classFamily.Contains(candidate.Key) && classFamily.Contains(target.CanonicalKey))
        {
            return true;
        }

        return false;
    }

    private static void AddParsedField(
        List<ProPanelExpectedField> list,
        string? rawName,
        string? explicitTag,
        bool isChecked)
    {
        if (string.IsNullOrWhiteSpace(rawName) && string.IsNullOrWhiteSpace(explicitTag)) return;

        var field = CreateExpectedField(rawName ?? string.Empty, explicitTag, isChecked);
        // Avoid duplicate exact tags/keys in checklist (number second custom field cleanly if repeated)
        if (list.Any(f => string.Equals(f.CanonicalTag, field.CanonicalTag, StringComparison.OrdinalIgnoreCase)))
        {
            if (string.Equals(field.CanonicalKey, "custom_field", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(field.CanonicalKey, "field", StringComparison.OrdinalIgnoreCase))
            {
                var n = 2;
                var baseTag = field.CanonicalTag.TrimStart('@');
                while (list.Any(f => string.Equals(f.CanonicalTag, $"@{baseTag}{n}", StringComparison.OrdinalIgnoreCase))) n++;
                field.CanonicalKey = $"{field.CanonicalKey}_{n}";
                field.CanonicalTag = $"@{baseTag}{n}";
            }
            else
            {
                return;
            }
        }

        list.Add(field);
    }

    private static string ReadJsonProperty(string objJson, params string[] propNames)
    {
        foreach (var prop in propNames)
        {
            var m = Regex.Match(
                objJson,
                $"\"{Regex.Escape(prop)}\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"",
                RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            if (m.Success)
            {
                return UnescapeJsonString(m.Groups[1].Value);
            }
        }
        return string.Empty;
    }

    private static bool ReadJsonBool(string objJson, bool defaultValue, params string[] propNames)
    {
        foreach (var prop in propNames)
        {
            var m = Regex.Match(
                objJson,
                $"\"{Regex.Escape(prop)}\"\\s*:\\s*(true|false)",
                RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            if (m.Success)
            {
                return string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
            }
        }
        return defaultValue;
    }

    private static string UnescapeJsonString(string raw)
        => string.IsNullOrEmpty(raw)
            ? string.Empty
            : raw.Replace("\\\"", "\"").Replace("\\\\", "\\").Replace("\\/", "/");

    /// <summary>
    /// Returns a clean starter checklist of common ID Card fields when ProPanel is offline
    /// or when the designer wants to pick/uncheck standard fields manually.
    /// </summary>
    public static List<ProPanelExpectedField> CreateCommonPresets()
    {
        var names = new[]
        {
            "Photo",
            "Student Name",
            "Designation",
            "Class & Section",
            "Father Name",
            "DOB",
            "Blood Group",
            "Phone No",
            "Address"
        };

        var result = new List<ProPanelExpectedField>(names.Length);
        foreach (var n in names)
        {
            result.Add(CreateExpectedField(n, explicitTag: null, isChecked: true));
        }
        return result;
    }
}
