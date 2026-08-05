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
    private readonly IUnitOfWork                   _unitOfWork;

    public SaveProjectApiConfigurationCommandHandler(
        IProjectEnvironmentRepository environments,
        IEncryptionService            encryption,
        IUnitOfWork                   unitOfWork)
    {
        _environments = environments;
        _encryption   = encryption;
        _unitOfWork   = unitOfWork;
    }

    public async Task<Result> Handle(SaveProjectApiConfigurationCommand request, CancellationToken cancellationToken)
    {
        var env = await _environments.GetByIdAsync(request.EnvironmentId, cancellationToken);
        if (env is null) return Result.Failure("Environment not found.");

        var encryptedSecret = request.NewClientSecret switch
        {
            null   => env.ApiConfiguration?.EncryptedClientSecret,
            ""     => null,
            var s  => _encryption.Encrypt(s),
        };

        var config = new ProjectApiConfiguration
        {
            EnvironmentId         = request.EnvironmentId,
            SwaggerUrl            = request.SwaggerUrl,
            TokenApiUrl           = request.TokenApiUrl,
            AuthenticationType    = request.AuthenticationType,
            ClientId              = request.ClientId,
            EncryptedClientSecret = encryptedSecret,
            ApiVersion            = request.ApiVersion,
            TimeoutSeconds        = request.TimeoutSeconds,
        };

        await _environments.SaveApiConfigurationAsync(config, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
