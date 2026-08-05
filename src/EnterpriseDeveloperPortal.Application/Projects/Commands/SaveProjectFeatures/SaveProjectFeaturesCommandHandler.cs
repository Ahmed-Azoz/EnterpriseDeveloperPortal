using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectFeatures;

public class SaveProjectFeaturesCommandHandler : IRequestHandler<SaveProjectFeaturesCommand, Result>
{
    private readonly IProjectEnvironmentRepository _environments;
    private readonly IUnitOfWork                   _unitOfWork;

    public SaveProjectFeaturesCommandHandler(
        IProjectEnvironmentRepository environments,
        IUnitOfWork                   unitOfWork)
    {
        _environments = environments;
        _unitOfWork   = unitOfWork;
    }

    public async Task<Result> Handle(SaveProjectFeaturesCommand request, CancellationToken cancellationToken)
    {
        var env = await _environments.GetByIdAsync(request.EnvironmentId, cancellationToken);
        if (env is null) return Result.Failure("Environment not found.");

        var features = new ProjectFeature
        {
            EnvironmentId      = request.EnvironmentId,
            SqlExplorerEnabled = request.SqlExplorerEnabled,
            ApiExplorerEnabled = request.ApiExplorerEnabled,
            UpdateEnabled      = request.UpdateEnabled,
            DeleteEnabled      = request.DeleteEnabled,
            AuditEnabled       = request.AuditEnabled,
            ExportEnabled      = request.ExportEnabled,
        };

        await _environments.SaveFeaturesAsync(features, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
