using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class PermissionAssignmentConfiguration : IEntityTypeConfiguration<PermissionAssignmentRecord>
{
    public void Configure(EntityTypeBuilder<PermissionAssignmentRecord> builder)
    {
        builder.ToTable("PermissionAssignments", "cfg");
        builder.HasKey(pa => pa.Id);

        builder.Property(pa => pa.SubjectUserId).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsConcurrencyToken();

        builder.HasOne(pa => pa.Permission)
               .WithMany(p => p.Assignments)
               .HasForeignKey(pa => pa.PermissionId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(pa => pa.SubjectUserId);
        builder.HasIndex(pa => new { pa.SubjectUserId, pa.PermissionId }).IsUnique();
    }
}
