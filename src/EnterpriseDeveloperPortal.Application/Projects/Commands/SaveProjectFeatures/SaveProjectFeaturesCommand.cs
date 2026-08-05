using EnterpriseDeveloperPortal.SharedKernel.Results;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Projects.Commands.SaveProjectFeatures;

/// <summary>Saves the feature-flag settings for one environment.</summary>
public record SaveProjectFeaturesCommand(
    Guid EnvironmentId,
    bool SqlExplorerEnabled,
    bool ApiExplorerEnabled,
    bool UpdateEnabled,
    bool DeleteEnabled,
    bool AuditEnabled,
    bool ExportEnabled
) : IRequest<Result>;
