using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Module.Auth.Core.Entities;

namespace Module.Auth.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", "Auth");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.MobileNumber)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(u => u.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(u => u.Role)
            .HasDefaultValue(UserRole.User);

        builder.Property(u => u.IsActive)
            .HasDefaultValue(false);

        builder.Property(u => u.Otp)
            .HasMaxLength(10)
            .IsRequired(false);

        builder.HasIndex(u => u.MobileNumber)
            .IsUnique();
    }
} 