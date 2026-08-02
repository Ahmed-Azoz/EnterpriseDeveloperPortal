using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using Domain = EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProject;

/// <summary>Handles <see cref="CreateProjectCommand"/> by persisting a new project and returning the created <see cref="ProjectDto"/>.</summary>
public class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, ProjectDto>
{
    private readonly IProjectRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProjectCommandHandler(IProjectRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ProjectDto> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var entity = new EnterpriseDeveloperPortal.Domain.Entities.Project { Id = Guid.NewGuid(), Name = request.Name, Description = request.Description, CategoryId = request.CategoryId };

        await _repository.AddDomainAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ProjectDto { Id = entity.Id, Name = entity.Name, Description = entity.Description, CategoryId = entity.CategoryId };
    }
}
