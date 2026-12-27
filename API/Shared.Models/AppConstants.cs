namespace Shared.Models;

public static class AppConstants
{
    public static readonly string AdminMessage = "AdminMessage";
    public static readonly string HelpNumber = "HelpNumber";
    public static readonly string CommonPassword = "CommonPassword";

    /// <summary>Build-time tenant key; must match a key under configuration <c>TenantProfiles</c> (e.g. Royal, GT).</summary>
    public static readonly string AppName = "Default"; //Default, Royal
    
    public static readonly string AppNameDefault = "Default";
}

/// <summary>Values for <c>TenantProfiles:{name}:DatabaseProvider</c>.</summary>
public static class DatabaseProviders
{
    public const string SqlServer = "SqlServer";
    public const string Postgres = "Postgres";

    /// <summary>Canonical provider name. Missing values stay <see cref="SqlServer"/>.</summary>
    public static string Normalize(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider)) return SqlServer;

        return provider.Trim().ToLowerInvariant() switch
        {
            "postgres" or "postgresql" or "npgsql" => Postgres,
            "sqlserver" or "mssql" or "sql" => SqlServer,
            _ => provider.Trim()
        };
    }
}