using MediatR;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Commands.ExecuteApi;

/// <summary>
/// Command that executes an HTTP GET request against a discovered Swagger operation and returns
/// the raw response body.
/// </summary>
/// <param name="SwaggerUrl">The absolute URL of the Swagger document for the target API.</param>
/// <param name="Path">The operation's URL path (e.g. <c>"/api/projects"</c>).</param>
/// <param name="OperationId">The unique operation identifier from the Swagger document.</param>
/// <param name="QueryParameters">Query-string parameters to pass to the operation.</param>
public record ExecuteApiCommand(
    string SwaggerUrl,
    string Path,
    string OperationId,
    Dictionary<string, string?> QueryParameters
) : IRequest<Result<string>>;
