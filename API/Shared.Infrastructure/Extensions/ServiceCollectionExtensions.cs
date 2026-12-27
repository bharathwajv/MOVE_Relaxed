using System;
using System.Text.Json.Serialization;
using Hangfire;
using Hangfire.PostgreSql;
using Hangfire.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.Infrastructure.Controllers;
using Shared.Core.Cache;
using Shared.Models;

namespace Module.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<ICacheService, CacheService>()
            .AddControllers()
            .ConfigureApplicationPartManager(manager =>
            {
                manager.FeatureProviders.Add(new InternalControllerFeatureProvider());
            })
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            });
        return services;
    }

    public static IServiceCollection AddDatabaseContext<T>(this IServiceCollection services, IConfiguration config)
        where T : DbContext
    {
        var connectionString = TenantAppConfiguration.GetDefaultConnectionString(config)
                               ?? throw new InvalidOperationException(
                                   $"Configure TenantProfiles:{AppConstants.AppName}:ConnectionStrings:Default or ConnectionStrings:Default.");
        var provider = TenantAppConfiguration.GetDatabaseProvider(config);
        services.AddDbContext<T>(options =>
        {
            ConfigureDatabase(options, provider, connectionString, typeof(T).Assembly.FullName!);
            options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        });


            using var scope = services.BuildServiceProvider().CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<T>();
            dbContext.Database.Migrate();


        return services;
    }

    /// <summary>Hangfire job storage for the tenant <c>DatabaseProvider</c> setting.</summary>
    public static IGlobalConfiguration UseConfiguredJobStorage(this IGlobalConfiguration configuration, IConfiguration config)
    {
        var connectionString = TenantAppConfiguration.GetDefaultConnectionString(config)
                               ?? throw new InvalidOperationException(
                                   $"Configure TenantProfiles:{AppConstants.AppName}:ConnectionStrings:Default or ConnectionStrings:Default.");
        var provider = TenantAppConfiguration.GetDatabaseProvider(config);

        return provider switch
        {
            DatabaseProviders.Postgres => configuration.UsePostgreSqlStorage(options =>
                options.UseNpgsqlConnection(connectionString)),
            DatabaseProviders.SqlServer => configuration.UseSqlServerStorage(
                connectionString,
                new SqlServerStorageOptions
                {
                    CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                    SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                    QueuePollInterval = TimeSpan.Zero,
                    UseRecommendedIsolationLevel = true,
                    DisableGlobalLocks = true
                }),
            _ => throw UnsupportedProvider(provider)
        };
    }

    private static void ConfigureDatabase(
        DbContextOptionsBuilder builder,
        string provider,
        string connectionString,
        string migrationsAssembly)
    {
        switch (provider)
        {
            case DatabaseProviders.Postgres:
                builder.UseNpgsql(connectionString, e => e.MigrationsAssembly(migrationsAssembly));
                break;
            case DatabaseProviders.SqlServer:
                builder.UseSqlServer(connectionString, e => e.MigrationsAssembly(migrationsAssembly));
                break;
            default:
                throw UnsupportedProvider(provider);
        }
    }

    private static InvalidOperationException UnsupportedProvider(string provider) =>
        new($"Unsupported DatabaseProvider '{provider}' for tenant '{AppConstants.AppName}'. " +
            $"Use '{DatabaseProviders.SqlServer}' or '{DatabaseProviders.Postgres}'.");
}