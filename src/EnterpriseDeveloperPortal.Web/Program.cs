using EnterpriseDeveloperPortal.Application;
using Microsoft.AspNetCore.DataProtection;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure;
using EnterpriseDeveloperPortal.Web.Services;
using EnterpriseDeveloperPortal.Web.ViewModels;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Text;

// ── Bootstrap logger (active before DI is available) ─────────────────────────
// Uses CreateLogger() (not CreateBootstrapLogger()) so a ReloadableLogger is NOT
// created; CreateBootstrapLogger() would be frozen on first host startup and then
// throw "The logger is already frozen" when WebApplicationFactory re-runs Program
// for integration tests.  The DI-configured pipeline (UseSerilog below) takes over
// once the host is built.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

try
{
    Log.Information("Starting EnterpriseDeveloperPortal.Web");

    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog ───────────────────────────────────────────────────────────────
    // Full pipeline is read from the Serilog section of appsettings.json.
    // Microsoft.Hosting.Lifetime is explicitly allowed at Information so that
    // "Now listening on..." appears even though other Microsoft.* are at Warning.
    builder.Host.UseSerilog((context, services, cfg) => cfg
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithThreadId());

    // ── Antiforgery ──────────────────────────────────────────────────────────
    // Uses the double-submit cookie pattern; JS reads the XSRF-TOKEN cookie value
    // from the meta tag injected by _Layout.cshtml and sends it as X-XSRF-TOKEN.
    builder.Services.AddAntiforgery(opts =>
    {
        opts.HeaderName          = "X-XSRF-TOKEN";
        opts.Cookie.Name         = "XSRF-TOKEN";
        opts.Cookie.HttpOnly     = false;   // JS must be able to read it
        opts.Cookie.SameSite     = SameSiteMode.Strict;
        opts.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

    // MVC + Razor views — AutoValidateAntiforgeryTokenAttribute applied globally.
    // All browser mutation paths must include the X-XSRF-TOKEN header (injected by _Layout.cshtml
    // and read via adminFetch() / explicit header on raw fetch calls). No endpoint bypasses this.
    builder.Services.AddControllersWithViews(opts =>
    {
        opts.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    }).AddRazorRuntimeCompilation();

    // ── Data Protection ───────────────────────────────────────────────────────
    // Persist keys to disk so XSRF tokens and auth cookies remain valid across
    // restarts.  Without this, every restart regenerates the key ring and
    // invalidates all in-flight antiforgery tokens / cookies.
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(
            new System.IO.DirectoryInfo(
                Path.Combine(builder.Environment.ContentRootPath, ".dp-keys")))
        .SetApplicationName("EnterpriseDeveloperPortal");

    // HttpContextAccessor — required by CurrentUserService (reads claims from HttpContext)
    builder.Services.AddHttpContextAccessor();

    // Application and Infrastructure layers
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // ── Hosted background services (Sprint 4) ─────────────────────────────────
    builder.Services.AddHostedService<EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted.SwaggerCacheRefreshHostedService>();
    builder.Services.AddHostedService<EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted.ResourceSyncHostedService>();
    builder.Services.AddHostedService<EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted.ConnectionHealthHostedService>();
    builder.Services.AddHostedService<EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted.ApiHealthHostedService>();
    builder.Services.AddHostedService<EnterpriseDeveloperPortal.Infrastructure.BackgroundJobs.Hosted.CacheCleanupHostedService>();

    // ── Presentation-layer services (not in Infrastructure — they read from HttpContext) ──
    builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
    builder.Services.AddScoped<ITokenService, JwtService>();

    // ── JWT secret ────────────────────────────────────────────────────────────
    // Prefer the Jwt__Secret env-var (injected via Replit Secrets at deploy time).
    // Falls back to the appsettings.json value for local development only.
    // The secret must be at least 32 characters to ensure sufficient key entropy.
    var jwtSection = builder.Configuration.GetSection("Jwt");
    var secret =
        Environment.GetEnvironmentVariable("Jwt__Secret")
        ?? jwtSection["Secret"]
        ?? "MySuperSecureSecretKeyForEnterprisePortal2026!";

    const int MinimumSecretLength = 32;
    if (secret.Length < MinimumSecretLength)
        throw new InvalidOperationException(
            $"JWT signing secret must be at least {MinimumSecretLength} characters.");

    var issuer   = jwtSection["Issuer"]   ?? "EnterprisePortal";
    var audience = jwtSection["Audience"] ?? "EnterprisePortalClient";

    // ── Authentication ────────────────────────────────────────────────────────
    // DefaultScheme = Cookie so that browser requests challenged by [Authorize]
    // receive a 302 redirect to /Account/Login instead of a bare 401.
    // JWT Bearer is also registered so API-facing controllers (and Ajax calls
    // that send an Authorization: Bearer … header) can use it explicitly via
    // [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)].
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme    = Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultSignInScheme       = Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        options.LoginPath          = "/Account/Login";
        options.AccessDeniedPath   = "/Account/AccessDenied";
        options.ExpireTimeSpan     = TimeSpan.FromHours(8);
        options.SlidingExpiration  = true;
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
    });

    // ── Authorization ─────────────────────────────────────────────────────────
    // AdminOnly: requires the "Admin" role claim emitted by JwtService when the
    // calling user has the "Admin" permission. Applied to AdministrationController
    // and any other admin-surface controllers.
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    });

    // Ensures unauthenticated browser page requests (e.g. GET /permissions, GET /projects)
    // are redirected to /Account/Login instead of receiving a bare 401 — see
    // BrowserRedirectAuthorizationMiddlewareResultHandler for the full rationale. API/Ajax
    // callers and authenticated-but-forbidden (AdminOnly) requests are unaffected.
    builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler,
        EnterpriseDeveloperPortal.Web.Services.BrowserRedirectAuthorizationMiddlewareResultHandler>();

    var app = builder.Build();

    // ── Identity seeding ──────────────────────────────────────────────────────
    // Applies pending Identity migrations and creates the default admin account.
    // Failures are caught and logged as warnings — the app continues running.
    await EnterpriseDeveloperPortal.Infrastructure.Authentication.IdentitySeeder
        .SeedAsync(app.Services);

    // ── Exception handling ────────────────────────────────────────────────────
    if (!app.Environment.IsDevelopment())
    {
        // Structured exception handler: logs the unhandled exception at LogError with the
        // request's TraceIdentifier, then redirects the user to the Error page which
        // surfaces only the correlation ID (never the stack trace).
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exFeature = context.Features.Get<IExceptionHandlerFeature>();
                var traceId   = context.TraceIdentifier;

                if (exFeature?.Error is { } ex)
                {
                    var logger = context.RequestServices
                        .GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex,
                        "Unhandled exception for request {TraceId}", traceId);
                }

                // AJAX/JSON API endpoints (e.g. the API Explorer's fetch() calls) must never
                // receive an HTML redirect on unhandled exception - the client expects JSON
                // and a redirect response breaks response.json() parsing client-side, which
                // then surfaces as an unrelated/generic client-side error. Detect these
                // requests (XHR marker header or an Accept header that prefers JSON) and
                // return a JSON error body with the correlation ID instead of redirecting.
                var isAjaxOrJsonRequest =
                    string.Equals(context.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase) ||
                    (context.Request.Headers.Accept.Count > 0 &&
                     context.Request.Headers.Accept.Any(a => a is not null &&
                         a.Contains("application/json", StringComparison.OrdinalIgnoreCase) &&
                         !a.Contains("text/html", StringComparison.OrdinalIgnoreCase)));

                if (isAjaxOrJsonRequest)
                {
                    context.Response.StatusCode  = StatusCodes.Status500InternalServerError;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new
                    {
                        error   = "An unexpected error occurred while processing your request.",
                        traceId,
                    });
                    return;
                }

                context.Response.Redirect(
                    $"/Home/Error?traceId={Uri.EscapeDataString(traceId)}");
                await Task.CompletedTask;
            });
        });

        // HTTPS Strict-Transport-Security — production only; in development and
        // Replit's reverse-proxy environment TLS is terminated at the edge.
        app.UseHsts();
        // Prevent browser Back from restoring authenticated pages after logout.
    // OnStarting fires after auth runs so User.Identity is already populated.
    app.Use(async (context, next) =>
    {
        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey("Cache-Control"))
                context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            if (!context.Response.Headers.ContainsKey("Pragma"))
                context.Response.Headers["Pragma"] = "no-cache";
            return Task.CompletedTask;
        });
        await next();
    });

    app.UseHttpsRedirection();
    }

    app.UseStaticFiles();

    // Request logging middleware — writes one structured log entry per HTTP request
    // with method, path, status code, and elapsed time.
    app.UseSerilogRequestLogging();

    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllerRoute(
        name:    "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

    app.MapControllerRoute(
        name:    "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    // ── Health endpoints ─────────────────────────────────────────────────────────
    // Liveness: only confirms the process itself is up and responding — no health
    // check (e.g. a database probe) runs, so a downstream outage never fails liveness
    // and triggers an unnecessary container/process restart.
    app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = _ => false
    });

    // Readiness: runs every check tagged "ready" (currently the database probes).
    // If any required dependency is unavailable, the endpoint reports non-2xx so
    // load balancers/orchestrators stop routing traffic to this instance.
    app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    });

    app.Run();
}
catch (Exception ex)
    when (ex is not HostAbortedException
          && ex.GetType().Name is not "StopTheHostException")
{
    // Rethrow after logging so WebApplicationFactory<Program> can propagate
    // startup failures correctly — swallowing here would cause the factory to
    // report "entry point exited without ever building an IHost".
    Log.Fatal(ex, "EnterpriseDeveloperPortal.Web terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Expose Program to test projects so WebApplicationFactory<Program> can be used in
// integration tests without needing InternalsVisibleTo configuration.
public partial class Program { }
