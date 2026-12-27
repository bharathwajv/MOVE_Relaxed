using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.Common.Core.Interfaces;
using Module.Extensions;
using Module.Common.Core.Settings;
using Module.Common.Infrastructure.Persistence;
using Module.Common.Infrastructure.Services;
using Module.Common.Infrastructure.Services.Mail;
using Module.Extensions;

namespace Module.Common.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCommonInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register the database context
        services.AddDatabaseContext<CommonDbContext>(configuration)
            .AddScoped<IAppInfoService, AppInfoService>()
            .AddScoped<IMailService, GmailMailService>();

        // Configure Azure Blob Storage settings
        services.Configure<AzureBlobSettings>(TenantAppConfiguration.GetAzureBlobSettingsSection(configuration));

        return services;
    }
}