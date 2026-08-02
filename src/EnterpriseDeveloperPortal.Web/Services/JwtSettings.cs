namespace EnterpriseDeveloperPortal.Web.Services;

/// <summary>
/// JWT configuration values — mirrors the [Jwt] section in appsettings.
/// Duplicated here so Web has no compile dependency on the Api project.
/// </summary>
public class JwtSettings
{
    public string Issuer { get; set; } = "EnterprisePortal";
    public string Audience { get; set; } = "EnterprisePortalClient";
    public string Secret { get; set; } = "please-change-this-secret-in-production";
    public int ExpiryMinutes { get; set; } = 60;
}
