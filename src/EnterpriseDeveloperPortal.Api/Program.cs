using Asp.Versioning;
using EnterpriseDeveloperPortal.Api.Extensions;
using EnterpriseDeveloperPortal.Api.Middleware;
using EnterpriseDeveloperPortal.Application;
using EnterpriseDeveloperPortal.Infrastructure;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.ResponseCompression;
using Serilog;
using System.IO.Compression;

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
    // Also add MVC views for the new Web project if referenced
    builder.Services.AddRazorPages();

    builder.Services
        .AddApplication()
        .AddInfrastructure(builder.Configuration);

    // API infrastructure
    builder.Services.AddApiServices();

    // Response compression
    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
        options.Providers.Add<GzipCompressionProvider>();
    });
    builder.Services.Configure<GzipCompressionProviderOptions>(opts => opts.Level = CompressionLevel.Fastest);

    // CORS
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Default", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
    });

    // Current user and authentication
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<EnterpriseDeveloperPortal.Application.Common.Interfaces.ICurrentUserService, EnterpriseDeveloperPortal.Api.Services.CurrentUserService>();

    // JWT settings and token service
    builder.Services.Configure<EnterpriseDeveloperPortal.Api.Security.JwtSettings>(builder.Configuration.GetSection("Jwt"));
    builder.Services.AddScoped<EnterpriseDeveloperPortal.Application.Common.Interfaces.ITokenService, EnterpriseDeveloperPortal.Api.Security.JwtService>();

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    }).AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt").Get<EnterpriseDeveloperPortal.Api.Security.JwtSettings>();
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwt.Secret))
        };
    });

    var app = builder.Build();

    // Enable Swagger in development only
    if (app.Environment.IsDevelopment())
    {
        app.UseSwaggerConfiguration();
    }

    // Global exception handler
    app.UseMiddleware<GlobalExceptionMiddleware>();

    // Response compression
    app.UseResponseCompression();

    // Serilog request logging (keeps detailed request logs)
    app.UseSerilogRequestLogging();

    // Custom request logging middleware (measures duration)
    app.UseMiddleware<RequestLoggingMiddleware>();

    app.UseHttpsRedirection();

    app.UseCors("Default");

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
