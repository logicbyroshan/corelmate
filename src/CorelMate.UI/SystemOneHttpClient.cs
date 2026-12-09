using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CorelMate.Core;

namespace CorelMate.UI;

internal sealed class SystemOneHttpClient
{
    private static readonly HttpClient SharedHttp = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(25)
    };

    private readonly string _endpointUrl;
    private readonly string _apiKey;

    public SystemOneHttpClient(string endpointUrl, string? apiKey = null)
    {
        _endpointUrl = (endpointUrl ?? string.Empty).Trim();
        _apiKey = (apiKey ?? string.Empty).Trim();
    }

    public async Task<string> EvaluateSystemOneAsync(string systemOneRequestJson, CancellationToken cancellationToken)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using var req = new HttpRequestMessage(HttpMethod.Post, _endpointUrl)
        {
            Content = new StringContent(systemOneRequestJson, Encoding.UTF8, "application/json")
        };
        req.Headers.TryAddWithoutValidation("X-CorelMate-Client", "1.18.1");

        if (!string.IsNullOrEmpty(_apiKey))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        }

        using var resp = await SharedHttp.SendAsync(req, cancellationToken).ConfigureAwait(false);
        var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            var snippet = PrintFlowEndpointHelper.SanitizeErrorSnippet(body);
            throw new HttpRequestException(
                string.IsNullOrEmpty(snippet)
                    ? $"HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase})"
                    : $"HTTP {(int)resp.StatusCode}: {snippet}");
        }

        return body;
    }

    public static async Task<SystemOneApplyResult> DecideAndApplyAsync(
        SystemOneConfig config,
        IdCardPageAnalysisInput analysisInput,
        IdCardTemplatePlan plan,
        CancellationToken cancellationToken,
        IReadOnlyList<ProPanelExpectedField>? targetFields = null)
    {
        var cleanKey = (config.ApiKey ?? string.Empty).Trim();
        if (!PrintFlowEndpointHelper.TryValidateEndpointUrl(config.EndpointUrl, hasApiKey: cleanKey.Length > 0, out var uri, out var urlErr) || uri == null)
        {
            return new SystemOneApplyResult { Message = urlErr };
        }

        try
        {
            var payload = SystemOneSchema.BuildRequestJson(analysisInput, plan, config.ModelName, targetFields);
            var client = new SystemOneHttpClient(uri.ToString(), cleanKey);
            var responseJson = await client.EvaluateSystemOneAsync(payload, cancellationToken).ConfigureAwait(false);

            var decisions = SystemOneSchema.ParseResponseDecisions(responseJson);
            if (decisions.Count == 0)
            {
                return new SystemOneApplyResult
                {
                    Success = false,
                    HttpStatusCode = 200,
                    ModelUsed = config.ModelName,
                    Message = $"Connected to {config.ModelName}, but response had no recognizable /v1/systemone decisions."
                };
            }

            var updatedCount = SystemOneSchema.ApplyDecisionsToPlan(analysisInput, plan, decisions);
            if (targetFields != null && targetFields.Count > 0)
            {
                IdCardTemplateAnalyzer.ApplyTargetFieldGuidance(plan, analysisInput, targetFields);
            }
            return new SystemOneApplyResult
            {
                Success = true,
                HttpStatusCode = 200,
                UpdatedItemsCount = updatedCount,
                ModelUsed = config.ModelName,
                Message = updatedCount > 0
                    ? $"AI ({config.ModelName}) refined {updatedCount} item(s): {plan.DynamicFields.Count} dynamic, Photo={(plan.PhotoSlot.Found ? plan.PhotoSlot.ShapeType : "none")}."
                    : $"AI ({config.ModelName}) verified all {plan.DynamicFields.Count} dynamic field(s)."
            };
        }
        catch (TaskCanceledException)
        {
            return new SystemOneApplyResult
            {
                Success = false,
                ModelUsed = config.ModelName,
                Message = $"Decision AI request timed out ({uri.Host}:{uri.Port})."
            };
        }
        catch (Exception ex)
        {
            return new SystemOneApplyResult
            {
                Success = false,
                ModelUsed = config.ModelName,
                Message = $"Decision AI error ({uri.Host}:{uri.Port}): {ex.Message}"
            };
        }
    }
}
