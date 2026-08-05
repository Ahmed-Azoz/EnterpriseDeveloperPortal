using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class PermissionConfiguration : IEntityTypeConfiguration<PermissionRecord>
{
    public void Configure(EntityTypeBuilder<PermissionRecord> builder)
    {
        builder.ToTable("Permissions", "cfg");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.ResourceType).IsRequired().HasMaxLength(100);
        builder.Property(p => p.ResourceIdentifier).IsRequired().HasMaxLength(500);
        builder.Property(p => p.Action).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Effect).IsRequired().HasDefaultValue((int)Domain.Entities.PermissionEffect.Allow);
        builder.Property(p => p.Priority).IsRequired().HasDefaultValue(0);
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsConcurrencyToken();

        // Optional FK to the Resource catalogue
        builder.HasOne(p => p.Resource)
               .WithMany()
               .HasForeignKey(p => p.ResourceId)
               .OnDelete(DeleteBehavior.SetNull)
               .IsRequired(false);

        builder.HasIndex(p => p.ProjectId);
        builder.HasIndex(p => p.ResourceId);
        builder.HasIndex(p => new { p.ResourceType, p.ResourceIdentifier, p.Action });
    }
}
