using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectDatabaseConnection;

public class SaveProjectDatabaseConnectionCommandHandler
    : IRequestHandler<SaveProjectDatabaseConnectionCommand, Result>
{
    private readonly IProjectEnvironmentRepository _environments;
    private readonly IEncryptionService            _encryption;
    private readonly IUnitOfWork                   _unitOfWork;

    public SaveProjectDatabaseConnectionCommandHandler(
        IProjectEnvironmentRepository environments,
        IEncryptionService            encryption,
        IUnitOfWork                   unitOfWork)
    {
        _environments = environments;
        _encryption   = encryption;
        _unitOfWork   = unitOfWork;
    }

    public async Task<Result> Handle(SaveProjectDatabaseConnectionCommand request, CancellationToken cancellationToken)
    {
        var env = await _environments.GetByIdAsync(request.EnvironmentId, cancellationToken);
        if (env is null) return Result.Failure("Environment not found.");

        // Resolve the encrypted password:
        //   NewPassword == null  → keep whatever is already stored
        //   NewPassword == ""    → clear the password
        //   NewPassword has text → encrypt and store the new value
        var encryptedPassword = request.NewPassword switch
        {
            null   => env.DatabaseConnection?.EncryptedPassword,
            ""     => null,
            var pw => _encryption.Encrypt(pw),
        };

        var connection = new ProjectDatabaseConnection
        {
            EnvironmentId          = request.EnvironmentId,
            DatabaseProvider       = request.DatabaseProvider,
            Server                 = request.Server,
            DatabaseName           = request.DatabaseName,
            AuthenticationType     = request.AuthenticationType,
            Username               = request.Username,
            EncryptedPassword      = encryptedPassword,
            EncryptConnection      = request.EncryptConnection,
            TrustServerCertificate = request.TrustServerCertificate,
            ConnectionTimeout      = request.ConnectionTimeout,
        };

        await _environments.SaveDatabaseConnectionAsync(connection, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
