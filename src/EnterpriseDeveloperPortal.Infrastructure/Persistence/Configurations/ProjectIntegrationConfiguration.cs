using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class ProjectIntegrationConfiguration : IEntityTypeConfiguration<ProjectIntegration>
{
    public void Configure(EntityTypeBuilder<ProjectIntegration> builder)
    {
        builder.ToTable("ProjectIntegrations", "prj");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).IsRequired();

        builder.Property(x => x.IntegrationType)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.ConfigurationJson)
            .HasColumnType("nvarchar(max)");

        builder.HasOne(x => x.Project)
            .WithMany(p => p.Integrations)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property<byte[]>("RowVersion")
            .IsRowVersion()
            .IsConcurrencyToken();
    }
}
