using EnterpriseDeveloperPortal.Application.Permissions.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

/// <summary>
/// Manages <c>cfg.PermissionAssignments</c> rows (direct user grants) against
/// <see cref="ApplicationDbContext"/>. <see cref="PermissionAssignmentRecord"/> derives from
/// <c>BaseEntity&lt;Guid&gt;</c>, so removal is a soft-delete consistent with the rest of the schema.
/// </summary>
public class PermissionAssignmentRepository : IPermissionAssignmentRepository
{
    private readonly ApplicationDbContext _context;

    public PermissionAssignmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(Guid subjectUserId, Guid permissionId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<PermissionAssignmentRecord>()
            .AsNoTracking()
            .AnyAsync(pa => pa.SubjectUserId == subjectUserId && pa.PermissionId == permissionId && !pa.IsDeleted, cancellationToken);
    }

    public async Task AssignAsync(Guid subjectUserId, Guid permissionId, CancellationToken cancellationToken = default)
    {
        if (await ExistsAsync(subjectUserId, permissionId, cancellationToken))
            return;

        await _context.Set<PermissionAssignmentRecord>().AddAsync(new PermissionAssignmentRecord
        {
            Id = Guid.NewGuid(),
            SubjectUserId = subjectUserId,
            PermissionId = permissionId
        }, cancellationToken);
    }

    public async Task RemoveAsync(Guid subjectUserId, Guid permissionId, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Set<PermissionAssignmentRecord>()
            .FirstOrDefaultAsync(pa => pa.SubjectUserId == subjectUserId && pa.PermissionId == permissionId && !pa.IsDeleted, cancellationToken);

        if (existing is not null)
        {
            existing.IsDeleted = true;
            _context.Set<PermissionAssignmentRecord>().Update(existing);
        }
    }

    public async Task<IReadOnlyList<Guid>> GetPermissionIdsForUserAsync(Guid subjectUserId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<PermissionAssignmentRecord>()
            .AsNoTracking()
            .Where(pa => pa.SubjectUserId == subjectUserId && !pa.IsDeleted)
            .Select(pa => pa.PermissionId)
            .ToListAsync(cancellationToken);
    }
}
