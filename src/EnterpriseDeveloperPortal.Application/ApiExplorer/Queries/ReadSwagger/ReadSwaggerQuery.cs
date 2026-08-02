using MediatR;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Queries.ReadSwagger;

/// <summary>
/// Query that fetches and parses a Swagger / OpenAPI document from the given URL.
/// Returns a <see cref="Result{T}"/> carrying a <see cref="SwaggerApiDto"/> on success,
/// or error messages if the document could not be retrieved or parsed.
/// </summary>
/// <param name="Url">The absolute URL of the Swagger JSON or YAML endpoint.</param>
public record ReadSwaggerQuery(string Url) : IRequest<Result<SwaggerApiDto>>;
