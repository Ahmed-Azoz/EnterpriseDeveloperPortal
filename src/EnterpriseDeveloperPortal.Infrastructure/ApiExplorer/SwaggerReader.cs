using System.Text.Json;
using System.Linq;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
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
    private readonly IUrlSecurityValidator       _urlValidator;
    private readonly ILogger<SwaggerReader>      _logger;

    // Tracks URL→cache-key pairs so InvalidateAll can find them
    private static readonly System.Collections.Concurrent.ConcurrentBag<string> _knownKeys = new();

    public SwaggerReader(
        HttpClient              client,
        IMemoryCache            cache,
        IOptions<PortalSettings> settings,
        IUrlSecurityValidator   urlValidator,
        ILogger<SwaggerReader>  logger)
    {
        _client       = client;
        _cache        = cache;
        _settings     = settings;
        _urlValidator = urlValidator;
        _logger       = logger;
    }

    public async Task<SwaggerApiDto?> ReadAsync(string swaggerUrl, CancellationToken cancellationToken = default)
    {
        if (!_urlValidator.IsSafe(swaggerUrl, out var reason))
        {
            _logger.LogWarning("SwaggerReader: rejected unsafe URL ({Reason}).", reason);
            return null;
        }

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
            SwaggerApiDto? dto;
            try
            {
                dto = ParseSwagger(swaggerUrl, json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SwaggerReader: failed to parse OpenAPI document at {Url}.", swaggerUrl);
                return null;
            }

            if (dto is not null)
            {
                _logger.LogInformation(
                    "SwaggerReader: resolved base URL {BaseUrl} from document {Url} ({OperationCount} operations).",
                    dto.BaseUrl, swaggerUrl, dto.Operations.Count);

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
        var baseUrl = ResolveBaseUrl(swaggerUrl, root);
        var swagger = new SwaggerApiDto { Url = swaggerUrl, BaseUrl = baseUrl, Title = title, Version = version };

        if (!root.TryGetProperty("paths", out var paths)) return swagger;

        // Supported HTTP methods per the OpenAPI 3 "path item object" spec.
        var supportedMethods = new[] { "get", "post", "put", "patch", "delete", "options", "head" };

        foreach (var pathProp in paths.EnumerateObject())
        {
            var path    = pathProp.Name;
            var pathObj = pathProp.Value;

            foreach (var op in pathObj.EnumerateObject())
            {
                var methodLower = op.Name.ToLowerInvariant();
                if (Array.IndexOf(supportedMethods, methodLower) < 0) continue;

                var method = methodLower.ToUpperInvariant();

                var opObj       = op.Value;
                var operationId = opObj.TryGetProperty("operationId", out var opId) ? opId.GetString() ?? string.Empty : string.Empty;
                var summary     = opObj.TryGetProperty("summary",     out var s)    ? s.GetString()    : null;
                var description = opObj.TryGetProperty("description", out var de)  ? de.GetString()   : null;
                var operation   = new SwaggerOperationDto
                {
                    Path = path, Method = method, OperationId = operationId,
                    Summary = summary, Description = description,
                };

                if (opObj.TryGetProperty("parameters", out var parameters))
                {
                    foreach (var p in parameters.EnumerateArray())
                    {
                        var name     = p.TryGetProperty("name",        out var n)  ? n.GetString()!        : string.Empty;
                        var @in      = p.TryGetProperty("in",          out var i)  ? i.GetString()!        : string.Empty;
                        var required = p.TryGetProperty("required",    out var r)  && r.GetBoolean();
                        var desc     = p.TryGetProperty("description", out var d)  ? d.GetString()         : null;
                        string? type = null;
                        List<string>? enumValues = null;

                        if (p.TryGetProperty("schema", out var sc))
                        {
                            if (sc.TryGetProperty("type", out var tp))
                                type = tp.GetString();

                            if (sc.TryGetProperty("enum", out var en) && en.ValueKind == JsonValueKind.Array)
                            {
                                enumValues = en.EnumerateArray()
                                    .Select(e => e.ToString())
                                    .Where(e => e is not null)
                                    .ToList();
                            }
                        }

                        operation.Parameters.Add(new SwaggerParameterDto
                        {
                            Name = name, In = @in, Required = required, Description = desc, Type = type,
                            EnumValues = enumValues,
                        });
                    }
                }

                swagger.Operations.Add(operation);
            }
        }

        return swagger;
    }

    /// <summary>
    /// Resolves the API's execution base URL from the OpenAPI document's <c>servers</c> array.
    /// <para>
    /// The first entry in <c>servers</c> is used, per the OpenAPI 3 convention. Its <c>url</c>
    /// may be absolute (e.g. <c>https://api.example.com/v1</c>) or relative
    /// (e.g. <c>/api/v3</c>); relative URLs are resolved against the ORIGIN of the OpenAPI
    /// document URL itself (scheme + host [+ port]), never against the document's full path,
    /// so a relative server such as <c>/api/v3</c> is preserved intact rather than discarded.
    /// </para>
    /// <para>
    /// Falls back to the OpenAPI document's own origin (with no path) if no <c>servers</c>
    /// entry is present, which matches the OpenAPI 3 default-server behavior.
    /// </para>
    /// </summary>
    private static string ResolveBaseUrl(string swaggerUrl, JsonElement root)
    {
        if (!Uri.TryCreate(swaggerUrl, UriKind.Absolute, out var swaggerUri))
        {
            // Shouldn't normally happen (validated upstream), but fail safe.
            return swaggerUrl;
        }

        string? serverUrl = null;

        if (root.TryGetProperty("servers", out var servers) &&
            servers.ValueKind == JsonValueKind.Array)
        {
            foreach (var server in servers.EnumerateArray())
            {
                if (server.TryGetProperty("url", out var u))
                {
                    var candidate = u.GetString();
                    if (!string.IsNullOrWhiteSpace(candidate))
                    {
                        serverUrl = candidate;
                        break;
                    }
                }
            }
        }

        if (string.IsNullOrWhiteSpace(serverUrl))
        {
            // OpenAPI 3 default: the document's own origin, no path.
            return swaggerUri.GetLeftPart(UriPartial.Authority);
        }

        // Absolute server URL — use as-is (trim trailing slash for consistent joining later).
        if (Uri.TryCreate(serverUrl, UriKind.Absolute, out var absoluteServerUri))
        {
            return absoluteServerUri.ToString().TrimEnd('/');
        }

        // Relative server URL (e.g. "/api/v3") — resolve against the OpenAPI document's
        // ORIGIN (scheme + host + port), not its full URL, so "/api/v3" is preserved
        // verbatim rather than merged/lost against the document's own path.
        var origin = swaggerUri.GetLeftPart(UriPartial.Authority);
        var resolved = new Uri(new Uri(origin), serverUrl);
        return resolved.ToString().TrimEnd('/');
    }

    private static string CacheKey(string url) => $"swagger:{url}";
}

