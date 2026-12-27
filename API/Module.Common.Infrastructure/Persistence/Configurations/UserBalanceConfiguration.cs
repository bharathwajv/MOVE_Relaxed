using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Module.Common.Core.Entities;

namespace Module.Common.Infrastructure.Persistence.Configurations;

public class UserBalanceConfiguration : IEntityTypeConfiguration<UserBalance>
{
    public void Configure(EntityTypeBuilder<UserBalance> builder)
    {
        builder.ToTable("UserBalances", "Common");

        builder.HasKey(u => u.UserId);

        builder.Property(u => u.UserId)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(u => u.Balance)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(u => u.LastUpdatedAt)
            .IsRequired();

        builder.Property(u => u.LastUpdatedBy)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(u => u.TenantId)
            .HasMaxLength(20);
    }
} 