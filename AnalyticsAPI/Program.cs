using AnalyticsApi.Services;
using AnalyticsApi.Workers;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger (optional: add Bearer auth button)
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Analytics API", Version = "v1" });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter: Bearer {your JWT token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    c.AddSecurityDefinition("Bearer", securityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, new List<string>() }
    });
});

// ----- Config -----
var coreBaseUrl = builder.Configuration["CoreApi:BaseUrl"]
    ?? throw new Exception("Missing CoreApi:BaseUrl");

var timeoutSeconds = builder.Configuration.GetValue<int>("CoreApi:TimeoutSeconds", 30);

var internalHeader = builder.Configuration["InternalAuth:ApiKeyHeader"] ?? "X-Internal-Key";
var internalValue = builder.Configuration["InternalAuth:ApiKeyValue"] ?? "";

// HttpClient (send internal key to Core)
builder.Services.AddHttpClient("CoreApi", client =>
{
    client.BaseAddress = new Uri(coreBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);

    if (!string.IsNullOrWhiteSpace(internalValue))
    {
        client.DefaultRequestHeaders.TryAddWithoutValidation(internalHeader, internalValue);
    }
});

// DI
builder.Services.AddScoped<CoreApiClient>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<AnalyticsService>();

// Warm cache worker
builder.Services.AddHostedService<DashboardWarmCacheWorker>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Nếu bạn chạy analytics bằng http (log Now listening on http://localhost:5135)
// thì UseHttpsRedirection không bắt buộc. Nhưng để vậy cũng ok.
app.UseHttpsRedirection();

app.MapControllers();

app.Run();