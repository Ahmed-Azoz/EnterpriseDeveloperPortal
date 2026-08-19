using System.ComponentModel.DataAnnotations;
using EnterpriseDeveloperPortal.Web.ViewModels;
using FluentAssertions;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.ApiExplorer;

/// <summary>
/// Direct validation-attribute tests for <see cref="TestApiConnectionRequest"/>: ensures
/// required-field and format constraints are enforced independently of the controller
/// action, matching the DataAnnotations declared on the view model.
/// </summary>
public class TestApiConnectionRequestValidationTests
{
    private static IList<ValidationResult> Validate(TestApiConnectionRequest request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void BaseUrl_Null_IsAllowedByAttributes_ControllerEnforcesRequired()
    {
        // [Url] does not itself imply [Required]; the controller performs the
        // "Base URL is required" business check. This test documents that contract.
        var request = new TestApiConnectionRequest { BaseUrl = null, TimeoutSeconds = 15 };

        var results = Validate(request);

        results.Should().NotContain(r => r.MemberNames.Contains(nameof(TestApiConnectionRequest.BaseUrl)));
    }

    [Fact]
    public void BaseUrl_Invalid_FailsUrlValidation()
    {
        var request = new TestApiConnectionRequest { BaseUrl = "not a url", TimeoutSeconds = 15 };

        var results = Validate(request);

        results.Should().Contain(r => r.MemberNames.Contains(nameof(TestApiConnectionRequest.BaseUrl)));
    }

    [Fact]
    public void BaseUrl_ExceedingMaxLength_FailsValidation()
    {
        var longUrl = "http://example.com/" + new string('a', 2000);
        var request = new TestApiConnectionRequest { BaseUrl = longUrl, TimeoutSeconds = 15 };

        var results = Validate(request);

        results.Should().Contain(r => r.MemberNames.Contains(nameof(TestApiConnectionRequest.BaseUrl)));
    }

    [Theory]
    [InlineData("http://api.example.com")]
    [InlineData("https://api.example.com/v1/resource")]
    public void BaseUrl_Valid_PassesValidation(string url)
    {
        var request = new TestApiConnectionRequest { BaseUrl = url, TimeoutSeconds = 15 };

        var results = Validate(request);

        results.Should().NotContain(r => r.MemberNames.Contains(nameof(TestApiConnectionRequest.BaseUrl)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(61)]
    public void TimeoutSeconds_OutOfRange_FailsValidation(int timeout)
    {
        var request = new TestApiConnectionRequest { BaseUrl = "http://api.example.com", TimeoutSeconds = timeout };

        var results = Validate(request);

        results.Should().Contain(r => r.MemberNames.Contains(nameof(TestApiConnectionRequest.TimeoutSeconds)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(60)]
    [InlineData(15)]
    public void TimeoutSeconds_InRange_PassesValidation(int timeout)
    {
        var request = new TestApiConnectionRequest { BaseUrl = "http://api.example.com", TimeoutSeconds = timeout };

        var results = Validate(request);

        results.Should().NotContain(r => r.MemberNames.Contains(nameof(TestApiConnectionRequest.TimeoutSeconds)));
    }

    [Fact]
    public void DefaultTimeoutSeconds_Is15()
    {
        var request = new TestApiConnectionRequest();

        request.TimeoutSeconds.Should().Be(15);
    }
}
