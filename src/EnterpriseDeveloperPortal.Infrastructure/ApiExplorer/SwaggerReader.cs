using System.Text.Json;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Settings;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseDeveloperPortal.Infrastructure.ApiExplorer;

/// <summary>
/// Fetches and parses Swagger / OpenAPI documents, caching each document in
/// <see cref="IMemoryCache"/> by its URL to avoid repeated remote fetches.
/// <para>
/// Cache key  : <c>"swagger:{url}"</c><br/>
/// TTL        : <c>Portal:SwaggerCache:TtlMinutes</c> (default 10 minutes)<br/>
/// Invalidation: call <see cref="InvalidateCache"/> or <see cref="InvalidateAll"/>.
/// </para>
/// </summary>
public sealed class SwaggerReader : ISwaggerReader
{
    private readonly HttpClient                  _client;
    private readonly IMemoryCache                _cache;
    private readonly IOptions<PortalSettings>    _settings;
    private readonly ILogger<SwaggerReader>      _logger;

    // Tracks URL→cache-key pairs so InvalidateAll can find them
    private static readonly System.Collections.Concurrent.ConcurrentBag<string> _knownKeys = new();

    public SwaggerReader(
        HttpClient              client,
        IMemoryCache            cache,
        IOptions<PortalSettings> settings,
        ILogger<SwaggerReader>  logger)
    {
        _client   = client;
        _cache    = cache;
        _settings = settings;
        _logger   = logger;
    }

    public async Task<SwaggerApiDto?> ReadAsync(string swaggerUrl, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKey(swaggerUrl);

        if (_cache.TryGetValue(cacheKey, out SwaggerApiDto? cached) && cached is not null)
        {
            _logger.LogDebug("SwaggerReader: cache hit for {Url}.", swaggerUrl);
            return cached;
        }

        _logger.LogInformation("SwaggerReader: fetching {Url} from remote.", swaggerUrl);

        try
        {
            var resp = await _client.GetAsync(swaggerUrl, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("SwaggerReader: remote returned {Status} for {Url}.", resp.StatusCode, swaggerUrl);
                return null;
            }

            var json = await resp.Content.ReadAsStringAsync(cancellationToken);
            var dto  = ParseSwagger(swaggerUrl, json);

            if (dto is not null)
            {
                var ttl = TimeSpan.FromMinutes(_settings.Value.SwaggerCache.TtlMinutes);
                _cache.Set(cacheKey, dto, ttl);
                _knownKeys.Add(cacheKey);
                _logger.LogInformation("SwaggerReader: cached {Url} (TTL={Ttl}min).", swaggerUrl, ttl.TotalMinutes);
            }

            return dto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SwaggerReader: failed to fetch {Url}.", swaggerUrl);
            return null;
        }
    }

    public void InvalidateCache(string swaggerUrl)
    {
        _cache.Remove(CacheKey(swaggerUrl));
        _logger.LogInformation("SwaggerReader: invalidated cache for {Url}.", swaggerUrl);
    }

    public void InvalidateAll()
    {
        foreach (var key in _knownKeys)
            _cache.Remove(key);

        _logger.LogInformation("SwaggerReader: all Swagger cache entries invalidated.");
    }

    // ── Parser ────────────────────────────────────────────────────────────────

    private static SwaggerApiDto? ParseSwagger(string swaggerUrl, string json)
    {
        using var doc  = JsonDocument.Parse(json);
        var       root = doc.RootElement;

        if (!root.TryGetProperty("info", out var info)) return null;

        var title   = info.TryGetProperty("title",   out var t) ? t.GetString() : null;
        var version = info.TryGetProperty("version", out var v) ? v.GetString() : null;
        var swagger = new SwaggerApiDto { Url = swaggerUrl, Title = title, Version = version };

        if (!root.TryGetProperty("paths", out var paths)) return swagger;

        foreach (var pathProp in paths.EnumerateObject())
        {
            var path    = pathProp.Name;
            var pathObj = pathProp.Value;

            foreach (var op in pathObj.EnumerateObject())
            {
                var method = op.Name.ToUpperInvariant();
                if (method != "GET") continue;

                var opObj       = op.Value;
                var operationId = opObj.TryGetProperty("operationId", out var opId) ? opId.GetString() ?? string.Empty : string.Empty;
                var summary     = opObj.TryGetProperty("summary",     out var s)    ? s.GetString()    : null;
                var operation   = new SwaggerOperationDto { Path = path, Method = method, OperationId = operationId, Summary = summary };

                if (opObj.TryGetProperty("parameters", out var parameters))
                {
                    foreach (var p in parameters.EnumerateArray())
                    {
                        var name     = p.TryGetProperty("name",        out var n)  ? n.GetString()!        : string.Empty;
                        var @in      = p.TryGetProperty("in",          out var i)  ? i.GetString()!        : string.Empty;
                        var required = p.TryGetProperty("required",    out var r)  && r.GetBoolean();
                        var desc     = p.TryGetProperty("description", out var d)  ? d.GetString()         : null;
                        var type     = p.TryGetProperty("schema",      out var sc) && sc.TryGetProperty("type", out var tp)
                                       ? tp.GetString() : null;

                        operation.Parameters.Add(new SwaggerParameterDto
                        {
                            Name = name, In = @in, Required = required, Description = desc, Type = type,
                        });
                    }
                }

                swagger.Operations.Add(operation);
            }
        }

        return swagger;
    }

    private static string CacheKey(string url) => $"swagger:{url}";
}
