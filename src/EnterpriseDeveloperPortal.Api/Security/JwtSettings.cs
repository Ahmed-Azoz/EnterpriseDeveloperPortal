namespace EnterpriseDeveloperPortal.Api.Security;

public class JwtSettings
{
    public string Issuer { get; set; } = "EnterprisePortal";
    public string Audience { get; set; } = "EnterprisePortalClient";
    public string Secret { get; set; } = "please-change-this-secret-in-production";
    public int ExpiryMinutes { get; set; } = 60;
}
