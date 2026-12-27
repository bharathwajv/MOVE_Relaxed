using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Module.Common.Core.Entities;

namespace Module.Common.Infrastructure.Persistence.Configurations;

public class AppInfoConfiguration : IEntityTypeConfiguration<AppInfo>
{
    public void Configure(EntityTypeBuilder<AppInfo> builder)
    {
        builder.ToTable("AppInfo", "Common");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Key)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.Value)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasIndex(e => e.Key)
            .IsUnique();
    }
} 