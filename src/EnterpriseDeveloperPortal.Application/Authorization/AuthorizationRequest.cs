namespace EnterpriseDeveloperPortal.Application.Authorization;

/// <summary>
/// Describes the access check the <see cref="Interfaces.IAuthorizationEngine"/> must evaluate.
/// </summary>
public sealed class AuthorizationRequest
{
    /// <summary>The identity user ID of the caller (from <c>ICurrentUserService.UserId</c>).</summary>
    public Guid? UserId { get; init; }

    /// <summary>
    /// The authenticated username of the caller (from <c>ICurrentUserService.UserName</c> or the
    /// equivalent server-side claim). Used exclusively to detect the special-cased literal
    /// <c>"admin"</c> account for the unrestricted administrator override — never sourced from
    /// client-supplied input.
    /// </summary>
    public string? UserName { get; init; }

    /// <summary>
    /// The role names held by the caller in ASP.NET Core Identity
    /// (from <c>ClaimTypes.Role</c> claims in the current principal).
    /// </summary>
    public IReadOnlyList<string> IdentityRoles { get; init; } = Array.Empty<string>();

    /// <summary>
    /// The operation being attempted.
    /// Supported values: SELECT, UPDATE, DELETE, GET, POST, PUT, EXECUTE.
    /// </summary>
    public string Operation { get; init; } = null!;

    /// <summary>Resource category (Table, API, View).</summary>
    public string ResourceType { get; init; } = null!;

    /// <summary>The specific resource name (e.g. table name, endpoint path).</summary>
    public string ResourceName { get; init; } = null!;

    /// <summary>Project scope. Null means any project.</summary>
    public Guid? ProjectId { get; init; }

    /// <summary>Environment scope. Null means any environment.</summary>
    public Guid? EnvironmentId { get; init; }
}
