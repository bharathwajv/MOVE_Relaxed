using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.Common.Core.Extensions;
using Module.Common.Core.Interfaces;
using Module.Common.Infrastructure.Extensions;
using Module.Common.Infrastructure.Services;
using Shared.Models;

namespace Module.Common;

public static class ModuleExtensions
{
    public static IServiceCollection AddCommonModule(this IServiceCollection services, IConfiguration configuration)
    {
        //if default use lcoal storage not blob
        services
            .AddCommonCore()
            .AddCommonInfrastructure(configuration);
        _ = AppConstants.AppNameDefault == AppConstants.AppName
            ? services.AddScoped<IFileService, LocalFileService>()
            : services.AddScoped<IFileService, AzureBlobFileService>();

        return services;
    }

    public static async Task<IApplicationBuilder> DoAppInfoSeeding(this IApplicationBuilder app)
    {
        using var serviceScope = app.ApplicationServices.CreateScope();
        // using the scope, perform migrations / seeding
        var appinfoService = serviceScope.ServiceProvider.GetService<IAppInfoService>();
        await appinfoService.SeedDefaultAppInfoAsync();
        return app;
    }
}