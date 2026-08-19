using EnterpriseDeveloperPortal.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Moq;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.ApiExplorer;

/// <summary>
/// Unit tests for <see cref="SsrfUrlValidator"/>: the single source of truth for
/// SSRF-safe URL validation shared by SwaggerReader, ApiExecutionService, and the
/// TestApiConnection endpoint.
/// </summary>
public class SsrfUrlValidatorTests
{
    private static SsrfUrlValidator CreateValidator(string environmentName)
    {
        var env = new Mock<IHostEnvironment>();
        env.SetupGet(e => e.EnvironmentName).Returns(environmentName);
        return new SsrfUrlValidator(env.Object);
    }

    [Fact]
    public void IsSafe_NullOrEmpty_Rejected()
    {
        var validator = CreateValidator("Production");
        validator.IsSafe(null, out var reason).Should().BeFalse();
        reason.Should().NotBeNullOrEmpty();

        validator.IsSafe("", out reason).Should().BeFalse();
    }

    [Fact]
    public void IsSafe_MalformedUrl_Rejected()
    {
        var validator = CreateValidator("Production");
        validator.IsSafe("not a url", out var reason).Should().BeFalse();
        reason.Should().NotBeNullOrEmpty();
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://example.com/file")]
    public void IsSafe_UnsupportedScheme_Rejected(string url)
    {
        var validator = CreateValidator("Production");
        validator.IsSafe(url, out var reason).Should().BeFalse();
        reason.Should().Contain("http");
    }

    [Theory]
    [InlineData("http://api.example.com/orders")]
    [InlineData("https://api.example.com/orders")]
    public void IsSafe_ValidPublicHttpHttps_Allowed(string url)
    {
        var validator = CreateValidator("Production");
        validator.IsSafe(url, out var reason).Should().BeTrue();
        reason.Should().BeEmpty();
    }

    [Theory]
    [InlineData("http://localhost:5000/orders")]
    [InlineData("http://127.0.0.1/orders")]
    [InlineData("http://10.0.0.5/orders")]
    [InlineData("http://172.16.0.5/orders")]
    [InlineData("http://192.168.1.5/orders")]
    [InlineData("http://169.254.1.5/orders")]
    public void IsSafe_LoopbackPrivateLinkLocal_Rejected_InProduction(string url)
    {
        var validator = CreateValidator("Production");
        validator.IsSafe(url, out var reason).Should().BeFalse();
    }

    [Theory]
    [InlineData("http://localhost:5000/orders")]
    [InlineData("http://127.0.0.1/orders")]
    public void IsSafe_Loopback_Allowed_InDevelopment(string url)
    {
        var validator = CreateValidator("Development");
        validator.IsSafe(url, out var reason).Should().BeTrue();
    }

    [Fact]
    public void IsSafe_PrivateRange_Allowed_InDevelopment()
    {
        // The validator relaxes loopback AND private/reserved ranges uniformly in
        // Development/Test so a local test-fixture (which may bind to a private IP
        // in some CI network setups) remains reachable. This is a documented,
        // environment-specific relaxation and never applies in Production.
        var validator = CreateValidator("Development");
        validator.IsSafe("http://10.0.0.5/orders", out var reason).Should().BeTrue();
    }

}
