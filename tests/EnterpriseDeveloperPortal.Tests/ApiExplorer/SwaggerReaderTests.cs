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
        var httpClient = new System.Net.Http.HttpClient(new System.Net.Http.HttpMessageHandlerMock((req, ct) =>
        {
            var resp = new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.NotFound);
            return Task.FromResult(resp);
        }));
        httpFactory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new System.Net.Http.HttpClient(new System.Net.Http.HttpMessageHandlerMock((req, ct) =>
        {
            var resp = new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.NotFound);
            return Task.FromResult(resp);
        }));

        var reader = new EnterpriseDeveloperPortal.Infrastructure.ApiExplorer.SwaggerReader(client);
        var result = await reader.ReadAsync("http://invalid/swagger.json");
        result.Should().BeNull();
    }
}
