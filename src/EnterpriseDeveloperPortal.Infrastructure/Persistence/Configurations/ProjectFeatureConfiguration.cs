using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class ProjectFeatureConfiguration : IEntityTypeConfiguration<ProjectFeature>
{
    public void Configure(EntityTypeBuilder<ProjectFeature> builder)
    {
        builder.ToTable("ProjectFeatures", "prj");

        // EnvironmentId is both PK and FK (shared-primary-key 1-to-1)
        builder.HasKey(x => x.EnvironmentId);

        builder.Property(x => x.SqlExplorerEnabled).HasDefaultValue(false);
        builder.Property(x => x.ApiExplorerEnabled).HasDefaultValue(false);
        builder.Property(x => x.UpdateEnabled).HasDefaultValue(false);
        builder.Property(x => x.DeleteEnabled).HasDefaultValue(false);
        builder.Property(x => x.AuditEnabled).HasDefaultValue(true);
        builder.Property(x => x.ExportEnabled).HasDefaultValue(false);
    }
}
