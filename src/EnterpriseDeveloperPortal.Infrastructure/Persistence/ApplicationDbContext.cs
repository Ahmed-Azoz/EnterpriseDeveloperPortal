using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Category> Categories { get; set; } = default!;
    public DbSet<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.Project> Projects { get; set; } = default!;
    public DbSet<EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities.ProjectIntegration> ProjectIntegrations { get; set; } = default!;
    public DbSet<EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations.ExampleEntity> ExampleEntities { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Apply configurations from this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Apply global query filters for soft-delete
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            if (clrType == null) continue;

            if (typeof(BaseEntity<Guid>).IsAssignableFrom(clrType))
            {
                var method = typeof(ApplicationDbContext).GetMethod(nameof(ApplySoftDeleteFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    ?.MakeGenericMethod(clrType);
                method?.Invoke(null, new object[] { modelBuilder });
            }
        }

        base.OnModelCreating(modelBuilder);
    }

    private static void ApplySoftDeleteFilter<TEntity>(ModelBuilder builder) where TEntity : BaseEntity<Guid>
    {
        builder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries()
                     .Where(e => e.Entity is BaseEntity<Guid> && (e.State == EntityState.Added || e.State == EntityState.Modified)))
        {
            var entity = (BaseEntity<Guid>)entry.Entity;
            if (entry.State == EntityState.Added)
            {
                entity.CreationTime = DateTime.UtcNow;
            }
            else
            {
                entity.LastModificationTime = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
