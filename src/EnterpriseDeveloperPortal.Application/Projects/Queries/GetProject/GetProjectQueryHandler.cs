using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;

namespace EnterpriseDeveloperPortal.Application.Projects.Queries.GetProject;

/// <summary>Handles <see cref="GetProjectQuery"/> using an untracked read-only lookup to avoid change-tracker overhead.</summary>
public class GetProjectQueryHandler : IRequestHandler<GetProjectQuery, ProjectDto?>
{
    private readonly IProjectRepository _repository;

    public GetProjectQueryHandler(IProjectRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Uses the untracked read-only lookup to avoid change-tracker overhead;
    /// this handler never writes to the database.
    /// </summary>
    public async Task<ProjectDto?> Handle(GetProjectQuery request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetDomainByIdReadOnlyAsync(request.Id, cancellationToken);
        if (entity == null) return null;
        return new ProjectDto { Id = entity.Id, Name = entity.Name, Description = entity.Description, CategoryId = entity.CategoryId };
    }
}
