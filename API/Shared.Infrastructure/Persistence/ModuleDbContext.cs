using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Module.Persistence;

public abstract class ModuleDbContext : DbContext
{
    //public readonly ILoggerFactory MyLoggerFactory;

    protected ModuleDbContext(DbContextOptions options) : base(options)
    {
        // MyLoggerFactory = LoggerFactory.Create(builder => { builder.AddConsole(); });
    }

    protected abstract string Schema { get; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);

#if DEBUG
//         optionsBuilder.UseLoggerFactory(MyLoggerFactory);
#endif
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        if (!string.IsNullOrWhiteSpace(Schema)) modelBuilder.HasDefaultSchema(Schema);
        base.OnModelCreating(modelBuilder);

        // Apply configurations from the assembly
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await base.SaveChangesAsync(true, cancellationToken);
    }
}