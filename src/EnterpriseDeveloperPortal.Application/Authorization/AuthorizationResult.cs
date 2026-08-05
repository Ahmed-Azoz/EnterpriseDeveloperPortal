namespace EnterpriseDeveloperPortal.Application.Authorization;

/// <summary>
/// The outcome of an <see cref="Interfaces.IAuthorizationEngine"/> evaluation.
/// </summary>
public sealed class AuthorizationResult
{
    public bool    IsAllowed { get; init; }
    public string  Reason    { get; init; } = string.Empty;

    /// <summary>The permission that determined the outcome, if any matched.</summary>
    public Guid?   MatchedPermissionId { get; init; }

    public static AuthorizationResult Allow(string reason, Guid? permissionId = null) =>
        new() { IsAllowed = true,  Reason = reason, MatchedPermissionId = permissionId };

    public static AuthorizationResult Deny(string reason) =>
        new() { IsAllowed = false, Reason = reason };
}
