using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProject;

public class GetProjectQueryHandler : IRequestHandler<GetProjectQuery, ProjectDto?>
{
    private readonly IProjectRepository _repository;

    public GetProjectQueryHandler(IProjectRepository repository)
    {
        _repository = repository;
    }

    public async Task<ProjectDto?> Handle(GetProjectQuery request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetDomainByIdAsync(request.Id, cancellationToken);
        if (entity == null) return null;
        return new ProjectDto { Id = entity.Id, Name = entity.Name, Description = entity.Description, CategoryId = entity.CategoryId };
    }
}
