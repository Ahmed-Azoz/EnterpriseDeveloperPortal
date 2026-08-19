using System.Net;
using System.Reflection;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.ApiExplorer;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.ApiExplorer;

/// <summary>
/// Covers <see cref="ApiExecutionService"/>'s URL construction: resolved "servers" base URL
/// usage (never the OpenAPI document URL), path-parameter substitution, query-parameter
/// appending, and HTTP-method selection.
/// </summary>
public class ApiExecutionServiceUrlTests
{
    private static string InvokeBuildUrl(string baseUrl, SwaggerOperationDto operation, Dictionary<string, string?> query)
    {
        var method = typeof(ApiExecutionService).GetMethod(
            "BuildUrl", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        var result = method!.Invoke(null, new object[] { baseUrl, operation, query });
        return (string)result!;
    }

    [Theory]
    [InlineData("http://localhost:5001", "/api/v1/Health", "http://localhost:5001/api/v1/Health")]
    [InlineData("http://localhost:5001/", "/api/v1/Health", "http://localhost:5001/api/v1/Health")]
    [InlineData("http://localhost:5001", "api/v1/Health", "http://localhost:5001/api/v1/Health")]
    [InlineData("http://localhost:5001/", "api/v1/Health", "http://localhost:5001/api/v1/Health")]
    public void BuildUrl_HandlesAllBaseAndPathSlashCombinations(string baseUrl, string path, string expected)
    {
        var operation = new SwaggerOperationDto { Path = path, Method = "GET", OperationId = "op" };
        var url = InvokeBuildUrl(baseUrl, operation, new Dictionary<string, string?>());
        url.Should().Be(expected);
    }

    [Fact]
    public void BuildUrl_AppendsQueryParameters()
    {
        var query = new Dictionary<string, string?>
        {
            ["id"] = "123",
            ["name"] = "abc",
        };

        var operation = new SwaggerOperationDto { Path = "/api/v1/Test", Method = "GET", OperationId = "op" };
        var url = InvokeBuildUrl("http://localhost:5001", operation, query);

        url.Should().Be("http://localhost:5001/api/v1/Test?id=123&name=abc");
    }

    [Fact]
    public void BuildUrl_SubstitutesPathParameter_NotAsQuery()
    {
        var operation = new SwaggerOperationDto
        {
            Path = "/pet/{petId}", Method = "GET", OperationId = "getPetById",
            Parameters = new List<SwaggerParameterDto>
            {
                new() { Name = "petId", In = "path", Required = true, Type = "integer" }
            }
        };

        var url = InvokeBuildUrl(
            "https://petstore3.swagger.io/api/v3", operation,
            new Dictionary<string, string?> { ["petId"] = "42" });

        url.Should().Be("https://petstore3.swagger.io/api/v3/pet/42");
    }

    [Fact]
    public void BuildUrl_RelativeServerResolved_NeverUsesOpenApiDocumentUrl()
    {
        // BaseUrl here represents the already-resolved "servers" value
        // (never the raw openapi.json document URL).
        var operation = new SwaggerOperationDto { Path = "/pet/findByStatus", Method = "GET", OperationId = "findPetsByStatus" };

        var url = InvokeBuildUrl("https://petstore3.swagger.io/api/v3", operation, new Dictionary<string, string?>());

        url.Should().Be("https://petstore3.swagger.io/api/v3/pet/findByStatus");
        url.Should().NotContain("openapi.json");
    }

    // ── End-to-end HTTP execution tests (verifies real HttpClient request formation) ──

    private sealed class NoopEncryptionService : IEncryptionService
    {
        public string Encrypt(string plaintext) => plaintext;
        public string? TryDecrypt(string ciphertext) => ciphertext;
    }

    private sealed class AlwaysSafeUrlValidator : IUrlSecurityValidator
    {
        public bool IsSafe(string? url, out string reason) { reason = string.Empty; return true; }
    }

    private sealed class RequestCapture
    {
        public HttpRequestMessage? Request { get; set; }
    }

    private static (ApiExecutionService service, RequestCapture captured) CreateService()
    {
        var capture = new RequestCapture();
        var handler = new HttpMessageHandlerMock((req, ct) =>
        {
            capture.Request = req;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}")
            });
        });
        var client = new HttpClient(handler);

        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(client);

        var service = new ApiExecutionService(
            factory.Object,
            new NoopEncryptionService(),
            new AlwaysSafeUrlValidator(),
            new MemoryCache(new MemoryCacheOptions()),
            NullLogger<ApiExecutionService>.Instance);

        return (service, capture);
    }

    [Fact]
    public async Task ExecuteGetAsync_PathParameter_IsSubstitutedInRequestUri()
    {
        var swagger = new SwaggerApiDto
        {
            Url = "https://petstore3.swagger.io/api/v3/openapi.json",
            BaseUrl = "https://petstore3.swagger.io/api/v3",
            Operations = new List<SwaggerOperationDto>
            {
                new()
                {
                    Path = "/pet/{petId}", Method = "GET", OperationId = "getPetById",
                    Parameters = new List<SwaggerParameterDto>
                    {
                        new() { Name = "petId", In = "path", Required = true, Type = "integer" }
                    }
                }
            }
        };

        var (service, captured) = CreateService();
        var result = await service.ExecuteGetAsync(
            swagger, swagger.Operations[0],
            new Dictionary<string, string?> { ["petId"] = "42" },
            apiConfig: null);

        result.Succeeded.Should().BeTrue();
        captured.Request!.RequestUri!.ToString().Should().Be("https://petstore3.swagger.io/api/v3/pet/42");
    }

    [Fact]
    public async Task ExecuteGetAsync_QueryParameters_AppendedWithoutDuplicateDelimiters()
    {
        var swagger = new SwaggerApiDto
        {
            Url = "https://petstore3.swagger.io/api/v3/openapi.json",
            BaseUrl = "https://petstore3.swagger.io/api/v3",
            Operations = new List<SwaggerOperationDto>
            {
                new()
                {
                    Path = "/pet/findByStatus", Method = "GET", OperationId = "findPetsByStatus",
                    Parameters = new List<SwaggerParameterDto>
                    {
                        new() { Name = "status", In = "query", Required = false, Type = "string",
                                EnumValues = new List<string> { "available", "pending", "sold" } }
                    }
                }
            }
        };

        var (service, captured) = CreateService();
        var result = await service.ExecuteGetAsync(
            swagger, swagger.Operations[0],
            new Dictionary<string, string?> { ["status"] = "available" },
            apiConfig: null);

        result.Succeeded.Should().BeTrue();
        captured.Request!.RequestUri!.ToString().Should().Be("https://petstore3.swagger.io/api/v3/pet/findByStatus?status=available");
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task ExecuteGetAsync_HttpMethod_MatchesOperationMethod(string method)
    {
        var swagger = new SwaggerApiDto
        {
            Url = "https://petstore3.swagger.io/api/v3/openapi.json",
            BaseUrl = "https://petstore3.swagger.io/api/v3",
            Operations = new List<SwaggerOperationDto>
            {
                new() { Path = "/pet", Method = method, OperationId = "op" }
            }
        };

        var (service, captured) = CreateService();
        await service.ExecuteGetAsync(
            swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig: null);

        captured.Request!.Method.Method.Should().Be(method);
    }

    // ── Remote non-2xx responses must be preserved, not collapsed into a generic failure ──

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ExecuteGetAsync_RemoteNonSuccessStatus_IsReturnedAsSuccessfulExecutionWithActualStatus(HttpStatusCode remoteStatus)
    {
        var swagger = new SwaggerApiDto
        {
            Url = "https://petstore3.swagger.io/api/v3/openapi.json",
            BaseUrl = "https://petstore3.swagger.io/api/v3",
            Operations = new List<SwaggerOperationDto>
            {
                new() { Path = "/pet/999999", Method = "GET", OperationId = "getPetById" }
            }
        };

        var capture = new RequestCapture();
        var handler = new HttpMessageHandlerMock((req, ct) =>
        {
            capture.Request = req;
            return Task.FromResult(new HttpResponseMessage(remoteStatus)
            {
                Content = new StringContent("{\"code\":" + (int)remoteStatus + ",\"message\":\"Pet not found\"}")
            });
        });
        var client = new HttpClient(handler);
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(client);

        var service = new ApiExecutionService(
            factory.Object,
            new NoopEncryptionService(),
            new AlwaysSafeUrlValidator(),
            new MemoryCache(new MemoryCacheOptions()),
            NullLogger<ApiExecutionService>.Instance);

        var result = await service.ExecuteGetAsync(
            swagger, swagger.Operations[0], new Dictionary<string, string?>(), apiConfig: null);

        // The execution itself succeeded (we got a real HTTP response back); only the
        // remote status code is non-2xx. The caller must see the actual remote status
        // and body, never a generic internal error.
        result.Succeeded.Should().BeTrue();
        result.Value!.StatusCode.Should().Be((int)remoteStatus);
        result.Value.IsSuccess.Should().BeFalse();
        result.Value.Body.Should().Contain("Pet not found");
    }

    // ── Unexpected exceptions must be caught and turned into a safe failure, not escape ──

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new InvalidOperationException("Simulated unexpected failure while sending the request.");
    }

    [Fact]
    public async Task ExecuteGetAsync_UnexpectedException_IsCaughtAndReturnsSafeFailure()
    {
        var swagger = new SwaggerApiDto
        {
            Url = "https://petstore3.swagger.io/api/v3/openapi.json",
            BaseUrl = "https://petstore3.swagger.io/api/v3",
            Operations = new List<SwaggerOperationDto>
            {
                new() { Path = "/pet/findByStatus", Method = "GET", OperationId = "findPetsByStatus" }
            }
        };

        var client = new HttpClient(new ThrowingHandler());
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(client);

        var service = new ApiExecutionService(
            factory.Object,
            new NoopEncryptionService(),
            new AlwaysSafeUrlValidator(),
            new MemoryCache(new MemoryCacheOptions()),
            NullLogger<ApiExecutionService>.Instance);

        var result = await service.ExecuteGetAsync(
            swagger, swagger.Operations[0], new Dictionary<string, string?> { ["status"] = "sold" }, apiConfig: null);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
    }
}
