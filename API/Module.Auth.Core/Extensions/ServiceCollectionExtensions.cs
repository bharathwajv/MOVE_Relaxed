using Microsoft.Extensions.DependencyInjection;

namespace Module.Auth.Core.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddAuthCore(this IServiceCollection services)
        {
            // Register core services here if needed
            return services;
        }
    }
}
