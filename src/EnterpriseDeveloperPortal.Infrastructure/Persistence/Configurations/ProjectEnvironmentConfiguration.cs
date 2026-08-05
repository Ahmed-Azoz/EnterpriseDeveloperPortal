using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class ProjectEnvironmentConfiguration : IEntityTypeConfiguration<ProjectEnvironment>
{
    public void Configure(EntityTypeBuilder<ProjectEnvironment> builder)
    {
        builder.ToTable("ProjectEnvironments", "prj");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.EnvironmentType).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();

        builder.HasOne(x => x.Project)
            .WithMany(p => p.Environments)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // 1-to-1 owned dependent entities
        builder.HasOne(x => x.DatabaseConnection)
            .WithOne(d => d.Environment)
            .HasForeignKey<ProjectDatabaseConnection>(d => d.EnvironmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ApiConfiguration)
            .WithOne(a => a.Environment)
            .HasForeignKey<ProjectApiConfiguration>(a => a.EnvironmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Features)
            .WithOne(f => f.Environment)
            .HasForeignKey<ProjectFeature>(f => f.EnvironmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property<byte[]>("RowVersion").IsRowVersion().IsConcurrencyToken();

        // Each project must have at most one row per environment type
        builder.HasIndex(x => new { x.ProjectId, x.EnvironmentType }).IsUnique();
    }
}
