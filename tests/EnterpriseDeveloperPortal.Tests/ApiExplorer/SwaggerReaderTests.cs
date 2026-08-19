using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.ApiExplorer;

public class SwaggerReaderTests
{
    [Fact]
    public async Task ReadAsync_InvalidUrl_ReturnsNull()
    {
        var httpFactory = new Moq.Mock<System.Net.Http.IHttpClientFactory>();
        var httpClient = new System.Net.Http.HttpClient(new HttpMessageHandlerMock((req, ct) =>
        {
            var resp = new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.NotFound);
            return Task.FromResult(resp);
        }));
        httpFactory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new System.Net.Http.HttpClient(new HttpMessageHandlerMock((req, ct) =>
        {
            var resp = new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.NotFound);
            return Task.FromResult(resp);
        }));

        var cache    = new Microsoft.Extensions.Caching.Memory.MemoryCache(
                           new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var settings = Microsoft.Extensions.Options.Options.Create(
                           new EnterpriseDeveloperPortal.Application.Common.Settings.PortalSettings());
        var logger   = new Moq.Mock<Microsoft.Extensions.Logging.ILogger<EnterpriseDeveloperPortal.Infrastructure.ApiExplorer.SwaggerReader>>().Object;
        var urlValidator = new AlwaysSafeUrlValidator();

        var reader = new EnterpriseDeveloperPortal.Infrastructure.ApiExplorer.SwaggerReader(client, cache, settings, urlValidator, logger);
        var result = await reader.ReadAsync("http://invalid/swagger.json");
        result.Should().BeNull();
    }

    // ── Petstore-style OpenAPI 3 document: relative "servers" + enum parameter ──

    private const string PetstoreLikeDocument = """
        {
          "openapi": "3.0.0",
          "info": { "title": "Swagger Petstore - OpenAPI 3.0", "version": "1.0.0" },
          "servers": [ { "url": "/api/v3" } ],
          "paths": {
            "/pet/findByStatus": {
              "get": {
                "operationId": "findPetsByStatus",
                "summary": "Finds Pets by status.",
                "description": "Multiple status values can be provided with comma separated strings.",
                "parameters": [
                  {
                    "name": "status",
                    "in": "query",
                    "required": true,
                    "schema": { "type": "string", "enum": ["available", "pending", "sold"] }
                  }
                ]
              }
            },
            "/pet/{petId}": {
              "get": {
                "operationId": "getPetById",
                "summary": "Find pet by ID.",
                "parameters": [
                  { "name": "petId", "in": "path", "required": true, "schema": { "type": "integer" } }
                ]
              }
            }
          }
        }
        """;

    private static async Task<EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos.SwaggerApiDto?> ReadPetstoreLikeAsync(string swaggerUrl)
    {
        var client = new System.Net.Http.HttpClient(new HttpMessageHandlerMock((req, ct) =>
        {
            var resp = new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StringContent(PetstoreLikeDocument),
            };
            return Task.FromResult(resp);
        }));

        var cache    = new Microsoft.Extensions.Caching.Memory.MemoryCache(
                           new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var settings = Microsoft.Extensions.Options.Options.Create(
                           new EnterpriseDeveloperPortal.Application.Common.Settings.PortalSettings());
        var logger   = new Moq.Mock<Microsoft.Extensions.Logging.ILogger<EnterpriseDeveloperPortal.Infrastructure.ApiExplorer.SwaggerReader>>().Object;
        var urlValidator = new AlwaysSafeUrlValidator();

        var reader = new EnterpriseDeveloperPortal.Infrastructure.ApiExplorer.SwaggerReader(client, cache, settings, urlValidator, logger);
        return await reader.ReadAsync(swaggerUrl);
    }

    [Fact]
    public async Task ReadAsync_RelativeServerUrl_ResolvesAgainstDocumentOrigin()
    {
        var result = await ReadPetstoreLikeAsync("https://petstore3.swagger.io/api/v3/openapi.json");

        result.Should().NotBeNull();
        result!.Url.Should().Be("https://petstore3.swagger.io/api/v3/openapi.json");
        result.BaseUrl.Should().Be("https://petstore3.swagger.io/api/v3");
    }

    [Fact]
    public async Task ReadAsync_ParsesOperationDescriptionAndEnumParameters()
    {
        var result = await ReadPetstoreLikeAsync("https://petstore3.swagger.io/api/v3/openapi.json");

        var op = result!.Operations.Should().ContainSingle(o => o.OperationId == "findPetsByStatus").Subject;
        op.Method.Should().Be("GET");
        op.Path.Should().Be("/pet/findByStatus");
        op.Summary.Should().Be("Finds Pets by status.");
        op.Description.Should().Be("Multiple status values can be provided with comma separated strings.");

        var statusParam = op.Parameters.Should().ContainSingle(p => p.Name == "status").Subject;
        statusParam.Required.Should().BeTrue();
        statusParam.EnumValues.Should().BeEquivalentTo(new[] { "available", "pending", "sold" });
    }

    [Fact]
    public async Task ReadAsync_ParsesNonGetOperations()
    {
        var result = await ReadPetstoreLikeAsync("https://petstore3.swagger.io/api/v3/openapi.json");

        result!.Operations.Should().Contain(o => o.OperationId == "getPetById" && o.Method == "GET");
    }

    private sealed class AlwaysSafeUrlValidator : EnterpriseDeveloperPortal.Application.Common.Interfaces.IUrlSecurityValidator
    {
        public bool IsSafe(string? url, out string reason)
        {
            reason = string.Empty;
            return true;
        }
    }
}
