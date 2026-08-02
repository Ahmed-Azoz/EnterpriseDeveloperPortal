using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;

public interface IApiExecutionService
{
    Task<Result<string>> ExecuteGetAsync(SwaggerApiDto swagger, SwaggerOperationDto operation, Dictionary<string, string?> queryParameters, CancellationToken cancellationToken = default);
}
