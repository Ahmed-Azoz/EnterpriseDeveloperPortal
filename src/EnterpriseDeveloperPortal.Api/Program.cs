using Asp.Versioning;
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

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateBootstrapLogger();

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

    // HttpContext / current-user
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<EnterpriseDeveloperPortal.Application.Common.Interfaces.ICurrentUserService,
                                EnterpriseDeveloperPortal.Api.Services.CurrentUserService>();

    // ── JWT — validate secret at startup; never read from a committed file ──────
    var jwtSection = builder.Configuration.GetSection("Jwt");
    var secret     = jwtSection["Secret"];
    const int MinimumSecretLength = 32;

    if (string.IsNullOrWhiteSpace(secret) || secret.Length < MinimumSecretLength)
        throw new InvalidOperationException(
            $"JWT signing secret is missing or too short (minimum {MinimumSecretLength} characters). " +
            "Configure 'Jwt__Secret' as an environment variable or Replit Secret — never in appsettings.json.");

    var issuer   = jwtSection["Issuer"]   ?? "EnterprisePortal";
    var audience = jwtSection["Audience"] ?? "EnterprisePortalClient";

    builder.Services.Configure<EnterpriseDeveloperPortal.Api.Security.JwtSettings>(jwtSection);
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

    app.UseHttpsRedirection();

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
