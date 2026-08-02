using MediatR;
using EnterpriseDeveloperPortal.Application.Projects.Dtos;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.CreateProjectIntegration;

/// <summary>Handles <see cref="CreateProjectIntegrationCommand"/> by persisting a new integration record and returning the created <see cref="ProjectIntegrationDto"/>.</summary>
public class CreateProjectIntegrationCommandHandler : IRequestHandler<CreateProjectIntegrationCommand, Result<ProjectIntegrationDto>>
{
    private readonly IProjectIntegrationRepository _repository;
    private readonly EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork _unitOfWork;

    public CreateProjectIntegrationCommandHandler(IProjectIntegrationRepository repository, EnterpriseDeveloperPortal.Application.Common.Interfaces.IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ProjectIntegrationDto>> Handle(CreateProjectIntegrationCommand request, CancellationToken cancellationToken)
    {
        var entity = new EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration { Id = Guid.NewGuid(), ProjectId = request.ProjectId, IntegrationType = request.IntegrationType, ConfigurationJson = request.ConfigurationJson };
        await _repository.AddDomainAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new ProjectIntegrationDto { Id = entity.Id, ProjectId = entity.ProjectId, IntegrationType = entity.IntegrationType, ConfigurationJson = entity.ConfigurationJson };
        return Result<ProjectIntegrationDto>.Success(dto);
    }
}
