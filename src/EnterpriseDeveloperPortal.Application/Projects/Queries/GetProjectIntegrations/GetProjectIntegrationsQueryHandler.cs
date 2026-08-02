using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectIntegrations;

/// <summary>Handles <see cref="GetProjectIntegrationsQuery"/> using a server-side filter via <c>GetForProjectAsync</c> to avoid loading all integrations into memory.</summary>
public class GetProjectIntegrationsQueryHandler : IRequestHandler<GetProjectIntegrationsQuery, Result<IReadOnlyList<ProjectIntegrationDto>>>
{
    private readonly IProjectIntegrationRepository _repository;

    public GetProjectIntegrationsQueryHandler(IProjectIntegrationRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Returns all integrations for the requested project.
    /// The <c>ProjectId</c> predicate is applied server-side via
    /// <see cref="IProjectIntegrationRepository.GetForProjectAsync"/> so only matching rows
    /// are transferred from the database — the previous implementation loaded the full table
    /// and filtered in memory.
    /// </summary>
    public async Task<Result<IReadOnlyList<ProjectIntegrationDto>>> Handle(
        GetProjectIntegrationsQuery request,
        CancellationToken cancellationToken)
    {
        var list = await _repository.GetForProjectAsync(request.ProjectId, cancellationToken);
        var dtos = list
            .Select(i => new ProjectIntegrationDto
            {
                Id                = i.Id,
                ProjectId         = i.ProjectId,
                IntegrationType   = i.IntegrationType,
                ConfigurationJson = i.ConfigurationJson,
            })
            .ToList()
            .AsReadOnly();

        return Result<IReadOnlyList<ProjectIntegrationDto>>.Success(dtos);
    }
}
