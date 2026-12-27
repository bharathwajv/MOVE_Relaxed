using Microsoft.EntityFrameworkCore;
using Module.Auth.Core.Entities;
using Module.Auth.Infrastructure.Persistence.Configurations;
using Module.Persistence;

namespace Module.Auth.Infrastructure.Persistence;

public class AuthDbContext(DbContextOptions<AuthDbContext> options) : ModuleDbContext(options)
{
    public DbSet<User> Users { get; set; }

    protected override string Schema => "Auth";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new UserConfiguration());
    }
}