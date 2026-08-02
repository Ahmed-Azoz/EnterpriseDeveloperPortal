namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Creates signed authentication tokens for authenticated users.
/// Implementations (one per host project) produce JWTs that carry the user's external ID
/// and their granted permissions as claims.
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Creates and signs a JWT for the specified user.
    /// </summary>
    /// <param name="externalUserId">The user's external identifier (stored as the <c>sub</c> claim).</param>
    /// <param name="permissions">
    /// The permission strings to embed as <c>perm</c> claims.
    /// If the list contains <c>"Admin"</c>, a standard <c>ClaimTypes.Role("Admin")</c> claim is also
    /// added so that the <c>AdminOnly</c> authorization policy is satisfied.
    /// </param>
    /// <returns>A signed JWT string ready to be returned to the client.</returns>
    string CreateToken(Guid externalUserId, IEnumerable<string> permissions);
}
