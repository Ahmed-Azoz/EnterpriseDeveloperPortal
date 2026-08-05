namespace EnterpriseDeveloperPortal.Application.Authorization.Interfaces;

/// <summary>
/// Enterprise authorization engine.
/// Evaluates the full permission chain:
/// User → Identity Roles → RolePermission → Permission → Resource → Operation → Project → Environment
/// and User → PermissionAssignment → Permission (direct grants).
/// <para>
/// Deny always overrides Allow at the same priority.
/// Higher <c>Priority</c> value overrides lower at any effect.
/// </para>
/// </summary>
public interface IAuthorizationEngine
{
    /// <summary>
    /// Evaluates whether the caller described by <paramref name="request"/> is
    /// permitted to perform the requested operation.
    /// Never throws — returns <see cref="AuthorizationResult.Deny"/> on any internal error.
    /// </summary>
    Task<AuthorizationResult> EvaluateAsync(
        AuthorizationRequest  request,
        CancellationToken     cancellationToken = default);
}
