using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class ProjectDatabaseConnectionConfiguration : IEntityTypeConfiguration<ProjectDatabaseConnection>
{
    public void Configure(EntityTypeBuilder<ProjectDatabaseConnection> builder)
    {
        builder.ToTable("ProjectDatabaseConnections", "prj");

        // EnvironmentId is both PK and FK (shared-primary-key 1-to-1)
        builder.HasKey(x => x.EnvironmentId);

        builder.Property(x => x.DatabaseProvider).HasMaxLength(100);
        builder.Property(x => x.Server).HasMaxLength(500);
        builder.Property(x => x.DatabaseName).HasMaxLength(500);
        builder.Property(x => x.AuthenticationType).HasMaxLength(100);
        builder.Property(x => x.Username).HasMaxLength(256);
        builder.Property(x => x.EncryptedPassword).HasColumnType("nvarchar(max)");
        builder.Property(x => x.ConnectionTimeout).HasDefaultValue(30);
    }
}
