using System.Net.Http.Headers;
using AiAPI.Options;
using AiAPI.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// =========================
// Add services
// =========================

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ---------- OpenRouter ----------
builder.Services.Configure<OpenRouterOptions>(
    builder.Configuration.GetSection("OpenRouter"));

builder.Services.AddHttpClient<OpenRouterClient>((sp, http) =>
{
    var options = sp.GetRequiredService<IOptions<OpenRouterOptions>>().Value;

    var apiKey = builder.Configuration["OpenRouter:ApiKey"];
    if (string.IsNullOrWhiteSpace(apiKey))
        throw new InvalidOperationException("Missing OpenRouter:ApiKey in UserSecrets or Environment variables.");

    http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
    http.Timeout = TimeSpan.FromSeconds(60);

    http.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));

    http.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", apiKey);

    // Recommended headers for OpenRouter
    http.DefaultRequestHeaders.TryAddWithoutValidation("HTTP-Referer", "http://localhost");
    http.DefaultRequestHeaders.TryAddWithoutValidation("X-Title", "FUNewsManagement AI API");
});

// ---------- Core API (Tag DB) ----------
builder.Services.AddHttpClient("CoreApi", http =>
{
    // Lấy từ appsettings: CoreApi:BaseUrl
    // fallback: đúng port Core API hiện tại của bạn (UI đang gọi 5039)
    var baseUrl = builder.Configuration["CoreApi:BaseUrl"] ?? "http://localhost:5039/";
    http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    http.Timeout = TimeSpan.FromSeconds(30);

    http.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));
});

// Register services
builder.Services.AddScoped<CoreTagClient>();          // NEW
builder.Services.AddScoped<AiTagService>();
builder.Services.AddSingleton<LearningCacheService>();

var app = builder.Build();

// =========================
// Configure middleware
// =========================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();