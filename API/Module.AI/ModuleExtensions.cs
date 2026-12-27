using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.AI.Infrastructure.Extensions;

namespace Module.AI;

public static class ModuleExtensions
{
    public static IServiceCollection AddAiModule(this IServiceCollection services, IConfiguration configuration) =>
        services.AddAiInfrastructure(configuration);
}
