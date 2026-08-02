using EnterpriseDeveloperPortal.Application;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure;
using EnterpriseDeveloperPortal.Web.Services;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// MVC + Razor views
builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

// HttpContextAccessor — required by CurrentUserService (reads claims from HttpContext)
builder.Services.AddHttpContextAccessor();

// Application and Infrastructure layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ── Presentation-layer services (not in Infrastructure — they read from HttpContext) ──
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ITokenService, JwtService>();

// ── Authentication (JWT + Cookie fallback) ────────────────────────────────────
var jwtSection = builder.Configuration.GetSection("Jwt");
// Prefer the Jwt__Secret env-var; fall back to the config section key.
// The secret must never come from a committed file — require it to be injected at deploy time.
var secret = jwtSection["Secret"];
const int MinimumSecretLength = 32;
if (string.IsNullOrWhiteSpace(secret) || secret.Length < MinimumSecretLength)
    throw new InvalidOperationException(
        $"JWT signing secret is missing or too short (minimum {MinimumSecretLength} characters). " +
        "Configure 'Jwt__Secret' as an environment variable or Replit Secret — never in appsettings.json.");
var issuer   = jwtSection["Issuer"]   ?? "EnterprisePortal";
var audience = jwtSection["Audience"] ?? "EnterprisePortalClient";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme    = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer           = true,
        ValidateAudience         = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer              = issuer,
        ValidAudience            = audience,
        IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
    };
})
.AddCookie("Cookies");

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireClaim("role", "Admin"));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name:    "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name:    "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
