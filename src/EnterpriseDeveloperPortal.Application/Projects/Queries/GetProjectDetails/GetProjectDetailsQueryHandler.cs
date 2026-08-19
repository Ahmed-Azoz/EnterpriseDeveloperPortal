using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectDetails;

public class GetProjectDetailsQueryHandler : IRequestHandler<GetProjectDetailsQuery, ProjectDetailsDto?>
{
    private readonly IProjectRepository     _projects;
    private readonly IProjectEnvironmentRepository _environments;
    private readonly ICategoryRepository    _categories;

    public GetProjectDetailsQueryHandler(
        IProjectRepository            projects,
        IProjectEnvironmentRepository environments,
        ICategoryRepository           categories)
    {
        _projects     = projects;
        _environments = environments;
        _categories   = categories;
    }

    public async Task<ProjectDetailsDto?> Handle(GetProjectDetailsQuery request, CancellationToken cancellationToken)
    {
        var project = await _projects.GetDomainByIdReadOnlyAsync(request.ProjectId, cancellationToken);
        if (project is null) return null;

        var category     = await _categories.GetDomainByIdReadOnlyAsync(project.CategoryId, cancellationToken);
        var environments = await _environments.GetByProjectIdAsync(project.Id, cancellationToken);

        return new ProjectDetailsDto
        {
            Id           = project.Id,
            Name         = project.Name,
            Description  = project.Description,
            CategoryId   = project.CategoryId,
            CategoryName = category?.Name,
            Environments = environments.Select(e => new ProjectEnvironmentDto
            {
                Id              = e.Id,
                ProjectId       = e.ProjectId,
                EnvironmentType = e.EnvironmentType,
                Name            = e.Name,
                IsActive        = e.IsActive,
                DatabaseConnection = e.DatabaseConnection is null ? null : new ProjectDatabaseConnectionDto
                {
                    EnvironmentId          = e.DatabaseConnection.EnvironmentId,
                    DatabaseProvider       = e.DatabaseConnection.DatabaseProvider,
                    Server                 = e.DatabaseConnection.Server,
                    DatabaseName           = e.DatabaseConnection.DatabaseName,
                    AuthenticationType     = e.DatabaseConnection.AuthenticationType,
                    Username               = e.DatabaseConnection.Username,
                    HasPassword            = !string.IsNullOrEmpty(e.DatabaseConnection.EncryptedPassword),
                    EncryptConnection      = e.DatabaseConnection.EncryptConnection,
                    TrustServerCertificate = e.DatabaseConnection.TrustServerCertificate,
                    ConnectionTimeout      = e.DatabaseConnection.ConnectionTimeout,
                },
                ApiConfiguration = e.ApiConfiguration is null ? null : new ProjectApiConfigurationDto
                {
                    EnvironmentId      = e.ApiConfiguration.EnvironmentId,
                    SwaggerUrl         = e.ApiConfiguration.SwaggerUrl,
                    TokenApiUrl        = e.ApiConfiguration.TokenApiUrl,
                    AuthenticationType = e.ApiConfiguration.AuthenticationType,
                    ClientId           = e.ApiConfiguration.ClientId,
                    HasClientSecret    = !string.IsNullOrEmpty(e.ApiConfiguration.EncryptedClientSecret),
                    HasBearerToken     = !string.IsNullOrEmpty(e.ApiConfiguration.EncryptedBearerToken),
                    BasicUsername      = e.ApiConfiguration.BasicUsername,
                    HasBasicPassword   = !string.IsNullOrEmpty(e.ApiConfiguration.EncryptedBasicPassword),
                    ApiKeyHeaderName   = e.ApiConfiguration.ApiKeyHeaderName,
                    HasApiKey          = !string.IsNullOrEmpty(e.ApiConfiguration.EncryptedApiKey),
                    ApiVersion         = e.ApiConfiguration.ApiVersion,
                    TimeoutSeconds     = e.ApiConfiguration.TimeoutSeconds,
                },
                Features = e.Features is null ? null : new ProjectFeatureDto
                {
                    EnvironmentId      = e.Features.EnvironmentId,
                    SqlExplorerEnabled = e.Features.SqlExplorerEnabled,
                    ApiExplorerEnabled = e.Features.ApiExplorerEnabled,
                    UpdateEnabled      = e.Features.UpdateEnabled,
                    DeleteEnabled      = e.Features.DeleteEnabled,
                    AuditEnabled       = e.Features.AuditEnabled,
                    ExportEnabled      = e.Features.ExportEnabled,
                },
            }).ToList(),
        };
    }
}
