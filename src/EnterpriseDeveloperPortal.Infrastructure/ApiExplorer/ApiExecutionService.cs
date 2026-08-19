using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.ApiExplorer;

/// <summary>
/// Executes HTTP GET requests against external project APIs.
/// <para>
/// Token acquisition flow (when <c>ProjectApiConfiguration.AuthenticationType == "ClientCredentials"</c>):
/// <list type="number">
///   <item>POST to <c>TokenApiUrl</c> with client_id + decrypted client_secret (OAuth2 client_credentials grant).</item>
///   <item>Parse <c>access_token</c> and <c>expires_in</c> from the JSON response.</item>
///   <item>Cache the token by environment ID until expiry (minus 60-second safety margin).</item>
///   <item>Inject as <c>Authorization: Bearer {token}</c> on every subsequent call.</item>
/// </list>
/// Secrets are decrypted at call time via <see cref="IEncryptionService"/> and never logged.
/// </para>
/// </summary>
public sealed class ApiExecutionService : IApiExecutionService
{
    private readonly IHttpClientFactory              _httpFactory;
    private readonly IEncryptionService              _encryption;
    private readonly IUrlSecurityValidator           _urlValidator;
    private readonly IMemoryCache                    _cache;
    private readonly ILogger<ApiExecutionService>    _logger;

    public ApiExecutionService(
        IHttpClientFactory           httpFactory,
        IEncryptionService           encryption,
        IUrlSecurityValidator        urlValidator,
        IMemoryCache                 cache,
        ILogger<ApiExecutionService> logger)
    {
        _httpFactory  = httpFactory;
        _urlValidator = urlValidator;
        _encryption  = encryption;
        _cache       = cache;
        _logger      = logger;
    }

    // ── Legacy overload (manual-URL flow, backward-compatible) ────────────────

    /// <inheritdoc/>
    public async Task<Result<string>> ExecuteGetAsync(
        SwaggerApiDto               swagger,
        SwaggerOperationDto         operation,
        Dictionary<string, string?> queryParameters,
        CancellationToken           cancellationToken = default)
    {
        var rich = await ExecuteGetAsync(swagger, operation, queryParameters,
                                         apiConfig: null, cancellationToken);

        if (!rich.Succeeded)
            return Result<string>.Failure(rich.Errors);

        return Result<string>.Success(rich.Value?.Body ?? string.Empty);
    }

    // ── Rich overload (environment-driven flow) ───────────────────────────────

    /// <inheritdoc/>
    public async Task<Result<ApiExecutionResult>> ExecuteGetAsync(
        SwaggerApiDto                swagger,
        SwaggerOperationDto          operation,
        Dictionary<string, string?>  queryParameters,
        ProjectApiConfiguration?     apiConfig,
        CancellationToken            cancellationToken = default)
    {
        try
        {
            var client = _httpFactory.CreateClient("ApiExplorer");
            client.Timeout = TimeSpan.FromSeconds(apiConfig?.TimeoutSeconds > 0 ? apiConfig.TimeoutSeconds : 30);

            // Inject authorization token when configured
            if (apiConfig is not null)
                await InjectTokenAsync(client, apiConfig, cancellationToken);

            // Build target URL from the resolved OpenAPI "servers" base URL (NOT the
            // openapi.json document URL itself) + the operation's path, e.g.:
            //   BaseUrl: https://petstore3.swagger.io/api/v3
            //   Path:    /pet/findByStatus
            //   => https://petstore3.swagger.io/api/v3/pet/findByStatus
            string url;
            try
            {
                url = BuildUrl(swagger.BaseUrl, operation, queryParameters);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ApiExecutionService: failed to construct target URL for {OperationId} (base={BaseUrl}, path={Path}).",
                    operation.OperationId, swagger.BaseUrl, operation.Path);
                return Result<ApiExecutionResult>.Failure("Failed to construct the request URL.");
            }

            _logger.LogInformation("ApiExecutionService: resolved {Method} {OperationId} -> {Url}", operation.Method, operation.OperationId, url);

            if (!_urlValidator.IsSafe(url, out var urlReason))
            {
                _logger.LogWarning("ApiExecutionService: rejected unsafe target URL for {OperationId}: {Reason}", operation.OperationId, urlReason);
                return Result<ApiExecutionResult>.Failure($"Target URL rejected: {urlReason}");
            }

            var httpMethod = ResolveHttpMethod(operation.Method);

            var sw = Stopwatch.StartNew();
            using var httpRequest = new HttpRequestMessage(httpMethod, url);
            var resp = await client.SendAsync(httpRequest, cancellationToken);
            sw.Stop();

            var body      = await resp.Content.ReadAsStringAsync(cancellationToken);
            var bodyBytes = System.Text.Encoding.UTF8.GetByteCount(body);

            _logger.LogInformation(
                "ApiExecutionService: {Method} {Url} completed with status {Status} in {Ms}ms ({Bytes}B).",
                httpMethod.Method, url, (int)resp.StatusCode, sw.ElapsedMilliseconds, bodyBytes);

            return Result<ApiExecutionResult>.Success(new ApiExecutionResult
            {
                Body              = body,
                StatusCode        = (int)resp.StatusCode,
                ResponseSizeBytes = bodyBytes,
                Duration          = sw.Elapsed,
                IsSuccess         = resp.IsSuccessStatusCode,
            });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "ApiExecutionService: HTTP request failed for {OperationId}.", operation.OperationId);
            return Result<ApiExecutionResult>.Failure($"HTTP request failed: {ex.Message}");
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "ApiExecutionService: request timed out for {OperationId}.", operation.OperationId);
            return Result<ApiExecutionResult>.Failure("Request timed out.");
        }
        catch (Exception ex)
        {
            // Any other unexpected exception (e.g. response parsing, DNS resolution,
            // TLS handshake failures, etc.) must not escape and become an opaque
            // global-handler 500 that the API Explorer UI cannot render as JSON.
            // Log the full exception/stack trace for diagnostics and return a safe,
            // descriptive failure the controller can surface to the caller.
            _logger.LogError(ex, "ApiExecutionService: unexpected error executing {Method} {OperationId}.",
                operation.Method, operation.OperationId);
            return Result<ApiExecutionResult>.Failure("An unexpected error occurred while executing the API request.");
        }
    }

    // ── Token acquisition ─────────────────────────────────────────────────────

    private async Task InjectTokenAsync(
        HttpClient               client,
        ProjectApiConfiguration  apiConfig,
        CancellationToken        cancellationToken)
    {
        var authType = apiConfig.AuthenticationType ?? "None";

        if (authType.Equals("ClientCredentials", StringComparison.OrdinalIgnoreCase))
        {
            var token = await GetClientCredentialsTokenAsync(apiConfig, cancellationToken);
            if (token is not null)
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
        }
        else if (authType.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
        {
            // Prefer the dedicated bearer-token field; fall back to the legacy
            // "secret-as-bearer" convention for backward compatibility.
            var raw = apiConfig.EncryptedBearerToken ?? apiConfig.EncryptedClientSecret;
            var bearer = raw is null ? null : _encryption.TryDecrypt(raw);
            if (bearer is not null)
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", bearer);
        }
        else if (authType.Equals("Basic", StringComparison.OrdinalIgnoreCase)
                 && !string.IsNullOrEmpty(apiConfig.EncryptedBasicPassword))
        {
            var password = _encryption.TryDecrypt(apiConfig.EncryptedBasicPassword);
            if (password is not null)
            {
                var raw = $"{apiConfig.BasicUsername}:{password}";
                var encoded = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(raw));
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Basic", encoded);
            }
        }
        else if (authType.Equals("ApiKey", StringComparison.OrdinalIgnoreCase)
                 && !string.IsNullOrEmpty(apiConfig.EncryptedApiKey)
                 && !string.IsNullOrEmpty(apiConfig.ApiKeyHeaderName))
        {
            var apiKey = _encryption.TryDecrypt(apiConfig.EncryptedApiKey);
            if (apiKey is not null)
            {
                client.DefaultRequestHeaders.Remove(apiConfig.ApiKeyHeaderName);
                client.DefaultRequestHeaders.TryAddWithoutValidation(apiConfig.ApiKeyHeaderName, apiKey);
            }
        }
        // "None" → no auth header
    }

    private async Task<string?> GetClientCredentialsTokenAsync(
        ProjectApiConfiguration apiConfig,
        CancellationToken       cancellationToken)
    {
        var cacheKey = $"ext-token:{apiConfig.EnvironmentId}";
        if (_cache.TryGetValue(cacheKey, out string? cached) && cached is not null)
            return cached;

        if (string.IsNullOrEmpty(apiConfig.TokenApiUrl) || string.IsNullOrEmpty(apiConfig.ClientId))
        {
            _logger.LogWarning("ApiExecutionService: ClientCredentials configured but TokenApiUrl or ClientId is missing.");
            return null;
        }

        var secret = _encryption.TryDecrypt(apiConfig.EncryptedClientSecret);
        if (secret is null)
        {
            _logger.LogWarning("ApiExecutionService: cannot decrypt client secret for environment {Id}.", apiConfig.EnvironmentId);
            return null;
        }

        try
        {
            var tokenClient = _httpFactory.CreateClient("TokenAcquisition");
            var form = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type",    "client_credentials"),
                new KeyValuePair<string, string>("client_id",     apiConfig.ClientId),
                new KeyValuePair<string, string>("client_secret", secret),
            });

            var resp = await tokenClient.PostAsync(apiConfig.TokenApiUrl, form, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("ApiExecutionService: token endpoint returned {Status}.", resp.StatusCode);
                return null;
            }

            var json = await resp.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var token     = root.TryGetProperty("access_token",  out var t) ? t.GetString() : null;
            var expiresIn = root.TryGetProperty("expires_in",    out var e) ? e.GetInt32()  : 3600;

            if (token is null)
            {
                _logger.LogWarning("ApiExecutionService: token response did not contain access_token.");
                return null;
            }

            // Cache until expiry minus 60-second safety margin
            var ttl = TimeSpan.FromSeconds(Math.Max(expiresIn - 60, 30));
            _cache.Set(cacheKey, token, ttl);

            _logger.LogDebug("ApiExecutionService: cached token for environment {Id}, TTL={Ttl}.", apiConfig.EnvironmentId, ttl);
            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ApiExecutionService: token acquisition failed for environment {Id}.", apiConfig.EnvironmentId);
            return null;
        }
    }

    // ── URL builder ───────────────────────────────────────────────────────────

    private static HttpMethod ResolveHttpMethod(string? method) => method?.Trim().ToUpperInvariant() switch
    {
        "GET"     => HttpMethod.Get,
        "POST"    => HttpMethod.Post,
        "PUT"     => HttpMethod.Put,
        "PATCH"   => HttpMethod.Patch,
        "DELETE"  => HttpMethod.Delete,
        "OPTIONS" => HttpMethod.Options,
        "HEAD"    => HttpMethod.Head,
        _         => HttpMethod.Get,
    };

    private static string BuildUrl(string baseUrl, SwaggerOperationDto operation, Dictionary<string, string?> query)
    {
        var path = operation.Path;

        var pathParamNames = operation.Parameters
            .Where(p => string.Equals(p.In, "path", StringComparison.OrdinalIgnoreCase))
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var remainingQuery = new Dictionary<string, string?>(query, StringComparer.OrdinalIgnoreCase);

        foreach (var paramName in pathParamNames)
        {
            var token = "{" + paramName + "}";
            if (path.Contains(token, StringComparison.Ordinal) &&
                remainingQuery.TryGetValue(paramName, out var value) && value is not null)
            {
                path = path.Replace(token, Uri.EscapeDataString(value), StringComparison.Ordinal);
                remainingQuery.Remove(paramName);
            }
        }

        query = remainingQuery;

        var sb = new System.Text.StringBuilder();

        // baseUrl is the already-resolved OpenAPI "servers" base URL
        // (e.g. https://petstore3.swagger.io/api/v3) — see SwaggerReader.ResolveBaseUrl.
        // It must be used verbatim; do not strip any path segment such as "/api/v3".
        sb.Append(baseUrl.TrimEnd('/'));
        sb.Append('/');
        sb.Append(path.TrimStart('/'));

        if (query is { Count: > 0 })
        {
            var qs = string.Join('&', query
                .Where(kv => kv.Value is not null)
                .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}"));
            if (!string.IsNullOrEmpty(qs)) sb.Append('?').Append(qs);
        }

        return sb.ToString();
    }
}
