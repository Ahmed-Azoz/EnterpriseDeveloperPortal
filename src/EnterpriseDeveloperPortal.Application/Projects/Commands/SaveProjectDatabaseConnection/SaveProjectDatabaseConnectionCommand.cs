using EnterpriseDeveloperPortal.SharedKernel.Results;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectDatabaseConnection;

/// <summary>
/// Saves (upserts) the database-connection settings for one environment.
/// Pass <see langword="null"/> for <see cref="NewPassword"/> to keep the existing encrypted password.
/// </summary>
public record SaveProjectDatabaseConnectionCommand(
    Guid    EnvironmentId,
    string? DatabaseProvider,
    string? Server,
    string? DatabaseName,
    string? AuthenticationType,
    string? Username,
    string? NewPassword,            // null = keep existing; empty string = clear
    bool    EncryptConnection,
    bool    TrustServerCertificate,
    int     ConnectionTimeout
) : IRequest<Result>;
