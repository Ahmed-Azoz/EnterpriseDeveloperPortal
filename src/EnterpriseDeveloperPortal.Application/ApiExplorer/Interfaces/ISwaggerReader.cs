using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;

public interface ISwaggerReader
{
    Task<SwaggerApiDto?> ReadAsync(string swaggerUrl, CancellationToken cancellationToken = default);
}
