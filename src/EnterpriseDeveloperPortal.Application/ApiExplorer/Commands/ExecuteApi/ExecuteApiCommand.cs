using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Commands.ExecuteApi;

public record ExecuteApiCommand(
    string SwaggerUrl,
    string Path,
    string OperationId,
    Dictionary<string, string?> QueryParameters
) : IRequest<Result<string>>;
