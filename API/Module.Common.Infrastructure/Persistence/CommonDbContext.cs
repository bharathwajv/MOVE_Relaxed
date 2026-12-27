using Microsoft.EntityFrameworkCore;
using Module.Common.Core.Entities;
using Module.Common.Infrastructure.Persistence.Configurations;
using Module.Persistence;

namespace Module.Common.Infrastructure.Persistence;

public class CommonDbContext(DbContextOptions<CommonDbContext> options) : ModuleDbContext(options)
{
    public DbSet<AppInfo> AppInfo { get; set; }
    public DbSet<UserBalance> UserBalances { get; set; }
    public DbSet<FileStore> FileStore { get; set; }

    protected override string Schema { get; } = "Common";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new AppInfoConfiguration());
        modelBuilder.ApplyConfiguration(new UserBalanceConfiguration());
        modelBuilder.ApplyConfiguration(new FileStoreConfiguration());
    }
}