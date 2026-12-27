using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.Auth.Core.Extensions;
using Module.Auth.Infrastructure.Extensions;

namespace Module.Auth;

public static class ModuleExtensions
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddAuthCore()
            .AddAuthInfrastructure(configuration);

        return services;
    }
}