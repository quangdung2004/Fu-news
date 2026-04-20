using Polly;
using Polly.Extensions.Http;
using UI.Handlers;
using UI.Offline;
using UI.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Core MVC services ──
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();

// ── Session ──
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ── DI registrations: Offline + Cache + AI ──
builder.Services.AddSingleton<IOfflineState, OfflineState>();
builder.Services.AddSingleton<OfflineCacheService>();
builder.Services.AddScoped<IAiApiService, AiApiService>();

// ── Register DelegatingHandlers as transient ──
builder.Services.AddTransient<ApiLoggingHandler>();
builder.Services.AddTransient<JwtProactiveRefreshHandler>();
builder.Services.AddTransient<JwtAuthHandler>();
builder.Services.AddTransient<OfflineAwareHandler>();

// ── Polly policies ──
// Retry: 3 attempts for transient HTTP errors (5xx, 408) + HttpRequestException
var retryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .OrResult(r => (int)r.StatusCode == 429) // Too Many Requests
    .WaitAndRetryAsync(3, attempt => TimeSpan.FromMilliseconds(200 * attempt),
        onRetry: (outcome, delay, attempt, _) =>
        {
            var logger = builder.Services.BuildServiceProvider()
                .GetService<ILoggerFactory>()?.CreateLogger("PollyRetry");
            logger?.LogWarning(
                "[Polly] Retry #{Attempt} after {Delay}ms – {Reason}",
                attempt, delay.TotalMilliseconds,
                outcome.Exception?.Message ?? $"HTTP {(int)(outcome.Result?.StatusCode ?? 0)}");
        });

// Timeout: 5 seconds per request
var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(5));

// Circuit Breaker: break after 5 consecutive failures, 30s recovery
var circuitBreakerPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));

// ── Helper to register named client with all handlers + policies ──
void ConfigureNamedClient(string name, string configKey)
{
    builder.Services.AddHttpClient(name, client =>
    {
        var baseUrl = builder.Configuration[$"ApiEndpoints:{configKey}"]
            ?? throw new InvalidOperationException($"Missing ApiEndpoints:{configKey} in config");
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Add("Accept", "application/json");
    })
    // Handler order: outermost → innermost
    // ApiLogging → JwtProactiveRefresh → JwtAuth → OfflineAware → (Polly) → HttpClient
    .AddHttpMessageHandler<ApiLoggingHandler>()
    .AddHttpMessageHandler<JwtProactiveRefreshHandler>()
    .AddHttpMessageHandler<JwtAuthHandler>()
    .AddHttpMessageHandler<OfflineAwareHandler>()
    .AddPolicyHandler(retryPolicy)
    .AddPolicyHandler(circuitBreakerPolicy)
    .AddPolicyHandler(timeoutPolicy)
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        // Dev only: accept self-signed certs
        ServerCertificateCustomValidationCallback =
            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });
}

ConfigureNamedClient("CoreClient", "Core");
ConfigureNamedClient("AnalyticsClient", "Analytics");
ConfigureNamedClient("AiClient", "AI");

var app = builder.Build();

// ── Pipeline ──
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
