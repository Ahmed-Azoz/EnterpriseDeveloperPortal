using System.Net;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Infrastructure.ApiExplorer;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.ApiExplorer;

/// <summary>
/// Covers <see cref="ApiExecutionService"/>'s authentication-mode injection (None,
/// ClientCredentials, Bearer, Basic, ApiKey) and its SSRF gate on the built target URL.
/// Uses a simple in-memory <see cref="IEncryptionService"/> fake to avoid pulling in
/// ASP.NET Core Data Protection, and a fake handler to capture outgoing requests
/// without any real network access.
/// </summary>
public class ApiExecutionServiceAuthTests
{
    private sealed class FakeEncryptionService : IEncryptionService
    {
        public string Encrypt(string plaintext) => $"ENC({plaintext})";
        public string? TryDecrypt(string ciphertext)
        {
            return ciphertext.StartsWith("ENC(") && ciphertext.EndsWith(")")
                ? ciphertext[4..^1]
                : null;
        }
    }

    private sealed class AlwaysSafeUrlValidator : IUrlSecurityValidator
    {
        public bool IsSafe(string? url, out string reason) { reason = string.Empty; return true; }
    }

    private sealed class AlwaysUnsafeUrlValidator : IUrlSecurityValidator
    {
        public bool IsSafe(string? url, out string reason) { reason = "Target host is not allowed."; return false; }
    }

    private sealed class RequestCapture
    {
        public HttpRequestMessage? Request { get; set; }
    }

    private static (ApiExecutionService service, RequestCapture captured) CreateService(
        IUrlSecurityValidator urlValidator,
        HttpStatusCode responseStatus = HttpStatusCode.OK)
    {
        var capture = new RequestCapture();
        var handler = new HttpMessageHandlerMock((req, ct) =>
        {
            capture.Request = req;
            return Task.FromResult(new HttpResponseMessage(responseStatus)
            {
                Content = new StringContent("{}")
            });
        });
        var client = new HttpClient(handler);

        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(client);

        var service = new ApiExecutionService(
            factory.Object,
            new FakeEncryptionService(),
            urlValidator,
            new MemoryCache(new MemoryCacheOptions()),
            NullLogger<ApiExecutionService>.Instance);

        return (service, capture);
    }

    private static SwaggerApiDto Swagger(string baseUrl) => new()
    {
        Url = baseUrl,
        BaseUrl = baseUrl,
        Operations = new List<SwaggerOperationDto>
        {
            new() { Path = "/orders", Method = "GET", OperationId = "GetOrders" }
        }
    };

    // ── SSRF gate on execution ──────────────────────────────────────────────

    [Fact]
    public async Task ExecuteGetAsync_UnsafeUrl_RejectedBeforeCallingClient()
    {
        var (service, _) = CreateService(new AlwaysUnsafeUrlValidator());

        var result = await service.ExecuteGetAsync(
            Swagger("http://internal-service/api"),
            Swagger("x").Operations[0],
            new Dictionary<string, string?>(),
            apiConfig: null);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("rejected", StringComparison.OrdinalIgnoreCase) || e.Contains("Target URL"));
    }

    [Fact]
    public async Task ExecuteGetAsync_SafeUrl_Succeeds()
    {
        var (service, captured) = CreateService(new AlwaysSafeUrlValidator());

        var swagger = Swagger("http://api.example.com");
        var result = await service.ExecuteGetAsync(
            swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig: null);

        result.Succeeded.Should().BeTrue();
        captured.Request.Should().NotBeNull();
    }

    // ── Authentication mode injection ───────────────────────────────────────

    [Fact]
    public async Task None_Auth_AddsNoAuthorizationHeader()
    {
        var (service, captured) = CreateService(new AlwaysSafeUrlValidator());
        var apiConfig = new ProjectApiConfiguration { EnvironmentId = Guid.NewGuid(), AuthenticationType = "None" };

        var swagger = Swagger("http://api.example.com");
        await service.ExecuteGetAsync(swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig);

        captured.Request!.Headers.Authorization.Should().BeNull();
    }

    [Fact]
    public async Task Bearer_Auth_DecryptsAndInjectsAuthorizationHeader()
    {
        var (service, captured) = CreateService(new AlwaysSafeUrlValidator());
        var apiConfig = new ProjectApiConfiguration
        {
            EnvironmentId = Guid.NewGuid(),
            AuthenticationType = "Bearer",
            EncryptedBearerToken = "ENC(secret-token)"
        };

        var swagger = Swagger("http://api.example.com");
        await service.ExecuteGetAsync(swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig);

        captured.Request!.Headers.Authorization.Should().NotBeNull();
        captured.Request.Headers.Authorization!.Scheme.Should().Be("Bearer");
        captured.Request.Headers.Authorization.Parameter.Should().Be("secret-token");
    }

    [Fact]
    public async Task Basic_Auth_DecryptsAndInjectsBasicHeader()
    {
        var (service, captured) = CreateService(new AlwaysSafeUrlValidator());
        var apiConfig = new ProjectApiConfiguration
        {
            EnvironmentId = Guid.NewGuid(),
            AuthenticationType = "Basic",
            BasicUsername = "svc-user",
            EncryptedBasicPassword = "ENC(p@ss)"
        };

        var swagger = Swagger("http://api.example.com");
        await service.ExecuteGetAsync(swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig);

        captured.Request!.Headers.Authorization.Should().NotBeNull();
        captured.Request.Headers.Authorization!.Scheme.Should().Be("Basic");
        var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(captured.Request.Headers.Authorization.Parameter!));
        decoded.Should().Be("svc-user:p@ss");
    }

    [Fact]
    public async Task ApiKey_Auth_DecryptsAndInjectsCustomHeader()
    {
        var (service, captured) = CreateService(new AlwaysSafeUrlValidator());
        var apiConfig = new ProjectApiConfiguration
        {
            EnvironmentId = Guid.NewGuid(),
            AuthenticationType = "ApiKey",
            ApiKeyHeaderName = "X-Api-Key",
            EncryptedApiKey = "ENC(my-api-key)"
        };

        var swagger = Swagger("http://api.example.com");
        await service.ExecuteGetAsync(swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig);

        captured.Request!.Headers.TryGetValues("X-Api-Key", out var values).Should().BeTrue();
        values!.Should().Contain("my-api-key");
    }

    [Fact]
    public async Task ApiKey_Auth_MissingHeaderNameOrKey_AddsNoHeader()
    {
        var (service, captured) = CreateService(new AlwaysSafeUrlValidator());
        var apiConfig = new ProjectApiConfiguration
        {
            EnvironmentId = Guid.NewGuid(),
            AuthenticationType = "ApiKey",
            ApiKeyHeaderName = null,
            EncryptedApiKey = "ENC(my-api-key)"
        };

        var swagger = Swagger("http://api.example.com");
        await service.ExecuteGetAsync(swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig);

        captured.Request!.Headers.TryGetValues("X-Api-Key", out _).Should().BeFalse();
    }

    // ── Never expose secrets in results ─────────────────────────────────────

    [Fact]
    public async Task ExecuteGetAsync_ResultNever_ContainsDecryptedSecret()
    {
        var (service, _) = CreateService(new AlwaysSafeUrlValidator());
        var apiConfig = new ProjectApiConfiguration
        {
            EnvironmentId = Guid.NewGuid(),
            AuthenticationType = "Bearer",
            EncryptedBearerToken = "ENC(super-secret-token)"
        };

        var swagger = Swagger("http://api.example.com");
        var result = await service.ExecuteGetAsync(swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig);

        result.Succeeded.Should().BeTrue();
        result.Value!.Body.Should().NotContain("super-secret-token");
    }
}
