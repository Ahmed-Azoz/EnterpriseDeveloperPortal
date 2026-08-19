using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectApiConfiguration;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using FluentAssertions;
using Moq;
using Xunit;

namespace EnterpriseDeveloperPortal.Tests.ApiExplorer;

/// <summary>
/// Covers <see cref="SaveProjectApiConfigurationCommandHandler"/>: authentication-mode
/// validation, SSRF-safe URL enforcement, secret encryption, and backward compatibility
/// with the pre-existing OAuth2 ClientCredentials configuration.
/// </summary>
public class SaveProjectApiConfigurationCommandHandlerTests
{
    private static (Mock<IProjectEnvironmentRepository> envs, Mock<IEncryptionService> enc,
                    Mock<IUrlSecurityValidator> url, Mock<IUnitOfWork> uow, SaveProjectApiConfigurationCommandHandler handler)
        CreateHandler(ProjectEnvironment? existingEnv, bool urlSafe = true)
    {
        var envs = new Mock<IProjectEnvironmentRepository>();
        envs.Setup(e => e.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingEnv);

        var enc = new Mock<IEncryptionService>();
        enc.Setup(e => e.Encrypt(It.IsAny<string>())).Returns((string s) => $"ENC({s})");

        var url = new Mock<IUrlSecurityValidator>();
        var reasonOut = urlSafe ? string.Empty : "Target host is not allowed.";
        url.Setup(v => v.IsSafe(It.IsAny<string>(), out reasonOut)).Returns(urlSafe);

        var uow = new Mock<IUnitOfWork>();

        var handler = new SaveProjectApiConfigurationCommandHandler(envs.Object, enc.Object, url.Object, uow.Object);
        return (envs, enc, url, uow, handler);
    }

    private static ProjectEnvironment Env(Guid id, ProjectApiConfiguration? apiConfig = null) => new()
    {
        Id = id,
        ProjectId = Guid.NewGuid(),
        Name = "Test Env",
        IsActive = true,
        ApiConfiguration = apiConfig,
    };

    private static SaveProjectApiConfigurationCommand Command(
        Guid environmentId,
        string? authType,
        string? swaggerUrl = "http://api.example.com/swagger/v1/swagger.json",
        string? newBearerToken = null,
        string? basicUsername = null,
        string? newBasicPassword = null,
        string? apiKeyHeaderName = null,
        string? newApiKey = null,
        string? clientId = null,
        string? newClientSecret = null,
        string? tokenApiUrl = null) => new(
            environmentId, swaggerUrl, tokenApiUrl, authType, clientId, newClientSecret,
            newBearerToken, basicUsername, newBasicPassword, apiKeyHeaderName, newApiKey,
            ApiVersion: null, TimeoutSeconds: 30);

    // ── Authentication modes ────────────────────────────────────────────────

    [Fact]
    public async Task None_Auth_Saves_WithoutRequiringCredentials()
    {
        var envId = Guid.NewGuid();
        var (_, _, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(Command(envId, "None"), default);

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task ClientCredentials_Auth_BackwardCompatible_Saves()
    {
        var envId = Guid.NewGuid();
        var (_, enc, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(
            Command(envId, "ClientCredentials", clientId: "client-1", newClientSecret: "s3cr3t", tokenApiUrl: "http://token.example.com/token"),
            default);

        result.Succeeded.Should().BeTrue();
        enc.Verify(e => e.Encrypt("s3cr3t"), Times.Once);
    }

    [Fact]
    public async Task Bearer_Auth_WithToken_Saves_AndEncrypts()
    {
        var envId = Guid.NewGuid();
        var (_, enc, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(Command(envId, "Bearer", newBearerToken: "tok123"), default);

        result.Succeeded.Should().BeTrue();
        enc.Verify(e => e.Encrypt("tok123"), Times.Once);
    }

    [Fact]
    public async Task Bearer_Auth_MissingToken_AndNoExisting_Rejected()
    {
        var envId = Guid.NewGuid();
        var (_, _, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(Command(envId, "Bearer"), default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Bearer token"));
    }

    [Fact]
    public async Task Bearer_Auth_MissingNewToken_ButExistingPresent_Saves()
    {
        var envId = Guid.NewGuid();
        var existingApiConfig = new ProjectApiConfiguration { EnvironmentId = envId, EncryptedBearerToken = "ENC(old)" };
        var (_, _, _, _, handler) = CreateHandler(Env(envId, existingApiConfig));

        // NewBearerToken == null => keep existing
        var result = await handler.Handle(Command(envId, "Bearer", newBearerToken: null), default);

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task Basic_Auth_WithUsernameAndPassword_Saves_AndEncrypts()
    {
        var envId = Guid.NewGuid();
        var (_, enc, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(
            Command(envId, "Basic", basicUsername: "svc-user", newBasicPassword: "p@ss"), default);

        result.Succeeded.Should().BeTrue();
        enc.Verify(e => e.Encrypt("p@ss"), Times.Once);
    }

    [Fact]
    public async Task Basic_Auth_MissingUsername_Rejected()
    {
        var envId = Guid.NewGuid();
        var (_, _, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(Command(envId, "Basic", newBasicPassword: "p@ss"), default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Username"));
    }

    [Fact]
    public async Task Basic_Auth_MissingPassword_AndNoExisting_Rejected()
    {
        var envId = Guid.NewGuid();
        var (_, _, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(Command(envId, "Basic", basicUsername: "svc-user"), default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Password"));
    }

    [Fact]
    public async Task ApiKey_Auth_WithHeaderNameAndKey_Saves_AndEncrypts()
    {
        var envId = Guid.NewGuid();
        var (_, enc, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(
            Command(envId, "ApiKey", apiKeyHeaderName: "X-Api-Key", newApiKey: "key-123"), default);

        result.Succeeded.Should().BeTrue();
        enc.Verify(e => e.Encrypt("key-123"), Times.Once);
    }

    [Fact]
    public async Task ApiKey_Auth_MissingHeaderName_Rejected()
    {
        var envId = Guid.NewGuid();
        var (_, _, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(Command(envId, "ApiKey", newApiKey: "key-123"), default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Header name"));
    }

    [Fact]
    public async Task ApiKey_Auth_MissingKey_AndNoExisting_Rejected()
    {
        var envId = Guid.NewGuid();
        var (_, _, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(Command(envId, "ApiKey", apiKeyHeaderName: "X-Api-Key"), default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("API key value"));
    }

    [Fact]
    public async Task UnsupportedAuthenticationType_Rejected()
    {
        var envId = Guid.NewGuid();
        var (_, _, _, _, handler) = CreateHandler(Env(envId));

        var result = await handler.Handle(Command(envId, "OAuth2Implicit"), default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Unsupported authentication type"));
    }

    // ── SSRF enforcement ─────────────────────────────────────────────────────

    [Fact]
    public async Task UnsafeSwaggerUrl_Rejected_BeforeEncryptingAnySecret()
    {
        var envId = Guid.NewGuid();
        var (_, enc, _, _, handler) = CreateHandler(Env(envId), urlSafe: false);

        var result = await handler.Handle(
            Command(envId, "Bearer", newBearerToken: "tok123", swaggerUrl: "http://internal-service/swagger.json"), default);

        result.Succeeded.Should().BeFalse();
        enc.Verify(e => e.Encrypt(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task EnvironmentNotFound_Rejected()
    {
        var (_, _, _, _, handler) = CreateHandler(existingEnv: null);

        var result = await handler.Handle(Command(Guid.NewGuid(), "None"), default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("not found"));
    }

    // ── Update path ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Update_ExistingBearerConfig_WithEmptyStringToken_ClearsSecret()
    {
        var envId = Guid.NewGuid();
        var existingApiConfig = new ProjectApiConfiguration { EnvironmentId = envId, EncryptedBearerToken = "ENC(old)" };
        var envs = new Mock<IProjectEnvironmentRepository>();
        envs.Setup(e => e.GetByIdAsync(envId, It.IsAny<CancellationToken>())).ReturnsAsync(Env(envId, existingApiConfig));

        ProjectApiConfiguration? saved = null;
        envs.Setup(e => e.SaveApiConfigurationAsync(It.IsAny<ProjectApiConfiguration>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectApiConfiguration, CancellationToken>((c, _) => saved = c)
            .Returns(Task.CompletedTask);

        var enc = new Mock<IEncryptionService>();
        var url = new Mock<IUrlSecurityValidator>();
        var reasonOut = string.Empty;
        url.Setup(v => v.IsSafe(It.IsAny<string>(), out reasonOut)).Returns(true);
        var uow = new Mock<IUnitOfWork>();

        var handler = new SaveProjectApiConfigurationCommandHandler(envs.Object, enc.Object, url.Object, uow.Object);

        // Empty string => explicit clear (per NewBearerToken contract)
        var result = await handler.Handle(Command(envId, "None", newBearerToken: ""), default);

        result.Succeeded.Should().BeTrue();
        saved.Should().NotBeNull();
        saved!.EncryptedBearerToken.Should().BeNull();
    }
}
