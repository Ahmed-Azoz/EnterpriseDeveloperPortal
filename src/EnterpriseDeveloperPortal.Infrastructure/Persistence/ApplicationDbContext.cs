using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Enterprise Developer Portal.
/// Applies global soft-delete filters, automatic timestamp population,
/// and <see cref="AuditableEntity{TKey}"/> auditor tracking.
/// </summary>
public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentUserService? _currentUserService;

    /// <summary>
    /// Initialises the context. <paramref name="currentUserService"/> is optional
    /// so that design-time factories and test fixtures can omit it.
    /// </summary>
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUserService? currentUserService = null)
        : base(options)
    {
        _currentUserService = currentUserService;
    }

    // ── DbSets ────────────────────────────────────────────────────────────────

    // Projects module
    public DbSet<Category>                  Categories                { get; set; } = default!;
    public DbSet<Project>                   Projects                  { get; set; } = default!;
    public DbSet<ProjectEnvironment>        ProjectEnvironments        { get; set; } = default!;
    public DbSet<ProjectDatabaseConnection> ProjectDatabaseConnections { get; set; } = default!;
    public DbSet<ProjectApiConfiguration>   ProjectApiConfigurations   { get; set; } = default!;
    public DbSet<ProjectFeature>            ProjectFeatures            { get; set; } = default!;

    // Auditing module
    public DbSet<AuditRecord>    Audits      { get; set; } = default!;

    // Administration module
    public DbSet<SettingRecord>  Settings    { get; set; } = default!;

    // Permissions module
    public DbSet<RoleRecord>                Roles                { get; set; } = default!;
    public DbSet<PermissionRecord>          Permissions          { get; set; } = default!;
    public DbSet<ResourceRecord>            Resources            { get; set; } = default!;
    public DbSet<RolePermissionRecord>      RolePermissions      { get; set; } = default!;
    public DbSet<PermissionAssignmentRecord> PermissionAssignments { get; set; } = default!;
    public DbSet<UserRoleRecord>             UserRoles            { get; set; } = default!;

    // Saved operations (Sprint 4)
    public DbSet<SavedOperationRecord> SavedOperations { get; set; } = default!;

    // Connection health history (Final Patch)
    public DbSet<ConnectionHealthHistoryRecord> ConnectionHealthHistory { get; set; } = default!;

    // API health history
    public DbSet<ApiHealthHistoryRecord> ApiHealthHistory { get; set; } = default!;

    // Notifications persisted (Final Patch)
    public DbSet<StoredNotification> Notifications { get; set; } = default!;

    // ── Model configuration ───────────────────────────────────────────────────

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Apply all IEntityTypeConfiguration<T> implementations in this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Apply global soft-delete query filter for all BaseEntity<Guid> types.
        // Sub-entities (ProjectDatabaseConnection, ProjectApiConfiguration, ProjectFeature)
        // are not AuditableEntity<Guid> — they use cascade-delete from ProjectEnvironment
        // and therefore do not need their own soft-delete filter.
        ApplySoftDeleteFilter<Category>(modelBuilder);
        ApplySoftDeleteFilter<Project>(modelBuilder);
        ApplySoftDeleteFilter<ProjectEnvironment>(modelBuilder);
        ApplySoftDeleteFilter<AuditRecord>(modelBuilder);
        ApplySoftDeleteFilter<SettingRecord>(modelBuilder);
        ApplySoftDeleteFilter<RoleRecord>(modelBuilder);
        ApplySoftDeleteFilter<PermissionRecord>(modelBuilder);
        ApplySoftDeleteFilter<ResourceRecord>(modelBuilder);
        ApplySoftDeleteFilter<PermissionAssignmentRecord>(modelBuilder);
        ApplySoftDeleteFilter<UserRoleRecord>(modelBuilder);

        base.OnModelCreating(modelBuilder);
    }

    /// <summary>Applies the !IsDeleted global query filter for a specific entity type.</summary>
    private static void ApplySoftDeleteFilter<TEntity>(ModelBuilder builder)
        where TEntity : BaseEntity<Guid>
    {
        builder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted);
    }

    // ── SaveChanges ───────────────────────────────────────────────────────────

    /// <inheritdoc />
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var userName = _currentUserService?.UserName;
        var utcNow   = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity<Guid>>()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreationTime = utcNow;
            else
                entry.Entity.LastModificationTime = utcNow;
        }

        // Populate auditor fields on entities that track who made the change.
        foreach (var entry in ChangeTracker.Entries<AuditableEntity<Guid>>()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedBy = userName;
            else
                entry.Entity.LastModifiedBy = userName;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
