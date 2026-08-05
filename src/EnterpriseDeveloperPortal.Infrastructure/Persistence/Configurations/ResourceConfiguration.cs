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
        builder.HasIndex(r => new { r.ProjectId, r.EnvironmentId, r.ResourceType, r.ResourceName })
               .IsUnique();
    }
}
