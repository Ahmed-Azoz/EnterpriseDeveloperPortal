namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Validates externally-supplied URLs (API BaseUrl / Swagger URL) before the server
/// makes an outbound HTTP request, to reduce Server-Side Request Forgery (SSRF) risk.
/// </summary>
public interface IUrlSecurityValidator
{
    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="url"/> is a well-formed absolute
    /// http/https URL that is safe to call from the server. When <see langword="false"/>,
    /// <paramref name="reason"/> contains a safe (non-sensitive) explanation.
    /// </summary>
    bool IsSafe(string? url, out string reason);
}
