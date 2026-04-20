// =============================================================================
// File: Services/AiApiService.cs
// Purpose: Implementation of IAiApiService. Calls AI API endpoints via ApiHelper.
//          Uses dedicated HttpClient with SSL bypass for dev environments.
// =============================================================================

using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace UI.Services
{
    public class AiApiService : IAiApiService
    {
        private readonly string _aiBaseUrl;
        private readonly ILogger<AiApiService> _logger;

        // JSON options for deserialization
        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        // Dedicated HttpClient that accepts any SSL certificate (dev only)
        private static readonly HttpClient _httpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback =
                    HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };
            return new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(60)
            };
        }

        public AiApiService(IConfiguration configuration, ILogger<AiApiService> logger)
        {
            _aiBaseUrl = configuration["ApiSettings:AiApiBaseUrl"]
                ?? throw new InvalidOperationException(
                    "Missing 'ApiSettings:AiApiBaseUrl' in appsettings.json");
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<AiSuggestTagsResult> SuggestTagsAsync(string content, HttpContext httpContext)
        {
            var result = new AiSuggestTagsResult();

            try
            {
                var url = $"{_aiBaseUrl}/api/ai/suggest-tags";

                var request = new HttpRequestMessage(HttpMethod.Post, url);
                AttachToken(request, httpContext);

                var body = new { content };
                request.Content = new StringContent(
                    JsonSerializer.Serialize(body),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("AI API returned HTTP {StatusCode}: {Body}",
                        (int)response.StatusCode, errorBody);
                    result.ErrorMessage = $"AI API returned HTTP {(int)response.StatusCode}: {errorBody}";
                    return result;
                }

                var json = await response.Content.ReadAsStringAsync();
                var apiResp = JsonSerializer.Deserialize<AiApiResponse<List<SuggestedTagDto>>>(
                    json, _jsonOpts);

                if (apiResp?.Success == true && apiResp.Data != null)
                {
                    result.Success = true;
                    // Limit to top 10 by confidence
                    result.Tags = apiResp.Data
                        .OrderByDescending(t => t.Confidence)
                        .Take(10)
                        .ToList();
                }
                else
                {
                    result.ErrorMessage = apiResp?.Message ?? "AI API returned no suggestions.";
                }
            }
            catch (TaskCanceledException)
            {
                result.ErrorMessage = "AI API request timed out.";
                _logger.LogWarning("AI suggest-tags request timed out.");
            }
            catch (HttpRequestException ex)
            {
                result.ErrorMessage = $"Cannot connect to AI API: {ex.Message}";
                _logger.LogError(ex, "AI suggest-tags connection error.");
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"Unexpected error: {ex.Message}";
                _logger.LogError(ex, "AI suggest-tags unexpected error.");
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<bool> LearnTagsAsync(List<string> selectedTags, HttpContext httpContext)
        {
            try
            {
                var url = $"{_aiBaseUrl}/api/ai/learn";

                var request = new HttpRequestMessage(HttpMethod.Post, url);
                AttachToken(request, httpContext);

                var body = new { selectedTags };
                request.Content = new StringContent(
                    JsonSerializer.Serialize(body),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                // Best effort — don't block the main flow
                _logger.LogWarning(ex, "AI learn call failed (best-effort).");
                return false;
            }
        }

        /// <summary>
        /// Attach Bearer token from Session to the outgoing request.
        /// </summary>
        private static void AttachToken(HttpRequestMessage request, HttpContext httpContext)
        {
            var token = httpContext.Session.GetString("ACCESS_TOKEN");
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
    }

    // ── Internal wrapper matching the AI API response shape ──
    internal class AiApiResponse<T>
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }
        public object? Errors { get; set; }
    }
}
