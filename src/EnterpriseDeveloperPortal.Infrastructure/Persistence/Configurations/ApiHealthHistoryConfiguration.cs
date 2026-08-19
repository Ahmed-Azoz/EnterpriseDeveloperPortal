using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public sealed class ApiHealthHistoryConfiguration : IEntityTypeConfiguration<ApiHealthHistoryRecord>
{
    public void Configure(EntityTypeBuilder<ApiHealthHistoryRecord> builder)
    {
        builder.ToTable("ApiHealthHistory", "mon");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.EnvironmentName).IsRequired().HasMaxLength(200);
        builder.Property(r => r.ErrorMessage).HasMaxLength(1000);
        builder.Property(r => r.CheckedAt).IsRequired();

        builder.HasIndex(r => r.EnvironmentId);
        builder.HasIndex(r => r.CheckedAt);
        builder.HasIndex(r => new { r.EnvironmentId, r.CheckedAt });
    }
}
