using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace UI.Handlers
{
    /// <summary>
    /// Proactively refreshes the JWT access token before expiration.
    /// Decodes JWT payload to read 'exp' claim; if remaining lifetime ≤ skew seconds,
    /// it calls POST /api/auth/refresh to get a new token pair.
    /// Uses SemaphoreSlim per session to prevent concurrent refresh races.
    /// </summary>
    public class JwtProactiveRefreshHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly ILogger<JwtProactiveRefreshHandler> _logger;

        // One semaphore per session ID to prevent concurrent refresh for same user
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _refreshLocks = new();

        public JwtProactiveRefreshHandler(
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration,
            ILogger<JwtProactiveRefreshHandler> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
                return await base.SendAsync(request, cancellationToken);

            var accessToken = httpContext.Session.GetString("ACCESS_TOKEN");
            if (string.IsNullOrEmpty(accessToken))
                return await base.SendAsync(request, cancellationToken);

            var skewSeconds = _configuration.GetValue<int>("Jwt:ProactiveRefreshSkewSeconds", 90);

            if (ShouldRefresh(accessToken, skewSeconds))
            {
                var sessionId = httpContext.Session.Id;
                var semaphore = _refreshLocks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));

                // Only one thread per session refreshes at a time
                if (await semaphore.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken))
                {
                    try
                    {
                        // Double-check: token may have been refreshed while waiting
                        accessToken = httpContext.Session.GetString("ACCESS_TOKEN");
                        if (!string.IsNullOrEmpty(accessToken) && ShouldRefresh(accessToken, skewSeconds))
                        {
                            await TryRefreshTokenAsync(httpContext, cancellationToken);
                        }
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }
            }

            return await base.SendAsync(request, cancellationToken);
        }

        private bool ShouldRefresh(string accessToken, int skewSeconds)
        {
            try
            {
                var parts = accessToken.Split('.');
                if (parts.Length != 3) return false;

                // Decode base64url payload
                var payload = parts[1];
                payload = payload.Replace('-', '+').Replace('_', '/');
                switch (payload.Length % 4)
                {
                    case 2: payload += "=="; break;
                    case 3: payload += "="; break;
                }

                var jsonBytes = Convert.FromBase64String(payload);
                var json = Encoding.UTF8.GetString(jsonBytes);
                using var doc = JsonDocument.Parse(json);

                if (doc.RootElement.TryGetProperty("exp", out var expEl))
                {
                    var exp = DateTimeOffset.FromUnixTimeSeconds(expEl.GetInt64());
                    var remaining = exp - DateTimeOffset.UtcNow;
                    return remaining.TotalSeconds <= skewSeconds;
                }
            }
            catch
            {
                // If we can't parse the token, don't try to refresh
            }

            return false;
        }

        private async Task TryRefreshTokenAsync(HttpContext httpContext, CancellationToken ct)
        {
            var refreshToken = httpContext.Session.GetString("REFRESH_TOKEN");
            if (string.IsNullOrWhiteSpace(refreshToken))
                return;

            var coreBase = _configuration["ApiEndpoints:Core"] ?? "http://localhost:5039";
            var refreshUrl = $"{coreBase}/api/auth/refresh";

            try
            {
                var req = new HttpRequestMessage(HttpMethod.Post, refreshUrl);
                req.Content = new StringContent(
                    JsonSerializer.Serialize(new { refreshToken }),
                    Encoding.UTF8,
                    "application/json");

                // Use the inner handler directly to avoid infinite loops
                var response = await base.SendAsync(req, ct);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("[JWT Refresh] Failed with HTTP {StatusCode}", (int)response.StatusCode);
                    return;
                }

                var json = await response.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(json);

                if (!doc.RootElement.TryGetProperty("success", out var sEl) || !sEl.GetBoolean())
                    return;
                if (!doc.RootElement.TryGetProperty("data", out var dataEl))
                    return;
                if (!dataEl.TryGetProperty("accessToken", out var atEl))
                    return;

                var newAccess = atEl.GetString();
                if (string.IsNullOrWhiteSpace(newAccess))
                    return;

                httpContext.Session.SetString("ACCESS_TOKEN", newAccess);

                if (dataEl.TryGetProperty("refreshToken", out var rtEl))
                {
                    var newRefresh = rtEl.GetString();
                    if (!string.IsNullOrWhiteSpace(newRefresh))
                        httpContext.Session.SetString("REFRESH_TOKEN", newRefresh);
                }

                _logger.LogInformation("[JWT Refresh] Token refreshed proactively for session {SessionId}",
                    httpContext.Session.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[JWT Refresh] Proactive refresh failed");
            }
        }
    }
}
