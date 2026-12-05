using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using CorelMate.Core;

namespace CorelMate.UI;

internal sealed class ProPanelFetchResult
{
    public bool Success { get; set; }
    public int HttpStatusCode { get; set; }
    public ProPanelClientProfile? Profile { get; set; }
    public string Message { get; set; } = string.Empty;
}

internal static class ProPanelApiClient
{
    private static readonly HttpClient SharedHttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    public static async Task<ProPanelFetchResult> FetchClientFieldsAsync(
        string? endpointTemplate,
        string clientId,
        string? apiKey,
        CancellationToken cancellationToken)
    {
        if (!ProPanelSchemaHelper.TryBuildFetchUri(endpointTemplate, clientId, out var uri, out var urlError) || uri == null)
        {
            return new ProPanelFetchResult { Success = false, Message = urlError };
        }

        using var msg = new HttpRequestMessage(HttpMethod.Get, uri);
        msg.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey!.Trim());
        }

        try
        {
            using var resp = await SharedHttpClient.SendAsync(msg, cancellationToken).ConfigureAwait(false);
            var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                return new ProPanelFetchResult
                {
                    Success = false,
                    HttpStatusCode = (int)resp.StatusCode,
                    Message = $"ProPanel HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase}). Check URL/Client ID."
                };
            }

            var profile = ProPanelSchemaHelper.ParseClientFieldsResponse(body, clientId);
            if (profile.Fields.Count == 0)
            {
                return new ProPanelFetchResult
                {
                    Success = false,
                    HttpStatusCode = (int)resp.StatusCode,
                    Message = "ProPanel responded, but no 'fields' array was found in the JSON."
                };
            }

            var title = string.IsNullOrWhiteSpace(profile.ClientName) ? clientId.Trim() : profile.ClientName;
            return new ProPanelFetchResult
            {
                Success = true,
                HttpStatusCode = (int)resp.StatusCode,
                Profile = profile,
                Message = $"Loaded {profile.Fields.Count} field(s) for '{title}' from ProPanel."
            };
        }
        catch (TaskCanceledException)
        {
            return new ProPanelFetchResult
            {
                Success = false,
                Message = $"ProPanel request timed out at {uri}."
            };
        }
        catch (Exception ex)
        {
            return new ProPanelFetchResult
            {
                Success = false,
                Message = $"Cannot reach ProPanel API ({uri}): {ex.Message}"
            };
        }
    }
}
