using MediatR;

namespace EnterpriseDeveloperPortal.Application.Permissions.Queries.GetRoleIdsForUser;

/// <summary>Returns the role IDs currently assigned directly to the given user.</summary>
/// <param name="UserId">The Identity user to look up role assignments for.</param>
public record GetRoleIdsForUserQuery(Guid UserId) : IRequest<IReadOnlyList<Guid>>;
