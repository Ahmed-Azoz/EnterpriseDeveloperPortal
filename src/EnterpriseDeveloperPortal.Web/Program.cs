using EnterpriseDeveloperPortal.Application;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure;
using EnterpriseDeveloperPortal.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ── Antiforgery ──────────────────────────────────────────────────────────────
// Uses the double-submit cookie pattern; JS reads the XSRF-TOKEN cookie value
// from the meta tag injected by _Layout.cshtml and sends it as X-XSRF-TOKEN.
builder.Services.AddAntiforgery(opts =>
{
    opts.HeaderName                = "X-XSRF-TOKEN";
    opts.Cookie.Name               = "XSRF-TOKEN";
    opts.Cookie.HttpOnly           = false;   // JS must be able to read it
    opts.Cookie.SameSite           = SameSiteMode.Strict;
    opts.Cookie.SecurePolicy       = CookieSecurePolicy.SameAsRequest;
});

// MVC + Razor views — AutoValidateAntiforgeryTokenAttribute applied globally.
// All browser mutation paths must include the X-XSRF-TOKEN header (injected by _Layout.cshtml
// and read via adminFetch() / explicit header on raw fetch calls). No endpoint bypasses this.
builder.Services.AddControllersWithViews(opts =>
{
    opts.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
}).AddRazorRuntimeCompilation();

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
        ValidateLifetime         = true,
        ValidIssuer              = issuer,
        ValidAudience            = audience,
        IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
    };
})
.AddCookie("Cookies");

// ── Authorization ─────────────────────────────────────────────────────────────
// AdminOnly: requires the "Admin" role claim emitted by JwtService when the
// calling user has the "Admin" permission. Applied to AdministrationController
// and any other admin-surface controllers.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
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

// Expose Program to test projects so WebApplicationFactory<Program> can be used in
// integration tests without needing InternalsVisibleTo configuration.
public partial class Program { }
