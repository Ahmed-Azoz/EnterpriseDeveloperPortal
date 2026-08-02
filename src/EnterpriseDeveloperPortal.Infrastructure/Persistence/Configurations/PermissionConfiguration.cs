using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class PermissionConfiguration : IEntityTypeConfiguration<PermissionEntity>
{
    public void Configure(EntityTypeBuilder<PermissionEntity> builder)
    {
        builder.ToTable("Permissions", "cfg");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.ResourceType).IsRequired().HasMaxLength(100);
        builder.Property(p => p.ResourceIdentifier).IsRequired().HasMaxLength(500);
        builder.Property(p => p.Action).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsConcurrencyToken();

        builder.HasIndex(p => p.ProjectId);
        builder.HasIndex(p => new { p.ResourceType, p.ResourceIdentifier, p.Action });
    }
}
