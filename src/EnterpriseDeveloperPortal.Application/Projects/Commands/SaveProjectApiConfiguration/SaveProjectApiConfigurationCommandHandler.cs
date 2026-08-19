using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectApiConfiguration;

public class SaveProjectApiConfigurationCommandHandler
    : IRequestHandler<SaveProjectApiConfigurationCommand, Result>
{
    private readonly IProjectEnvironmentRepository _environments;
    private readonly IEncryptionService            _encryption;
    private readonly IUrlSecurityValidator         _urlValidator;
    private readonly IUnitOfWork                   _unitOfWork;

    public SaveProjectApiConfigurationCommandHandler(
        IProjectEnvironmentRepository environments,
        IEncryptionService            encryption,
        IUrlSecurityValidator         urlValidator,
        IUnitOfWork                   unitOfWork)
    {
        _environments = environments;
        _encryption   = encryption;
        _urlValidator = urlValidator;
        _unitOfWork   = unitOfWork;
    }

    public async Task<Result> Handle(SaveProjectApiConfigurationCommand request, CancellationToken cancellationToken)
    {
        var env = await _environments.GetByIdAsync(request.EnvironmentId, cancellationToken);
        if (env is null) return Result.Failure("Environment not found.");

        if (!string.IsNullOrWhiteSpace(request.SwaggerUrl) && !_urlValidator.IsSafe(request.SwaggerUrl, out var urlReason))
            return Result.Failure($"Invalid Swagger/Base URL: {urlReason}");

        var authType = string.IsNullOrWhiteSpace(request.AuthenticationType) ? "None" : request.AuthenticationType;

        switch (authType)
        {
            case "Bearer" when string.IsNullOrEmpty(request.NewBearerToken) && string.IsNullOrEmpty(env.ApiConfiguration?.EncryptedBearerToken):
                return Result.Failure("A Bearer token is required for Bearer authentication.");
            case "Basic" when string.IsNullOrWhiteSpace(request.BasicUsername):
                return Result.Failure("Username is required for Basic authentication.");
            case "Basic" when string.IsNullOrEmpty(request.NewBasicPassword) && string.IsNullOrEmpty(env.ApiConfiguration?.EncryptedBasicPassword):
                return Result.Failure("Password is required for Basic authentication.");
            case "ApiKey" when string.IsNullOrWhiteSpace(request.ApiKeyHeaderName):
                return Result.Failure("Header name is required for API Key authentication.");
            case "ApiKey" when string.IsNullOrEmpty(request.NewApiKey) && string.IsNullOrEmpty(env.ApiConfiguration?.EncryptedApiKey):
                return Result.Failure("An API key value is required for API Key authentication.");
            case "None" or "ClientCredentials" or "Bearer" or "Basic" or "ApiKey":
                break;
            default:
                return Result.Failure($"Unsupported authentication type: {authType}");
        }

        var encryptedSecret = request.NewClientSecret switch
        {
            null   => env.ApiConfiguration?.EncryptedClientSecret,
            ""     => null,
            var s  => _encryption.Encrypt(s),
        };

        var encryptedBearer = request.NewBearerToken switch
        {
            null  => env.ApiConfiguration?.EncryptedBearerToken,
            ""    => null,
            var s => _encryption.Encrypt(s),
        };

        var encryptedBasicPassword = request.NewBasicPassword switch
        {
            null  => env.ApiConfiguration?.EncryptedBasicPassword,
            ""    => null,
            var s => _encryption.Encrypt(s),
        };

        var encryptedApiKey = request.NewApiKey switch
        {
            null  => env.ApiConfiguration?.EncryptedApiKey,
            ""    => null,
            var s => _encryption.Encrypt(s),
        };

        var config = new ProjectApiConfiguration
        {
            EnvironmentId          = request.EnvironmentId,
            SwaggerUrl             = request.SwaggerUrl,
            TokenApiUrl            = request.TokenApiUrl,
            AuthenticationType     = authType,
            ClientId               = request.ClientId,
            EncryptedClientSecret  = encryptedSecret,
            EncryptedBearerToken   = encryptedBearer,
            BasicUsername          = request.BasicUsername,
            EncryptedBasicPassword = encryptedBasicPassword,
            ApiKeyHeaderName       = request.ApiKeyHeaderName,
            EncryptedApiKey        = encryptedApiKey,
            ApiVersion             = request.ApiVersion,
            TimeoutSeconds         = request.TimeoutSeconds,
        };

        await _environments.SaveApiConfigurationAsync(config, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
