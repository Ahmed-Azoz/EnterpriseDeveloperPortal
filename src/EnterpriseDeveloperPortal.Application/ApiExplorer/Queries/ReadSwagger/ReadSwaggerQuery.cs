using MediatR;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Queries.ReadSwagger;

public record ReadSwaggerQuery(string Url) : IRequest<Result<SwaggerApiDto>>;
