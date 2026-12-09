using System;
using System.Text.RegularExpressions;

namespace CorelMate.Core;

public sealed class PrintFlowUploadRequest
{
    public string EndpointUrl { get; set; } = DefaultEndpointUrl;
    public string ApiKey { get; set; } = string.Empty;
    public string DocumentName { get; set; } = string.Empty;
    public string TemplatePdfPath { get; set; } = string.Empty;
    public string FieldsJsonPath { get; set; } = string.Empty;
    public string TemplateJsonContent { get; set; } = string.Empty;
    public bool AutoStartPrint { get; set; } = true;

    public const string DefaultEndpointUrl = "http://localhost:5000/api/printflow/templates/import";
}

public sealed class PrintFlowUploadResult
{
    public bool Success { get; set; }
    public int HttpStatusCode { get; set; }
    public string ResponseBody { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public static class PrintFlowEndpointHelper
{
    public static bool TryValidateEndpointUrl(string? rawUrl, out Uri? normalizedUri, out string error)
        => TryValidateEndpointUrl(rawUrl, hasApiKey: false, out normalizedUri, out error);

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

    public static string BuildApiEnvelopeJson(PrintFlowUploadRequest request, IdCardTemplatePlan plan)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (plan == null) throw new ArgumentNullException(nameof(plan));

        var templateJson = string.IsNullOrWhiteSpace(request.TemplateJsonContent)
            ? IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(plan)
            : request.TemplateJsonContent.Trim();

        return "{\n" +
               "  \"apiVersion\": \"1.0\",\n" +
               $"  \"autoStartPrint\": {(request.AutoStartPrint ? "true" : "false")},\n" +
               $"  \"documentName\": \"{EscapeBasic(request.DocumentName)}\",\n" +
               "  \"template\": " + templateJson.Replace("\n", "\n  ") + "\n" +
               "}";
    }

    private static string EscapeBasic(string? s)
        => string.IsNullOrEmpty(s) ? string.Empty : s!.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
