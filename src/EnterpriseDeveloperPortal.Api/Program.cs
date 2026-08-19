using Asp.Versioning;
using Microsoft.AspNetCore.DataProtection;
using EnterpriseDeveloperPortal.Api.Extensions;
using EnterpriseDeveloperPortal.Application;
using EnterpriseDeveloperPortal.Infrastructure;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.IO.Compression;
using System.Text;

// Uses CreateLogger() (not CreateBootstrapLogger()) so the logger is not frozen;
// CreateBootstrapLogger() would throw "The logger is already frozen" when
// WebApplicationFactory re-runs Program for integration tests.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Starting EnterpriseDeveloperPortal.Api");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    builder.Services
        .AddApplication()
        .AddInfrastructure(builder.Configuration);

    // API infrastructure (versioning + Swagger)
    builder.Services.AddApiServices();

    // Response compression
    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
        options.Providers.Add<GzipCompressionProvider>();
    });
    builder.Services.Configure<GzipCompressionProviderOptions>(opts => opts.Level = CompressionLevel.Fastest);

    // CORS — origins are configurable via "Cors:AllowedOrigins"; defaults to deny-all in production
    var allowedOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>() ?? Array.Empty<string>();

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Default", policy =>
        {
            if (builder.Environment.IsDevelopment())
            {
                // Permissive for local development only
                policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
            }
            else if (allowedOrigins.Length > 0)
            {
                policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader();
            }
            else
            {
                policy.SetIsOriginAllowed(_ => false);
            }
        });
    });

    // ── Data Protection ───────────────────────────────────────────────────────
    // Persist keys to disk so JWT signing cookies / auth cookies remain valid
    // across restarts.  Both Web and Api share the same application name so
    // tokens issued by one are accepted by the other.
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(
            new System.IO.DirectoryInfo(
                Path.Combine(builder.Environment.ContentRootPath, ".dp-keys")))
        .SetApplicationName("EnterpriseDeveloperPortal");

    // Health checks — base registration; the real, per-database probes (MainDb, IdentityDb)
    // are registered by AddInfrastructure() above. AddHealthChecks() is idempotent, so
    // calling it again here is safe and keeps this file resilient if AddInfrastructure
    // changes in the future.
    builder.Services.AddHealthChecks();

    // HttpContext / current-user
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<EnterpriseDeveloperPortal.Application.Common.Interfaces.ICurrentUserService,
                                EnterpriseDeveloperPortal.Api.Services.CurrentUserService>();

    // ── JWT — validate secret at startup ─────────────────────────────────────
    // Prefer the Jwt__Secret env-var (injected via Replit Secrets at deploy time).
    // Falls back to the appsettings.json value, then to a dev-only hardcoded value
    // so the API starts in local/Replit development without requiring the secret
    // to be configured.  A real secret must be injected in production.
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

    builder.Services.Configure<EnterpriseDeveloperPortal.Api.Security.JwtSettings>(jwtSection);
    // PostConfigure ensures JwtService (signing) and AddJwtBearer (validation) use the
    // same resolved secret — critical when the env-var or appsettings fallback is used.
    builder.Services.PostConfigure<EnterpriseDeveloperPortal.Api.Security.JwtSettings>(
        settings => settings.Secret = secret);
    builder.Services.AddScoped<EnterpriseDeveloperPortal.Application.Common.Interfaces.ITokenService,
                                EnterpriseDeveloperPortal.Api.Security.JwtService>();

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
    });

    // AdminOnly policy: mirrors the Web project so tokens are interpreted consistently.
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    });

    var app = builder.Build();

    // Enable Swagger in development only
    if (app.Environment.IsDevelopment())
    {
        app.UseSwaggerConfiguration();
    }

    // Global exception handler — must be first in pipeline
    app.UseMiddleware<EnterpriseDeveloperPortal.Api.Middleware.GlobalExceptionMiddleware>();

    // Response compression
    app.UseResponseCompression();

    // Serilog request logging
    app.UseSerilogRequestLogging();

    // Custom request-duration logging
    app.UseMiddleware<EnterpriseDeveloperPortal.Api.Middleware.RequestLoggingMiddleware>();

    // HTTPS redirect — production only; Replit's reverse proxy terminates TLS at the edge
    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }

    app.UseCors("Default");

    // Authentication MUST come before Authorization
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });

    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false
    });

    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    });

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "EnterpriseDeveloperPortal.Api terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
