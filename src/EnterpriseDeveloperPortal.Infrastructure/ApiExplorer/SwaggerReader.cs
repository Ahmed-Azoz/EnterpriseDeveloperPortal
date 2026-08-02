using System.Text.Json;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;

namespace EnterpriseDeveloperPortal.Infrastructure.ApiExplorer;

public class SwaggerReader : ISwaggerReader
{
    private readonly HttpClient _client;

    public SwaggerReader(HttpClient client)
    {
        _client = client;
    }

    public async Task<SwaggerApiDto?> ReadAsync(string swaggerUrl, CancellationToken cancellationToken = default)
    {
        var resp = await _client.GetAsync(swaggerUrl, cancellationToken);
        if (!resp.IsSuccessStatusCode) return null;
        var json = await resp.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var info = root.GetProperty("info");
        var title = info.GetProperty("title").GetString();
        var version = info.GetProperty("version").GetString();

        var swagger = new SwaggerApiDto { Url = swaggerUrl, Title = title, Version = version };

        if (root.TryGetProperty("paths", out var paths))
        {
            foreach (var pathProp in paths.EnumerateObject())
            {
                var path = pathProp.Name;
                var pathObj = pathProp.Value;
                foreach (var op in pathObj.EnumerateObject())
                {
                    var method = op.Name.ToUpperInvariant();
                    if (method != "GET") continue; // only import GET

                    var opObj = op.Value;
                    var operationId = opObj.TryGetProperty("operationId", out var opId) ? opId.GetString() ?? string.Empty : string.Empty;
                    var summary = opObj.TryGetProperty("summary", out var s) ? s.GetString() : null;

                    var operation = new SwaggerOperationDto { Path = path, Method = method, OperationId = operationId, Summary = summary };

                    if (opObj.TryGetProperty("parameters", out var parameters))
                    {
                        foreach (var p in parameters.EnumerateArray())
                        {
                            var name = p.GetProperty("name").GetString()!;
                            var @in = p.GetProperty("in").GetString()!;
                            var required = p.TryGetProperty("required", out var r) && r.GetBoolean();
                            var desc = p.TryGetProperty("description", out var d) ? d.GetString() : null;
                            var type = p.TryGetProperty("schema", out var s2) && s2.TryGetProperty("type", out var t) ? t.GetString() : null;
                            operation.Parameters.Add(new SwaggerParameterDto { Name = name, In = @in, Required = required, Description = desc, Type = type });
                        }
                    }

                    swagger.Operations.Add(operation);
                }
            }
        }

        return swagger;
    }
}
