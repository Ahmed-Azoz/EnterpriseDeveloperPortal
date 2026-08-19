using EnterpriseDeveloperPortal.Application.Authorization;
using EnterpriseDeveloperPortal.Application.Authorization.Interfaces;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Infrastructure.Authorization;

/// <summary>
/// Evaluates the full enterprise authorization chain:
/// <list type="number">
///   <item>User → Identity roles → <c>cfg.RolePermissions</c> → <c>cfg.Permissions</c></item>
///   <item>User → <c>cfg.PermissionAssignments</c> → <c>cfg.Permissions</c> (direct grants)</item>
/// </list>
/// For each candidate permission the engine checks:
/// resource match, action match, project/environment scope,
/// then applies Effect (Allow/Deny) and Priority resolution.
/// Deny always wins over Allow at equal priority; higher Priority overrides lower.
/// </summary>
public sealed class AuthorizationEngine : IAuthorizationEngine
{
    private readonly ApplicationDbContext          _db;
    private readonly ILogger<AuthorizationEngine>  _logger;

    public AuthorizationEngine(ApplicationDbContext db, ILogger<AuthorizationEngine> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task<AuthorizationResult> EvaluateAsync(
        AuthorizationRequest  request,
        CancellationToken     cancellationToken = default)
    {
        try
        {
            if (request.UserId is null)
                return AuthorizationResult.Deny("User is not authenticated.");

            // ── Administrator override ──────────────────────────────────────
            // The single authenticated user literally named "admin" (server-side identity,
            // never client-supplied) has unrestricted access to every project, environment,
            // resource, table action, and API method — bypassing all permission evaluation
            // below. This is intentionally the ONLY special case; every other user (including
            // any Admin-role or admin-like-named account) continues through the existing
            // deterministic permission evaluation unchanged.
            if (string.Equals(request.UserName, "admin", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug(
                    "AuthorizationEngine: administrator override granted for user={User}, op={Op}, " +
                    "resource={Type}:{Name}.", request.UserName, request.Operation, request.ResourceType, request.ResourceName);
                return AuthorizationResult.Allow("Administrator override — unrestricted access.");
            }

            // ── 1. Gather candidate permissions ─────────────────────────────

            // Tier classification (deterministic precedence model):
            //   DIRECT USER — permission is scoped to this specific user, bypassing role
            //                 membership entirely: 1b (PermissionAssignmentRecord) and
            //                 1c (PermissionRecord.SubjectUserId).
            //   ROLE        — permission is reached only via role membership: 1a (Identity
            //                 role claims) and 1d (project-scoped UserRoleRecord).
            var directCandidates = new List<PermissionRecord>();
            var roleCandidates   = new List<PermissionRecord>();

            // 1a. Via role membership — ROLE tier
            if (request.IdentityRoles.Count > 0)
            {
                var roleIds = await _db.Roles
                    .AsNoTracking()
                    .Where(r => request.IdentityRoles.Contains(r.Name))
                    .Select(r => r.Id)
                    .ToListAsync(cancellationToken);

                if (roleIds.Count > 0)
                {
                    var viaRoles = await _db.Set<RolePermissionRecord>()
                        .AsNoTracking()
                        .Include(rp => rp.Permission!.Resource)
                        .Where(rp => roleIds.Contains(rp.RoleId))
                        .Select(rp => rp.Permission!)
                        .ToListAsync(cancellationToken);

                    roleCandidates.AddRange(viaRoles.Where(p => p is not null));
                }
            }

            // 1b. Via direct user assignments (legacy: cfg.PermissionAssignments join table) — DIRECT tier
            var userIdGuid = request.UserId.Value;
            var direct = await _db.Set<PermissionAssignmentRecord>()
                .AsNoTracking()
                .Include(pa => pa.Permission!.Resource)
                .Where(pa => pa.SubjectUserId == userIdGuid && !pa.IsDeleted)
                .Select(pa => pa.Permission!)
                .ToListAsync(cancellationToken);

            directCandidates.AddRange(direct.Where(p => p is not null));

            // 1c. Via direct User + Project + Table + Action permissions — DIRECT tier
            // (PermissionRecord.SubjectUserId set directly on the permission row).
            var directOwned = await _db.Set<PermissionRecord>()
                .AsNoTracking()
                .Include(p => p.Resource)
                .Where(p => p.SubjectUserId == userIdGuid)
                .ToListAsync(cancellationToken);

            directCandidates.AddRange(directOwned.Where(p => p is not null));

            // 1d. Via project-scoped role membership (cfg.UserRoles -> cfg.RolePermissions -> cfg.Permissions) — ROLE tier.
            // This is independent of the Identity role claims used in step 1a, and is what allows
            // the same user to hold different project-scoped roles across different projects.
            var assignedRoleIds = await _db.Set<UserRoleRecord>()
                .AsNoTracking()
                .Where(ur => ur.UserId == userIdGuid)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);

            if (assignedRoleIds.Count > 0)
            {
                var viaUserRoles = await _db.Set<RolePermissionRecord>()
                    .AsNoTracking()
                    .Include(rp => rp.Permission!.Resource)
                    .Where(rp => assignedRoleIds.Contains(rp.RoleId))
                    .Select(rp => rp.Permission!)
                    .ToListAsync(cancellationToken);

                roleCandidates.AddRange(viaUserRoles.Where(p => p is not null));
            }

            // Deduplicate by Id within each tier (a user may reach the same permission via
            // multiple role paths, e.g. Identity role claim AND project-scoped UserRole).
            var uniqueDirect = directCandidates
                .Where(p => p is not null)
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .ToList();

            var uniqueRole = roleCandidates
                .Where(p => p is not null)
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .ToList();

            // ── 2. Filter to matching permissions ─────────────────────────────

            var matchingDirect = uniqueDirect.Where(p => Matches(p, request)).ToList();
            var matchingRole   = uniqueRole.Where(p => Matches(p, request)).ToList();

            if (matchingDirect.Count == 0 && matchingRole.Count == 0)
            {
                _logger.LogDebug(
                    "AuthorizationEngine: no matching permission for user={User}, op={Op}, " +
                    "resource={Type}:{Name}.", request.UserId, request.Operation, request.ResourceType, request.ResourceName);
                return AuthorizationResult.Deny(
                    $"No permission found for {request.Operation} on {request.ResourceType}:{request.ResourceName}.");
            }

            // Deterministic source-tier precedence:
            //   Tier 1: Direct User Deny   (highest Priority wins ties within tier)
            //   Tier 2: Direct User Allow  (highest Priority wins ties within tier)
            //   Tier 3: Role Deny          (highest Priority wins ties within tier)
            //   Tier 4: Role Allow         (highest Priority wins ties within tier)
            //   Tier 5: Default Deny
            // The source tier ALWAYS takes precedence over the numeric Priority field;
            // Priority only breaks ties between permissions in the SAME tier. A Role
            // permission must never override a matching Direct User permission.

            var directDeny = matchingDirect
                .Where(p => p.Effect == (int)PermissionEffect.Deny)
                .OrderByDescending(p => p.Priority)
                .FirstOrDefault();

            if (directDeny is not null)
            {
                _logger.LogInformation(
                    "AuthorizationEngine: DENIED (Direct User Deny) - user={User}, op={Op}, resource={R}, permission={P} (priority={Pr}).",
                    request.UserId, request.Operation,
                    $"{request.ResourceType}:{request.ResourceName}",
                    directDeny.Id, directDeny.Priority);

                return AuthorizationResult.Deny(
                    $"Access explicitly denied by direct user permission {directDeny.Id} (priority {directDeny.Priority}).");
            }

            var directAllow = matchingDirect
                .Where(p => p.Effect == (int)PermissionEffect.Allow)
                .OrderByDescending(p => p.Priority)
                .FirstOrDefault();

            if (directAllow is not null)
            {
                _logger.LogInformation(
                    "AuthorizationEngine: ALLOWED (Direct User Allow) - user={User}, op={Op}, resource={R}, permission={P} (priority={Pr}).",
                    request.UserId, request.Operation,
                    $"{request.ResourceType}:{request.ResourceName}",
                    directAllow.Id, directAllow.Priority);

                return AuthorizationResult.Allow(
                    $"Granted by direct user permission {directAllow.Id}.", directAllow.Id);
            }

            var roleDeny = matchingRole
                .Where(p => p.Effect == (int)PermissionEffect.Deny)
                .OrderByDescending(p => p.Priority)
                .FirstOrDefault();

            if (roleDeny is not null)
            {
                _logger.LogInformation(
                    "AuthorizationEngine: DENIED (Role Deny) - user={User}, op={Op}, resource={R}, permission={P} (priority={Pr}).",
                    request.UserId, request.Operation,
                    $"{request.ResourceType}:{request.ResourceName}",
                    roleDeny.Id, roleDeny.Priority);

                return AuthorizationResult.Deny(
                    $"Access denied by role permission {roleDeny.Id} (priority {roleDeny.Priority}).");
            }

            var roleAllow = matchingRole
                .Where(p => p.Effect == (int)PermissionEffect.Allow)
                .OrderByDescending(p => p.Priority)
                .FirstOrDefault();

            if (roleAllow is not null)
            {
                _logger.LogInformation(
                    "AuthorizationEngine: ALLOWED (Role Allow) - user={User}, op={Op}, resource={R}, permission={P} (priority={Pr}).",
                    request.UserId, request.Operation,
                    $"{request.ResourceType}:{request.ResourceName}",
                    roleAllow.Id, roleAllow.Priority);

                return AuthorizationResult.Allow(
                    $"Granted by role permission {roleAllow.Id}.", roleAllow.Id);
            }

            return AuthorizationResult.Deny("No effective grant found.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "AuthorizationEngine: unexpected error evaluating {User}/{Op}/{Resource}.",
                request.UserId, request.Operation, request.ResourceName);

            // Fail closed — any evaluation error is treated as a deny
            return AuthorizationResult.Deny("Authorization evaluation failed.");
        }
    }

    // ── Matching logic ────────────────────────────────────────────────────────

    private static bool Matches(PermissionRecord p, AuthorizationRequest req)
    {
        // Action must match (case-insensitive)
        if (!p.Action.Equals(req.Operation, StringComparison.OrdinalIgnoreCase))
            return false;

        // Resource match: prefer ResourceId → Resource entity;
        // fall back to legacy free-text fields.
        if (p.Resource is not null)
        {
            var resTypeName =
                ((Domain.Entities.ResourceType)p.Resource.ResourceType).ToString();

            if (!resTypeName.Equals(
                    req.ResourceType,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // SQL resource names may be stored as:
            // [dbo].[salary]
            // dbo.salary
            // dbo.[salary]
            // [dbo].salary
            // Normalize before comparing.
            if (!NormalizeResourceName(p.Resource.ResourceName)
                    .Equals(
                        NormalizeResourceName(req.ResourceName),
                        StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Environment scope
            // Environment scope
            if (req.EnvironmentId.HasValue)
            {
                if (!p.Resource.EnvironmentId.HasValue ||
                    p.Resource.EnvironmentId.Value != req.EnvironmentId.Value)
                {
                    return false;
                }
            }
        }
        else
        {
            // Legacy free-text match
            if (!p.ResourceType.Equals(
                    req.ResourceType,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!NormalizeResourceName(p.ResourceIdentifier)
                    .Equals(
                        NormalizeResourceName(req.ResourceName),
                        StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        // Project scope
        //
        // Direct user permissions must belong to the requested project.
        if (p.SubjectUserId.HasValue)
        {
            if (!req.ProjectId.HasValue ||
                p.ProjectId != req.ProjectId.Value)
            {
                return false;
            }
        }
        else if (p.ProjectId.HasValue &&
                 req.ProjectId.HasValue &&
                 p.ProjectId.Value != req.ProjectId.Value)
        {
            return false;
        }

        return true;
    }

    private static string NormalizeResourceName(string? resourceName)
    {
        if (string.IsNullOrWhiteSpace(resourceName))
            return string.Empty;

        return resourceName
            .Trim()
            .Replace("[", string.Empty)
            .Replace("]", string.Empty)
            .ToLowerInvariant();
    }
}
