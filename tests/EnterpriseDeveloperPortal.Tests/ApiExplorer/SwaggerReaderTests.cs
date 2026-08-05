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

        var reader = new EnterpriseDeveloperPortal.Infrastructure.ApiExplorer.SwaggerReader(client, cache, settings, logger);
        var result = await reader.ReadAsync("http://invalid/swagger.json");
        result.Should().BeNull();
    }
}
