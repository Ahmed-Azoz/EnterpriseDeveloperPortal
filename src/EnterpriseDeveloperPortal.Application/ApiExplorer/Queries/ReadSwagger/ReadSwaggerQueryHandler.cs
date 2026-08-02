using MediatR;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Queries.ReadSwagger;

/// <summary>Handles <see cref="ReadSwaggerQuery"/> by fetching and parsing the Swagger document at the given URL.</summary>
public class ReadSwaggerQueryHandler : IRequestHandler<ReadSwaggerQuery, Result<SwaggerApiDto>>
{
    private readonly EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces.ISwaggerReader _reader;

    public ReadSwaggerQueryHandler(EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces.ISwaggerReader reader)
    {
        _reader = reader;
    }

    public async Task<Result<SwaggerApiDto>> Handle(ReadSwaggerQuery request, CancellationToken cancellationToken)
    {
        var swagger = await _reader.ReadAsync(request.Url, cancellationToken);
        if (swagger == null) return Result<SwaggerApiDto>.Failure("Unable to read swagger");
        return Result<SwaggerApiDto>.Success(swagger);
    }
}
