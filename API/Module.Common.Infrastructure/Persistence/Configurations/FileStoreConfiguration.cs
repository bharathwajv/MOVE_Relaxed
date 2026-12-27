using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Module.Common.Core.Entities;

namespace Module.Common.Infrastructure.Persistence.Configurations;

public class FileStoreConfiguration : IEntityTypeConfiguration<FileStore>
{
    public void Configure(EntityTypeBuilder<FileStore> builder)
    {
        builder.ToTable("FileStore", "Common");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(f => f.FilePath)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(f => f.FileType)
            .IsRequired();

        builder.Property(f => f.FileUse)
            .IsRequired();

        builder.Property(f => f.CreatedAt)
            .IsRequired();

        builder.Property(f => f.TenantId)
            .HasMaxLength(20);
    }
} 