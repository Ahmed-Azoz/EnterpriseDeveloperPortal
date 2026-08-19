using System.Net;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Hosting;

namespace EnterpriseDeveloperPortal.Infrastructure.Services;

/// <summary>
/// Server-side SSRF guard for externally-supplied API URLs (Base URL / Swagger URL).
/// <para>
/// Rules:
/// <list type="bullet">
///   <item>Only absolute <c>http</c>/<c>https</c> URLs are allowed.</item>
///   <item>Loopback, link-local, and private (RFC 1918) IP ranges are rejected in Production,
///         since a real deployment must never let an admin point the server at internal
///         infrastructure via a "public-looking" API connection.</item>
///   <item>In Development/Test, loopback is allowed so the local Test API fixture used by
///         automated E2E tests can be exercised deterministically. This is a documented,
///         environment-specific relaxation \u2014 not a Production behavior.</item>
/// </list>
/// </para>
/// </summary>
public sealed class SsrfUrlValidator : IUrlSecurityValidator
{
    private readonly IHostEnvironment _environment;

    public SsrfUrlValidator(IHostEnvironment environment) => _environment = environment;

    public bool IsSafe(string? url, out string reason)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            reason = "URL is required.";
            return false;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            reason = "URL is not a valid absolute URL.";
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            reason = "Only http and https URLs are allowed.";
            return false;
        }

        if (!IsHostAllowed(uri.Host))
        {
            reason = "Target host is not allowed.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    private bool IsHostAllowed(string host)
    {
        var isLoopbackName = host.Equals("localhost", StringComparison.OrdinalIgnoreCase);

        if (IPAddress.TryParse(host, out var ip))
        {
            if (IsPrivateOrReserved(ip))
                return _environment.IsDevelopment() || _environment.IsEnvironment("Test");

            return true;
        }

        if (isLoopbackName)
            return _environment.IsDevelopment() || _environment.IsEnvironment("Test");

        return true;
    }

    private static bool IsPrivateOrReserved(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip)) return true;

        var bytes = ip.GetAddressBytes();
        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            // 10.0.0.0/8
            if (bytes[0] == 10) return true;
            // 172.16.0.0/12
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return true;
            // 192.168.0.0/16
            if (bytes[0] == 192 && bytes[1] == 168) return true;
            // 169.254.0.0/16 (link-local)
            if (bytes[0] == 169 && bytes[1] == 254) return true;
            // 0.0.0.0/8
            if (bytes[0] == 0) return true;
        }
        else if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal)
        {
            return true;
        }

        return false;
    }
}
