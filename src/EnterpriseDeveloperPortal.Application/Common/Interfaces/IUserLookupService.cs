namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Abstraction over Identity user lookups needed by the Permissions module.
/// Implemented in Infrastructure using <c>UserManager&lt;IdentityUser&gt;</c> so the
/// Application layer has no direct dependency on ASP.NET Core Identity.
/// </summary>
public interface IUserLookupService
{
    /// <summary>Returns whether a user with the given ID exists in the Identity store.</summary>
    Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Returns all users in the Identity store for use in admin dropdowns (Id + display name).</summary>
    Task<IReadOnlyList<UserSummary>> GetAllAsync(CancellationToken cancellationToken = default);
}

/// <summary>Minimal user projection used for admin dropdowns.</summary>
public sealed record UserSummary(Guid Id, string? UserName, string? Email);
