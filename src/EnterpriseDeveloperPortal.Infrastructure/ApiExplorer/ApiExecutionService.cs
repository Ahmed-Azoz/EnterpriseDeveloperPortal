using System.Text.Json;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using System.Net.Http;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;
using EnterpriseDeveloperPortal.Application.ApiExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Infrastructure.ApiExplorer;

public class ApiExecutionService : IApiExecutionService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ITokenService _tokenService;
    private readonly ICurrentUserService _currentUser;
    private readonly IMemoryCache _cache;

    public ApiExecutionService(IHttpClientFactory httpFactory, ITokenService tokenService, ICurrentUserService currentUser, IMemoryCache cache)
    {
        _httpFactory = httpFactory;
        _tokenService = tokenService;
        _currentUser = currentUser;
        _cache = cache;
    }

    public async Task<Result<string>> ExecuteGetAsync(SwaggerApiDto swagger, SwaggerOperationDto operation, Dictionary<string, string?> queryParameters, CancellationToken cancellationToken = default)
    {
        // Validate permission
        var resource = $"API:{operation.OperationId}";
        if (!_currentUser.Permissions.Contains($"{resource}:Invoke") && !_currentUser.Permissions.Contains("*:*") )
            return Result<string>.Failure("Forbidden");

        var client = _httpFactory.CreateClient();
        var url = BuildUrl(swagger.Url, operation.Path, queryParameters);

        // Token API support: if swagger.Url indicates a token provider, fetch token and cache
        if (IsTokenProvider(swagger.Url))
        {
            var token = await GetOrCreateTokenAsync(swagger.Url, cancellationToken);
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        var resp = await client.GetAsync(url, cancellationToken);
        var content = await resp.Content.ReadAsStringAsync(cancellationToken);
        return Result<string>.Success(content);
    }

    private string BuildUrl(string baseUrl, string path, Dictionary<string, string?> query)
    {
        var sb = new StringBuilder();
        sb.Append(baseUrl.TrimEnd('/'));
        if (!path.StartsWith('/')) sb.Append('/');
        sb.Append(path.TrimStart('/'));
        if (query != null && query.Count > 0)
        {
            var qs = string.Join('&', query.Where(kv => kv.Value != null).Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}"));
            if (!string.IsNullOrEmpty(qs)) sb.Append('?').Append(qs);
        }
        return sb.ToString();
    }

    private bool IsTokenProvider(string url)
    {
        // naive check for token provider host
        return url.Contains("token", StringComparison.OrdinalIgnoreCase) || url.Contains("oauth", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<string> GetOrCreateTokenAsync(string swaggerUrl, CancellationToken cancellationToken)
    {
        var cacheKey = $"token:{swaggerUrl}";
        if (_cache.TryGetValue(cacheKey, out string token)) return token;

        // Create token via token service using current user id and permissions
        var userId = _currentUser.UserId ?? Guid.Empty;
        token = _tokenService.CreateToken(userId, _currentUser.Permissions);

        _cache.Set(cacheKey, token, TimeSpan.FromMinutes(30));
        return token;
    }
}
