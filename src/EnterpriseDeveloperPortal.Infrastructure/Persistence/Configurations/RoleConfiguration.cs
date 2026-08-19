using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<RoleRecord>
{
    public void Configure(EntityTypeBuilder<RoleRecord> builder)
    {
        builder.ToTable("Roles", "cfg");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).IsRequired().HasMaxLength(200);
        builder.Property(r => r.Description).HasMaxLength(1000);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsConcurrencyToken();

        builder.HasIndex(r => r.ProjectId);

        // Role name must be unique within its project scope. Roles with ProjectId == null are
        // legacy/global roles and are compared only against other global roles (SQL Server
        // treats NULLs as distinct for uniqueness purposes, so this naturally allows any number
        // of legacy roles alongside project-scoped ones without a separate filtered index).
        builder.HasIndex(r => new { r.ProjectId, r.Name })
               .IsUnique()
               .HasFilter("[IsDeleted] = 0");
    }
}
