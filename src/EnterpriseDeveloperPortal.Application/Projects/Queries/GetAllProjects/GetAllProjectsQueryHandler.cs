using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;

/// <summary>Handles <see cref="GetAllProjectsQuery"/> by loading all non-deleted projects and projecting them to <see cref="ProjectDto"/> objects.</summary>
public class GetAllProjectsQueryHandler : IRequestHandler<GetAllProjectsQuery, IReadOnlyList<ProjectDto>>
{
    private readonly IProjectRepository _repository;

    public GetAllProjectsQueryHandler(IProjectRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<ProjectDto>> Handle(GetAllProjectsQuery request, CancellationToken cancellationToken)
    {
        var list = await _repository.GetAllDomainAsync(cancellationToken);
        return list
            .Select(p => new ProjectDto
            {
                Id          = p.Id,
                Name        = p.Name,
                Description = p.Description,
                CategoryId  = p.CategoryId
            })
            .ToList()
            .AsReadOnly();
    }
}
