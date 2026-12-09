using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CorelMate.Core;

namespace CorelMate.UI;

internal static class PrintFlowApiClient
{
    private static readonly HttpClient SharedClient = CreateClient();

    public static async Task<PrintFlowUploadResult> SendTemplateAsync(
        PrintFlowUploadRequest request,
        IdCardTemplatePlan plan,
        CancellationToken cancellationToken)
    {
        var cleanKey = (request.ApiKey ?? string.Empty).Trim();
        if (!PrintFlowEndpointHelper.TryValidateEndpointUrl(request.EndpointUrl, hasApiKey: cleanKey.Length > 0, out var targetUri, out var urlError) || targetUri == null)
        {
            return new PrintFlowUploadResult { Message = urlError };
        }

        if (string.IsNullOrWhiteSpace(request.TemplatePdfPath) || !File.Exists(request.TemplatePdfPath))
        {
            return new PrintFlowUploadResult { Message = "Generate the Template PDF first before sending to PrintFlow." };
        }

        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

        try
        {
            var envelopeJson = PrintFlowEndpointHelper.BuildApiEnvelopeJson(request, plan);
            var pdfBytes = File.ReadAllBytes(request.TemplatePdfPath);
            var pdfFileName = Path.GetFileName(request.TemplatePdfPath);

            using var form = new MultipartFormDataContent();
            using var metaContent = new StringContent(envelopeJson, Encoding.UTF8, "application/json");
            using var pdfContent = new ByteArrayContent(pdfBytes);
            pdfContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");

            using var docNameContent = new StringContent(request.DocumentName ?? string.Empty, Encoding.UTF8);
            using var autoPrintContent = new StringContent(request.AutoStartPrint ? "true" : "false", Encoding.UTF8);

            form.Add(metaContent, "metadata");
            form.Add(docNameContent, "documentName");
            form.Add(autoPrintContent, "autoStartPrint");
            form.Add(pdfContent, "templatePdf", pdfFileName);

            using var msg = new HttpRequestMessage(HttpMethod.Post, targetUri)
            {
                Content = form
            };
            msg.Headers.TryAddWithoutValidation("X-CorelMate-Client", "1.18.1");
            msg.Headers.TryAddWithoutValidation("X-PrintFlow-AutoPrint", request.AutoStartPrint ? "1" : "0");
            if (cleanKey.Length > 0)
            {
                msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cleanKey);
            }

            using var resp = await SharedClient.SendAsync(msg, cancellationToken).ConfigureAwait(false);
            var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            var snippet = PrintFlowEndpointHelper.SanitizeErrorSnippet(body);

            return new PrintFlowUploadResult
            {
                Success = resp.IsSuccessStatusCode,
                HttpStatusCode = (int)resp.StatusCode,
                ResponseBody = body,
                Message = resp.IsSuccessStatusCode
                    ? (request.AutoStartPrint
                        ? $"Sent to PrintFlow (HTTP {(int)resp.StatusCode}) — auto-print requested."
                        : $"Template uploaded to PrintFlow (HTTP {(int)resp.StatusCode}).")
                    : $"PrintFlow returned HTTP {(int)resp.StatusCode}: {(string.IsNullOrWhiteSpace(snippet) ? resp.ReasonPhrase : snippet)}"
            };
        }
        catch (TaskCanceledException)
        {
            return new PrintFlowUploadResult
            {
                Success = false,
                Message = $"PrintFlow request timed out ({targetUri.Host}:{targetUri.Port})."
            };
        }
        catch (Exception ex)
        {
            return new PrintFlowUploadResult
            {
                Success = false,
                Message = $"PrintFlow unreachable ({targetUri.Host}:{targetUri.Port}): {ex.Message}"
            };
        }
    }

    private static HttpClient CreateClient()
    {
        return new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20)
        };
    }
}
