using Microsoft.Extensions.Configuration;
using Shared.Models;

namespace Module.Extensions;

/// <summary>
/// Resolves connection strings, JWT, and blob settings for the build-time tenant (<see cref="AppConstants.AppName"/>).
/// Configure each tenant under <c>TenantProfiles:{name}</c> in appsettings or environment variables.
/// </summary>
public static class TenantAppConfiguration
{
    private const string TenantProfilesKey = "TenantProfiles";

    private static IConfigurationSection GetTenantProfile(IConfiguration configuration) =>
        configuration.GetSection($"{TenantProfilesKey}:{AppConstants.AppName}");

    private static bool TenantProfileConfigured(IConfiguration configuration) =>
        GetTenantProfile(configuration).Exists();

    /// <summary>
    /// Database provider for the current tenant (<see cref="DatabaseProviders"/>).
    /// Falls back to root <c>DatabaseProvider</c>, then <see cref="DatabaseProviders.SqlServer"/>.
    /// </summary>
    public static string GetDatabaseProvider(IConfiguration configuration)
    {
        string? provider = null;
        if (TenantProfileConfigured(configuration))
            provider = GetTenantProfile(configuration)["DatabaseProvider"];

        if (string.IsNullOrWhiteSpace(provider))
            provider = configuration["DatabaseProvider"];

        return DatabaseProviders.Normalize(provider);
    }

    /// <summary>Default connection for the current tenant, or legacy root <c>ConnectionStrings:Default</c>.</summary>
    public static string? GetDefaultConnectionString(IConfiguration configuration)
    {
        if (TenantProfileConfigured(configuration))
        {
            var fromTenant = GetTenantProfile(configuration)["ConnectionStrings:Default"];
            if (!string.IsNullOrWhiteSpace(fromTenant)) return fromTenant;
        }

        return configuration.GetConnectionString("Default");
    }

    public static IConfigurationSection GetJwtSettingsSection(IConfiguration configuration)
    {
        if (TenantProfileConfigured(configuration))
        {
            var jwt = GetTenantProfile(configuration).GetSection("JwtSettings");
            if (!string.IsNullOrWhiteSpace(jwt["Secret"])) return jwt;
        }

        return configuration.GetSection("JwtSettings");
    }

    public static IConfigurationSection GetAzureBlobSettingsSection(IConfiguration configuration)
    {
        if (TenantProfileConfigured(configuration))
        {
            var blob = GetTenantProfile(configuration).GetSection("AzureBlobSettings");
            if (!string.IsNullOrWhiteSpace(blob["ConnectionString"])) return blob;
        }

        return configuration.GetSection("AzureBlobSettings");
    }
}
