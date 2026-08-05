using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class ResourceConfiguration : IEntityTypeConfiguration<ResourceRecord>
{
    public void Configure(EntityTypeBuilder<ResourceRecord> builder)
    {
        builder.ToTable("Resources", "cfg");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.ResourceType).IsRequired();
        builder.Property(r => r.ResourceName).IsRequired().HasMaxLength(500);
        builder.Property(r => r.Description).HasMaxLength(1000);

        // Discovery metadata
        builder.Property(r => r.Source).HasMaxLength(50).IsRequired(false);
        builder.Property(r => r.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(r => r.LastSyncedAt).IsRequired(false);
        builder.Property(r => r.Metadata).HasColumnType("nvarchar(max)").IsRequired(false);

        builder.Property<byte[]>("RowVersion").IsRowVersion().IsConcurrencyToken();

        builder.HasOne(r => r.Project)
               .WithMany()
               .HasForeignKey(r => r.ProjectId)
               .OnDelete(DeleteBehavior.Restrict)
               .IsRequired(false);

        builder.HasOne(r => r.Environment)
               .WithMany()
               .HasForeignKey(r => r.EnvironmentId)
               .OnDelete(DeleteBehavior.Restrict)
               .IsRequired(false);

        builder.HasIndex(r => r.ProjectId);
        builder.HasIndex(r => r.EnvironmentId);
        builder.HasIndex(r => new { r.Source, r.IsActive });
        builder.HasIndex(r => new { r.ProjectId, r.EnvironmentId, r.ResourceType, r.ResourceName })
               .IsUnique();
    }
}
