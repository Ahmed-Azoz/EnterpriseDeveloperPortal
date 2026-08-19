using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

/// <summary>
/// Manages <c>cfg.RolePermissions</c> join-table rows directly against
/// <see cref="ApplicationDbContext"/>, since <see cref="RolePermissionRecord"/> is a
/// pure join entity with a composite key and does not derive from <c>BaseEntity&lt;TKey&gt;</c>.
/// </summary>
public class RolePermissionRepository : IRolePermissionRepository
{
    private readonly ApplicationDbContext _context;

    public RolePermissionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(Guid roleId, Guid permissionId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<RolePermissionRecord>()
            .AsNoTracking()
            .AnyAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId, cancellationToken);
    }

    public async Task AssignAsync(Guid roleId, Guid permissionId, CancellationToken cancellationToken = default)
    {
        if (await ExistsAsync(roleId, permissionId, cancellationToken))
            return;

        await _context.Set<RolePermissionRecord>().AddAsync(new RolePermissionRecord
        {
            RoleId = roleId,
            PermissionId = permissionId
        }, cancellationToken);
    }

    public async Task RemoveAsync(Guid roleId, Guid permissionId, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Set<RolePermissionRecord>()
            .FirstOrDefaultAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId, cancellationToken);

        if (existing is not null)
            _context.Set<RolePermissionRecord>().Remove(existing);
    }

    public async Task<IReadOnlyList<Guid>> GetPermissionIdsForRoleAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<RolePermissionRecord>()
            .AsNoTracking()
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.PermissionId)
            .ToListAsync(cancellationToken);
    }
}
