using DeepSeek.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Niro.AI;
using Niro.AI.DeepSeek;

namespace Microsoft.Extensions.DependencyInjection;

public static class DeepSeekServiceCollectionExtensions
{
    /// <summary>
    /// Registers the DeepSeek provider under <see cref="ProviderIds.DeepSeek"/>: options from <c>AI:DeepSeek</c>, a keyed
    /// <see cref="DeepSeekClient"/> (register your own first to override it), and keyed <c>IAgentOrchestrator</c> and
    /// <c>IChatCompletion</c> (also <c>IStreamingChatCompletion</c>). DeepSeek has no embedding or generation API.
    /// Also calls <c>AddNiroAI</c>.
    /// </summary>
    public static IServiceCollection AddDeepSeekAI(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddNiroAI(configuration);
        services.AddNiroProviderOptions<DeepSeekProviderOptions>(configuration, ProviderIds.DeepSeek);
        services.TryAddKeyedSingleton<DeepSeekClient>(ProviderIds.DeepSeek, (sp, _) =>
            DeepSeekClientFactory.Create(sp.GetRequiredService<IOptions<DeepSeekProviderOptions>>().Value));

        services.AddNiroAgentOrchestrator<DeepSeekAgentOrchestrator>(ProviderIds.DeepSeek);
        services.AddNiroChatCompletion<DeepSeekChatCompletion>(ProviderIds.DeepSeek);
        return services;
    }
}
