using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProjectIntegrations;

public class GetProjectIntegrationsQueryHandler : IRequestHandler<GetProjectIntegrationsQuery, Result<IReadOnlyList<ProjectIntegrationDto>>>
{
    private readonly IProjectIntegrationRepository _repository;

    public GetProjectIntegrationsQueryHandler(IProjectIntegrationRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<ProjectIntegrationDto>>> Handle(GetProjectIntegrationsQuery request, CancellationToken cancellationToken)
    {
        var list = await _repository.GetAllDomainAsync(cancellationToken);
        var filtered = list.Where(i => i.ProjectId == request.ProjectId).Select(i => new ProjectIntegrationDto { Id = i.Id, ProjectId = i.ProjectId, IntegrationType = i.IntegrationType, ConfigurationJson = i.ConfigurationJson }).ToList().AsReadOnly();
        return Result<IReadOnlyList<ProjectIntegrationDto>>.Success(filtered);
    }
}
