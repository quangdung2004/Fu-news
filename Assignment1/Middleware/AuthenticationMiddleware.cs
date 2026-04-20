using Assignment1.Constant;
using Assignment1.CustomException;
using Assignment1.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Assignment1.Middleware
{
    public class AuthenticationMiddleware
    {
        private readonly RequestDelegate _next;

        public AuthenticationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IAuthenticationService authService, IConfiguration config)
        {
            // 0) Let CORS preflight (OPTIONS) pass
            if (HttpMethods.IsOptions(context.Request.Method))
            {
                await _next(context);
                return;
            }

            // 0.5) Internal service-to-service auth for Analytics (/api/report)
            // If request has correct internal key, treat it as Admin to pass [Authorize(Roles="Admin")]
            if (context.Request.Path.StartsWithSegments("/api/report", StringComparison.OrdinalIgnoreCase))
            {
                var headerName = config["InternalAuth:ApiKeyHeader"] ?? "X-Internal-Key";
                var expected = config["InternalAuth:ApiKeyValue"] ?? "";

                if (!string.IsNullOrWhiteSpace(expected))
                {
                    var provided = context.Request.Headers[headerName].ToString();
                    if (string.Equals(provided, expected, StringComparison.Ordinal))
                    {
                        var claims = new List<Claim>
                        {
                            new Claim(ClaimTypes.Name, "analytics-service"),
                            new Claim(ClaimTypes.Role, "Admin")
                        };

                        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "InternalKey"));

                        await _next(context);
                        return;
                    }
                }
            }

            // 1) AllowAnonymous -> pass
            var endpoint = context.GetEndpoint();
            if (endpoint?.Metadata?.GetMetadata<IAllowAnonymous>() != null)
            {
                await _next(context);
                return;
            }

            // 1b) If endpoint has [Authorize] and JWT middleware already authenticated user -> pass
            var authorizeData = endpoint?.Metadata?.GetOrderedMetadata<IAuthorizeData>();
            if (authorizeData != null && authorizeData.Count > 0)
            {
                if (context.User?.Identity?.IsAuthenticated == true)
                {
                    await _next(context);
                    return;
                }
            }

            // 2) Excluded paths (no auth required)
            var excludedPaths = new[]
            {
                "/api/auth/login",
                "/api/auth/refresh",
                "/api/auth/logout",
                "/api/newsarticles/public",
                "/api/tag",
                "/swagger",
                "/favicon.ico",
                // SignalR hub endpoints
                "/hubs/notifications",
                "/hubs/notifications/negotiate"
            };

            if (excludedPaths.Any(p => context.Request.Path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase)))
            {
                await _next(context);
                return;
            }

            // 3) Validate access token from Authorization: Bearer xxx
            string? accessToken = null;
            var authHeader = context.Request.Headers["Authorization"].ToString();

            if (!string.IsNullOrWhiteSpace(authHeader) && 
                authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
                authHeader.Length > "Bearer ".Length)
            {
                accessToken = authHeader["Bearer ".Length..].Trim();
            }

            if (!string.IsNullOrEmpty(accessToken) &&
                authService.IsValidAccessToken(accessToken, out ClaimsPrincipal claimsPrincipal))
            {
                context.User = claimsPrincipal;
                await _next(context);
                return;
            }

            throw new AppException(Fail.EXPIRE_TOKEN);
        }
    }
}