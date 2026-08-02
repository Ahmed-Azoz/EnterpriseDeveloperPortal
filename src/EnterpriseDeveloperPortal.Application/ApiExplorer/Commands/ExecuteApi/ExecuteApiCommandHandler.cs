using MediatR;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Commands.ExecuteApi;

/// <summary>
/// Handles <see cref="ExecuteApiCommand"/> by loading the Swagger document, resolving the target operation,
/// and delegating execution to <see cref="IApiExecutionService"/>.
/// </summary>
public class ExecuteApiCommandHandler : IRequestHandler<ExecuteApiCommand, Result<string>>
{
    private readonly ISwaggerReader _swaggerReader;
    private readonly IApiExecutionService _apiExecution;

    public ExecuteApiCommandHandler(ISwaggerReader swaggerReader, IApiExecutionService apiExecution)
    {
        _swaggerReader = swaggerReader;
        _apiExecution  = apiExecution;
    }

    public async Task<Result<string>> Handle(ExecuteApiCommand request, CancellationToken cancellationToken)
    {
        var swagger = await _swaggerReader.ReadAsync(request.SwaggerUrl, cancellationToken);
        if (swagger is null)
            return Result<string>.Failure("Failed to load Swagger document from the provided URL.");

        var operation = swagger.Operations
            .FirstOrDefault(o => o.Path == request.Path && o.OperationId == request.OperationId);

        if (operation is null)
            return Result<string>.Failure($"Operation '{request.OperationId}' at path '{request.Path}' was not found.");

        return await _apiExecution.ExecuteGetAsync(swagger, operation, request.QueryParameters, cancellationToken);
    }
}
