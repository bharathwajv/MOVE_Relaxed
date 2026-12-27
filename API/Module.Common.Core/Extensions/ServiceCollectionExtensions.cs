using Microsoft.Extensions.DependencyInjection;

namespace Module.Common.Core.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCommonCore(this IServiceCollection services)
    {
        return services;
    }
}