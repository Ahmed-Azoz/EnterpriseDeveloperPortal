using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class AuditConfiguration : IEntityTypeConfiguration<AuditRecord>
{
    public void Configure(EntityTypeBuilder<AuditRecord> builder)
    {
        builder.ToTable("Audits", "aud");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.EventType).IsRequired().HasMaxLength(100);
        builder.Property(a => a.Timestamp).IsRequired();
        builder.Property(a => a.OldValuesJson).HasColumnType("nvarchar(max)");
        builder.Property(a => a.NewValuesJson).HasColumnType("nvarchar(max)");
        builder.Property(a => a.DeletedSnapshotJson).HasColumnType("nvarchar(max)");
        builder.Property(a => a.ReplayData).HasColumnType("nvarchar(max)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsConcurrencyToken();
        builder.HasIndex(a => a.Timestamp);
        builder.HasIndex(a => a.UserId);
    }
}
