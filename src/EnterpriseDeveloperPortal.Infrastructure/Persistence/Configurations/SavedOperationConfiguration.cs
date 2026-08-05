using EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Configurations;

public class SavedOperationConfiguration : IEntityTypeConfiguration<SavedOperationRecord>
{
    public void Configure(EntityTypeBuilder<SavedOperationRecord> builder)
    {
        builder.ToTable("SavedOperations", "usr");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).IsRequired().HasMaxLength(200);
        builder.Property(s => s.OperationData).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(s => s.Type).IsRequired();
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(s => s.IsFavorite).IsRequired().HasDefaultValue(false);

        builder.HasIndex(s => s.UserId);
        builder.HasIndex(s => new { s.UserId, s.IsFavorite });
        builder.HasIndex(s => new { s.UserId, s.LastUsedAt });

        // Soft-delete query filter
        builder.HasQueryFilter(s => !s.IsDeleted);
    }
}
