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

            // ── 1. Gather candidate permissions ───────────────────────────────

            var candidates = new List<PermissionRecord>();

            // 1a. Via role membership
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

                    candidates.AddRange(viaRoles.Where(p => p is not null));
                }
            }

            // 1b. Via direct user assignments
            var userIdGuid = request.UserId.Value;
            var direct = await _db.Set<PermissionAssignmentRecord>()
                .AsNoTracking()
                .Include(pa => pa.Permission!.Resource)
                .Where(pa => pa.SubjectUserId == userIdGuid && !pa.IsDeleted)
                .Select(pa => pa.Permission!)
                .ToListAsync(cancellationToken);

            candidates.AddRange(direct.Where(p => p is not null));

            // Deduplicate by Id (a user may get the same permission via role AND direct)
            var unique = candidates
                .Where(p => p is not null)
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .ToList();

            // ── 2. Filter to matching permissions ─────────────────────────────

            var matching = unique.Where(p => Matches(p, request)).ToList();

            if (matching.Count == 0)
            {
                _logger.LogDebug(
                    "AuthorizationEngine: no matching permission for user={User}, op={Op}, " +
                    "resource={Type}:{Name}.", request.UserId, request.Operation, request.ResourceType, request.ResourceName);
                return AuthorizationResult.Deny(
                    $"No permission found for {request.Operation} on {request.ResourceType}:{request.ResourceName}.");
            }

            // ── 3. Resolve Allow / Deny by priority ───────────────────────────

            // Group by effect; within each group pick the highest priority
            var bestDeny  = matching
                .Where(p => p.Effect == (int)PermissionEffect.Deny)
                .OrderByDescending(p => p.Priority)
                .FirstOrDefault();

            var bestAllow = matching
                .Where(p => p.Effect == (int)PermissionEffect.Allow)
                .OrderByDescending(p => p.Priority)
                .FirstOrDefault();

            // Deny wins at equal or higher priority
            if (bestDeny is not null)
            {
                if (bestAllow is null || bestDeny.Priority >= bestAllow.Priority)
                {
                    _logger.LogInformation(
                        "AuthorizationEngine: DENIED — user={User}, op={Op}, resource={R}, " +
                        "permission={P} (priority={Pr}).",
                        request.UserId, request.Operation,
                        $"{request.ResourceType}:{request.ResourceName}",
                        bestDeny.Id, bestDeny.Priority);

                    return AuthorizationResult.Deny(
                        $"Access explicitly denied (permission {bestDeny.Id}, priority {bestDeny.Priority}).");
                }
            }

            if (bestAllow is not null)
            {
                _logger.LogInformation(
                    "AuthorizationEngine: ALLOWED — user={User}, op={Op}, resource={R}, " +
                    "permission={P} (priority={Pr}).",
                    request.UserId, request.Operation,
                    $"{request.ResourceType}:{request.ResourceName}",
                    bestAllow.Id, bestAllow.Priority);

                return AuthorizationResult.Allow(
                    $"Granted by permission {bestAllow.Id}.", bestAllow.Id);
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

        // Resource match: prefer ResourceId → Resource entity; fall back to free-text fields
        if (p.Resource is not null)
        {
            var resTypeName = ((Domain.Entities.ResourceType)p.Resource.ResourceType).ToString();
            if (!resTypeName.Equals(req.ResourceType, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!p.Resource.ResourceName.Equals(req.ResourceName, StringComparison.OrdinalIgnoreCase))
                return false;

            // Environment scope from Resource
            if (p.Resource.EnvironmentId.HasValue && req.EnvironmentId.HasValue
                && p.Resource.EnvironmentId.Value != req.EnvironmentId.Value)
                return false;
        }
        else
        {
            // Legacy free-text match
            if (!p.ResourceType.Equals(req.ResourceType, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!p.ResourceIdentifier.Equals(req.ResourceName, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        // Project scope: null = system-wide (matches any project)
        if (p.ProjectId.HasValue && req.ProjectId.HasValue
            && p.ProjectId.Value != req.ProjectId.Value)
            return false;

        return true;
    }
}
