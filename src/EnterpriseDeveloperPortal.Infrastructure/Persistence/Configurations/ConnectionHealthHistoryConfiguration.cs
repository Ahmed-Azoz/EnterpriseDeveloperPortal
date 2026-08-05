using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public sealed class ConnectionHealthHistoryConfiguration : IEntityTypeConfiguration<ConnectionHealthHistoryRecord>
{
    public void Configure(EntityTypeBuilder<ConnectionHealthHistoryRecord> builder)
    {
        builder.ToTable("ConnectionHealthHistory", "mon");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.EnvironmentName).IsRequired().HasMaxLength(200);
        builder.Property(r => r.Status).IsRequired().HasMaxLength(20);
        builder.Property(r => r.ErrorMessage).HasMaxLength(1000);
        builder.Property(r => r.Timestamp).IsRequired();

        builder.HasIndex(r => r.EnvironmentId);
        builder.HasIndex(r => r.Timestamp);
        builder.HasIndex(r => new { r.EnvironmentId, r.Timestamp });
    }
}
