using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Niro.AI;
using Niro.AI.Jev;

namespace Microsoft.Extensions.DependencyInjection;

public static class JevServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Jev classification provider under <see cref="ProviderIds.Jev"/>: options from <c>AI:Jev</c>,
    /// a keyed <see cref="JevClient"/>, and a keyed <c>IClassification</c>. Also calls <c>AddNiroAI</c>.
    /// </summary>
    public static IServiceCollection AddJevAI(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddNiroAI(configuration);
        services.AddNiroProviderOptions<JevProviderOptions>(configuration, ProviderIds.Jev);
        services.TryAddKeyedSingleton<JevClient>(ProviderIds.Jev, (sp, _) =>
            new JevClient(sp.GetRequiredService<IOptions<JevProviderOptions>>().Value));
        services.AddNiroClassification<JevClassification>(ProviderIds.Jev);
        return services;
    }
}
