using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Repositories;

public class ProjectIntegrationRepository : GenericRepository<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.ProjectIntegration, Guid>, Application.Projects.Interfaces.IProjectIntegrationRepository
{
    public ProjectIntegrationRepository(ApplicationDbContext context) : base(context)
    {
    }
    private static EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration MapToDomain(EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.ProjectIntegration p)
        => new EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration { Id = p.Id, ProjectId = p.ProjectId, IntegrationType = p.IntegrationType, ConfigurationJson = p.ConfigurationJson };

    private static EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.ProjectIntegration MapToPersistence(EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration d)
        => new EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.ProjectIntegration { Id = d.Id == default ? Guid.NewGuid() : d.Id, ProjectId = d.ProjectId, IntegrationType = d.IntegrationType, ConfigurationJson = d.ConfigurationJson };

    public async Task<EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration?> GetDomainByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await base.GetByIdAsync(id, cancellationToken);
        if (entity == null) return null;
        return MapToDomain(entity);
    }

    public async Task<IReadOnlyList<EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration>> GetAllDomainAsync(CancellationToken cancellationToken = default)
    {
        var list = await base.GetAllAsync(cancellationToken);
        return list.Select(MapToDomain).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration>> GetForProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var list = await _dbSet
            .AsNoTracking()
            .Where(i => i.ProjectId == projectId)
            .ToListAsync(cancellationToken);
        return list.Select(MapToDomain).ToList();
    }

    public async Task AddDomainAsync(EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration entity, CancellationToken cancellationToken = default)
    {
        var p = MapToPersistence(entity);
        await base.AddAsync(p, cancellationToken);
    }

    public async Task UpdateDomainAsync(EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration entity, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { entity.Id }, cancellationToken);
        if (existing == null) return;
        existing.IntegrationType = entity.IntegrationType;
        existing.ConfigurationJson = entity.ConfigurationJson;
        existing.ProjectId = entity.ProjectId;
        base.Update(existing);
    }

    public async Task RemoveDomainAsync(EnterpriseDeveloperPortal.Domain.Entities.ProjectIntegration entity, CancellationToken cancellationToken = default)
    {
        var existing = await _dbSet.FindAsync(new object[] { entity.Id }, cancellationToken);
        if (existing == null) return;
        existing.IsDeleted = true;
        base.Update(existing);
    }
}
