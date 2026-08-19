using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class ProjectApiConfigurationConfiguration : IEntityTypeConfiguration<ProjectApiConfiguration>
{
    public void Configure(EntityTypeBuilder<ProjectApiConfiguration> builder)
    {
        builder.ToTable("ProjectApiConfigurations", "prj");

        // EnvironmentId is both PK and FK (shared-primary-key 1-to-1)
        builder.HasKey(x => x.EnvironmentId);

        builder.Property(x => x.SwaggerUrl).HasMaxLength(2000);
        builder.Property(x => x.TokenApiUrl).HasMaxLength(2000);
        builder.Property(x => x.AuthenticationType).HasMaxLength(100);
        builder.Property(x => x.ClientId).HasMaxLength(500);
        builder.Property(x => x.EncryptedClientSecret).HasColumnType("nvarchar(max)");
        builder.Property(x => x.EncryptedBearerToken).HasColumnType("nvarchar(max)");
        builder.Property(x => x.BasicUsername).HasMaxLength(256);
        builder.Property(x => x.EncryptedBasicPassword).HasColumnType("nvarchar(max)");
        builder.Property(x => x.ApiKeyHeaderName).HasMaxLength(200);
        builder.Property(x => x.EncryptedApiKey).HasColumnType("nvarchar(max)");
        builder.Property(x => x.ApiVersion).HasMaxLength(50);
        builder.Property(x => x.TimeoutSeconds).HasDefaultValue(30);
    }
}
