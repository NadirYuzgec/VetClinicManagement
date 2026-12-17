using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VetClinic.Web.Data;
using VetClinic.Web.Mcp;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC + REST API JSON ayarları (Enum'lar okunabilir string olarak serileşir)
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// .NET 10 OpenAPI şema üreticisi (/openapi/v1.json)
builder.Services.AddOpenApi();

// EF Core (SQLite)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity & Rol Yapılandırması
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;

        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(6);

    // /api/* ve /mcp isteklerinde 302 yönlendirme yerine 401/403 döndür
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// REST API ve MCP için ek JWT Bearer şeması (MVC varsayılan Cookie şemasını bozmaz)
var jwtKey = builder.Configuration["Jwt:Key"] ?? "VetClinic-Dev-Jwt-Signing-Key-2026-Minimum-32-Chars!";
builder.Services.AddAuthentication()
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "VetClinic.Web",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "VetClinic.Api",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// Ortak Servis Katmanı (MVC, REST API ve MCP ortak kullanır)
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IServiceItemService, ServiceItemService>();
builder.Services.AddScoped<IVeterinarianService, VetClinic.Web.Services.VeterinarianService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IReportService, ReportService>();

// MCP (Model Context Protocol) Sunucu Servisi
builder.Services.AddScoped<IMcpServerService, McpServerService>();

var app = builder.Build();

// Başlangıç verilerini ve rolleri yükle
await DbSeeder.SeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// API/MCP yanıtlarını bozmadan yalnızca MVC rotaları için Türkçe HTTP durum sayfası
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") &&
           !ctx.Request.Path.StartsWithSegments("/mcp") &&
           !ctx.Request.Path.StartsWithSegments("/openapi") &&
           !ctx.Request.Path.StartsWithSegments("/swagger"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}"));

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// OpenAPI JSON ve etkileşimli Swagger UI (Cookie + isteğe bağlı JWT Bearer destekli)
app.MapOpenApi();
app.MapGet("/swagger", () => Results.Content("""
<!DOCTYPE html>
<html lang="tr">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>VetClinic REST API — Swagger UI</title>
    <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css" />
    <style>
        body { margin: 0; font-family: system-ui, -apple-system, sans-serif; }
        .jwt-bar { background: #1f2937; color: #f9fafb; padding: 10px 20px; display: flex; gap: 10px; align-items: center; flex-wrap: wrap; }
        .jwt-bar input { flex: 1; min-width: 260px; padding: 6px 10px; border-radius: 4px; border: 1px solid #4b5563; background: #111827; color: #f9fafb; }
        .jwt-bar button { padding: 6px 12px; border: none; border-radius: 4px; cursor: pointer; background: #2563eb; color: #fff; font-weight: 600; }
        .jwt-bar button.clear { background: #4b5563; }
        .jwt-bar small { color: #9ca3af; }
    </style>
</head>
<body>
    <div class="jwt-bar">
        <strong>JWT Bearer (İsteğe Bağlı):</strong>
        <input id="jwtToken" type="text" placeholder="POST /api/auth/token ile alınan accessToken değerini buraya yapıştırın (veya aktif tarayıcı Cookie oturumu otomatik kullanılır)" />
        <button onclick="saveToken()">Uygula</button>
        <button class="clear" onclick="clearToken()">Temizle</button>
        <small id="jwtStatus"></small>
    </div>
    <div id="swagger-ui"></div>
    <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
    <script>
        const storageKey = 'vetclinic_swagger_jwt';
        const input = document.getElementById('jwtToken');
        const status = document.getElementById('jwtStatus');

        function updateStatus() {
            const val = localStorage.getItem(storageKey);
            input.value = val || '';
            status.textContent = val ? 'Bearer token aktif' : 'Aktif oturum Cookie kullanılıyor';
        }
        function saveToken() {
            const val = input.value.trim().replace(/^Bearer\s+/i, '');
            if (val) localStorage.setItem(storageKey, val);
            updateStatus();
        }
        function clearToken() {
            localStorage.removeItem(storageKey);
            updateStatus();
        }
        updateStatus();

        window.onload = () => {
            SwaggerUIBundle({
                url: '/openapi/v1.json',
                dom_id: '#swagger-ui',
                requestInterceptor: (req) => {
                    req.credentials = 'include';
                    const token = localStorage.getItem(storageKey);
                    if (token) {
                        req.headers['Authorization'] = 'Bearer ' + token;
                    }
                    return req;
                }
            });
        };
    </script>
</body>
</html>
""", "text/html; charset=utf-8"));

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();