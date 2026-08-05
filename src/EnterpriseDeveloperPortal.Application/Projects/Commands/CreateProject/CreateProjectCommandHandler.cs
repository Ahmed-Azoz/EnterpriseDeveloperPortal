using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProject;

/// <summary>
/// Creates a new project and automatically provisions the two fixed environments
/// (Production and Pre-Production) with empty sub-entity rows so the Details page
/// always has something to edit.
/// </summary>
public class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, ProjectDto>
{
    private readonly IProjectRepository            _projects;
    private readonly IProjectEnvironmentRepository _environments;
    private readonly IUnitOfWork                   _unitOfWork;

    public CreateProjectCommandHandler(
        IProjectRepository            projects,
        IProjectEnvironmentRepository environments,
        IUnitOfWork                   unitOfWork)
    {
        _projects     = projects;
        _environments = environments;
        _unitOfWork   = unitOfWork;
    }

    public async Task<ProjectDto> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var project = new Project
        {
            Id          = Guid.NewGuid(),
            Name        = request.Name,
            Description = request.Description,
            CategoryId  = request.CategoryId,
        };

        await _projects.AddDomainAsync(project, cancellationToken);

        // Provision both environments immediately so the Details page is always editable.
        var productionId    = Guid.NewGuid();
        var preProdId       = Guid.NewGuid();

        var environments = new[]
        {
            new ProjectEnvironment
            {
                Id              = productionId,
                ProjectId       = project.Id,
                EnvironmentType = EnvironmentType.Production,
                Name            = "Production",
                IsActive        = true,
                DatabaseConnection = new ProjectDatabaseConnection { EnvironmentId = productionId, ConnectionTimeout = 30 },
                ApiConfiguration   = new ProjectApiConfiguration   { EnvironmentId = productionId, TimeoutSeconds    = 30 },
                Features           = new ProjectFeature            { EnvironmentId = productionId, AuditEnabled      = true },
            },
            new ProjectEnvironment
            {
                Id              = preProdId,
                ProjectId       = project.Id,
                EnvironmentType = EnvironmentType.PreProduction,
                Name            = "Pre-Production",
                IsActive        = true,
                DatabaseConnection = new ProjectDatabaseConnection { EnvironmentId = preProdId, ConnectionTimeout = 30 },
                ApiConfiguration   = new ProjectApiConfiguration   { EnvironmentId = preProdId, TimeoutSeconds    = 30 },
                Features           = new ProjectFeature            { EnvironmentId = preProdId, AuditEnabled      = true },
            },
        };

        await _environments.AddRangeAsync(environments, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ProjectDto
        {
            Id          = project.Id,
            Name        = project.Name,
            Description = project.Description,
            CategoryId  = project.CategoryId,
        };
    }
}
