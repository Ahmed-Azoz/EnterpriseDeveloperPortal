using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ── Deterministic test credentials (fixture only — never used in production) ──
const string ValidBearerToken = "e2e-test-bearer-token-12345";
const string ValidBasicUsername = "e2e-user";
const string ValidBasicPassword = "e2e-pass-2025";
const string ValidApiKeyHeaderName = "X-Api-Key";
const string ValidApiKeyValue = "e2e-api-key-abcdef123456";
const string ValidClientId = "e2e-client";
const string ValidClientSecret = "e2e-client-secret-2025";

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EnterpriseDeveloperPortal Test API",
        Version = "v1",
        Description = "Deterministic test fixture API used by Playwright E2E tests to exercise API connection, discovery, and authorization flows."
    });
});

builder.Services
    .AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, TestBearerHandler>("TestBearer", _ => { })
    .AddScheme<AuthenticationSchemeOptions, TestBasicHandler>("TestBasic", _ => { })
    .AddScheme<AuthenticationSchemeOptions, TestApiKeyHandler>("TestApiKey", _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("TestBearerPolicy", p => p.AddAuthenticationSchemes("TestBearer").RequireAuthenticatedUser());
    options.AddPolicy("TestBasicPolicy", p => p.AddAuthenticationSchemes("TestBasic").RequireAuthenticatedUser());
    options.AddPolicy("TestApiKeyPolicy", p => p.AddAuthenticationSchemes("TestApiKey").RequireAuthenticatedUser());
});

// Allow the E2E browser test to call this fixture directly from the Web app's origin
// (e.g. exercising the /connect/token client-credentials exchange via a page-context fetch).
// Fixture-only; never used in production.
const string E2ECorsPolicy = "E2ECorsPolicy";
builder.Services.AddCors(options =>
{
    options.AddPolicy(E2ECorsPolicy, policy => policy
        .AllowAnyOrigin()
        .AllowAnyMethod()
        .AllowAnyHeader());
});

var app = builder.Build();

app.UseCors(E2ECorsPolicy);

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Test API v1"));

app.UseAuthentication();
app.UseAuthorization();

// ── Deterministic in-memory order data ──────────────────────────────────
var orders = new List<Order>
{
    new(1, "ORD-1001", "Contoso Ltd", 249.99m, "Shipped"),
    new(2, "ORD-1002", "Fabrikam Inc", 89.50m, "Pending"),
    new(3, "ORD-1003", "Northwind Traders", 1499.00m, "Delivered"),
};
var nextId = 4;

// ── Public (None auth) endpoints ─────────────────────────────────────────
app.MapGet("/api/orders", () => Results.Ok(orders)).WithName("GetOrders");

app.MapGet("/api/orders/{id:int}", (int id) =>
{
    var order = orders.FirstOrDefault(o => o.Id == id);
    return order is null ? Results.NotFound() : Results.Ok(order);
}).WithName("GetOrderById");

app.MapPost("/api/orders", (CreateOrderRequest req) =>
{
    var order = new Order(nextId++, req.OrderNumber, req.Customer, req.Amount, "Pending");
    orders.Add(order);
    return Results.Created($"/api/orders/{order.Id}", order);
}).WithName("CreateOrder");

app.MapDelete("/api/orders/{id:int}", (int id) =>
{
    var order = orders.FirstOrDefault(o => o.Id == id);
    if (order is null) return Results.NotFound();
    orders.Remove(order);
    return Results.NoContent();
}).WithName("DeleteOrder");

// ── Auth-mode-specific secured endpoints (used to test Bearer/Basic/ApiKey) ──
app.MapGet("/api/secure/bearer/orders", () => Results.Ok(orders))
    .RequireAuthorization("TestBearerPolicy")
    .WithName("GetOrdersBearerSecured");

app.MapGet("/api/secure/basic/orders", () => Results.Ok(orders))
    .RequireAuthorization("TestBasicPolicy")
    .WithName("GetOrdersBasicSecured");

app.MapGet("/api/secure/apikey/orders", () => Results.Ok(orders))
    .RequireAuthorization("TestApiKeyPolicy")
    .WithName("GetOrdersApiKeySecured");

// ── Deterministic OAuth2 Client Credentials token endpoint ──────────────
// Verifies backward-compatible ClientCredentials support: exchanges the fixed
// client_id/client_secret for the same static Bearer token the TestBearer
// handler accepts, so the same secured endpoint can be used to prove the flow.
app.MapPost("/connect/token", async (HttpRequest request) =>
{
    var form = await request.ReadFormAsync();
    var grantType = form["grant_type"].ToString();
    var clientId = form["client_id"].ToString();
    var clientSecret = form["client_secret"].ToString();

    if (grantType != "client_credentials")
        return Results.BadRequest(new { error = "unsupported_grant_type" });

    if (clientId != ValidClientId || clientSecret != ValidClientSecret)
        return Results.Json(new { error = "invalid_client" }, statusCode: StatusCodes.Status401Unauthorized);

    return Results.Ok(new
    {
        access_token = ValidBearerToken,
        token_type = "Bearer",
        expires_in = 3600
    });
}).WithName("ClientCredentialsToken");

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).WithName("Health");

app.Run();

// ── Authentication handlers (deterministic, fixture-only) ────────────────

sealed class TestBearerHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestBearerHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            return Task.FromResult(AuthenticateResult.Fail("Missing Authorization header."));

        if (!AuthenticationHeaderValue.TryParse(authHeader.ToString(), out var header) ||
            !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrEmpty(header.Parameter))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid Bearer header."));
        }

        if (header.Parameter != "e2e-test-bearer-token-12345")
            return Task.FromResult(AuthenticateResult.Fail("Invalid bearer token."));

        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "e2e-bearer-client") }, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

sealed class TestBasicHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestBasicHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            return Task.FromResult(AuthenticateResult.Fail("Missing Authorization header."));

        if (!AuthenticationHeaderValue.TryParse(authHeader.ToString(), out var header) ||
            !string.Equals(header.Scheme, "Basic", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrEmpty(header.Parameter))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid Basic header."));
        }

        string decoded;
        try
        {
            decoded = Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter));
        }
        catch (FormatException)
        {
            return Task.FromResult(AuthenticateResult.Fail("Malformed Basic credentials."));
        }

        var parts = decoded.Split(':', 2);
        if (parts.Length != 2 || parts[0] != "e2e-user" || parts[1] != "e2e-pass-2025")
            return Task.FromResult(AuthenticateResult.Fail("Invalid username or password."));

        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, parts[0]) }, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

sealed class TestApiKeyHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestApiKeyHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Api-Key", out var apiKey) || string.IsNullOrEmpty(apiKey))
            return Task.FromResult(AuthenticateResult.Fail("Missing X-Api-Key header."));

        if (apiKey.ToString() != "e2e-api-key-abcdef123456")
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));

        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "e2e-apikey-client") }, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

record Order(int Id, string OrderNumber, string Customer, decimal Amount, string Status);
record CreateOrderRequest(string OrderNumber, string Customer, decimal Amount);

/// <summary>Exposed for WebApplicationFactory-style hosting from the E2E test project, if needed.</summary>
public partial class Program { }
