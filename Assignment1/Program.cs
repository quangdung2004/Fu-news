using Assignment1.Middleware;
using Assignment1.Models;
using Assignment1.Repositories.Imp;
using Assignment1.Repositories.Interface;
using Assignment1.Services.Imp;
using Assignment1.Services.Interface;
using Microsoft.AspNetCore.OData;
using Microsoft.EntityFrameworkCore;
using Microsoft.OData.Edm;
using Microsoft.OData.ModelBuilder;
using Assignment1.Audit;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Assignment1.Hubs;

var builder = WebApplication.CreateBuilder(args);

// =========================
// 1) Controllers + OData
// =========================
builder.Services
    .AddControllers()
    .AddJsonOptions(opts =>
    {
        // Fix circular reference khi serialize raw Entity (Tag ↔ NewsArticle ↔ Category)
        opts.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        opts.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        // Serialize property names as camelCase so JavaScript can use acc.id, acc.name, etc.
        opts.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    })
    .AddOData(opt =>
    {
        opt.Select()
           .Filter()
           .Count()
           .OrderBy()
           .Expand()
           .SetMaxTop(100)
           .AddRouteComponents("odata", ODataEdm.GetEdmModel());
    });

// =========================
// 2) AuthZ/AuthN (pipeline chuẩn)
// =========================
var jwtSignerKey = builder.Configuration["Jwt:SignerKey"]!;
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultForbidScheme       = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // .NET 8: phải bật MapInboundClaims để "role" trong JWT được map thành ClaimTypes.Role
    options.MapInboundClaims = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = "ass",
        ValidateAudience = true,
        ValidAudience = "member",
        ValidateLifetime = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSignerKey)),
        ClockSkew = TimeSpan.Zero,
        RoleClaimType = System.Security.Claims.ClaimTypes.Role,
    };
});
builder.Services.AddAuthorization();
builder.Services.AddSignalR();

// =========================


//Audit - đăng ký interceptor để tự động log khi SaveChanges
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditSaveChangesInterceptor>();


// 3) DbContext
// =========================
builder.Services.AddDbContext<FunewsManagementContext>((sp, opt) =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("MyCnn"));
    opt.AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>());
});


// =========================
// 4) CORS
// =========================
builder.Services.AddCors(options =>
{
    options.AddPolicy("MyCorsPolicy", policy =>
    {
        policy
            // đổi đúng URL UI của bạn:
            .WithOrigins(
                "http://localhost:5094"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// =========================
// 5) DI - Repositories
// =========================
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ITagRepository, TagRepository>();
builder.Services.AddScoped<INewsArticleRepository, NewsArticleRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();


// =========================
// 6) DI - Services
// =========================
builder.Services.AddScoped<INewsArticleService, NewsArticleService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<Assignment1.Services.Interface.IAuthenticationService, Assignment1.Services.Imp.AuthenticationService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<ITagService, TagService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();


// =========================
// 7) Swagger
// =========================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// =========================
// HTTP pipeline
// =========================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

app.UseCors("MyCorsPolicy");

// ✅ global exception
app.UseMiddleware<GlobalExceptionHandler>();

/*
    ⚠️ Bạn đang dùng AuthenticationMiddleware custom.
    - Nếu middleware này tự set HttpContext.User thì vẫn OK.
    - Nhưng để pipeline chuẩn, vẫn gọi UseAuthentication() trước UseAuthorization().
*/
app.UseAuthentication();

// ✅ Middleware auth custom (nếu bạn vẫn muốn dùng)
app.UseMiddleware<Assignment1.Middleware.AuthenticationMiddleware>();

app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");


app.Run();


// =========================
// OData EDM Model
// =========================
public static class ODataEdm
{
    public static IEdmModel GetEdmModel()
    {
        var builder = new ODataConventionModelBuilder();

        // ✅ expose NewsArticles collection cho OData queries
        builder.EntitySet<NewsArticle>("NewsArticles");

        // ✅ expose thêm để $expand + filter theo CategoryName/TagName hoạt động tốt
        builder.EntitySet<Category>("Categories");
        builder.EntitySet<Tag>("Tags");

        return builder.GetEdmModel();
    }
}
