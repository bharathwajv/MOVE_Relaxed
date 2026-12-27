using Microsoft.Extensions.Configuration;
using Niro.AI;
using Niro.AI.Dummy;

namespace Microsoft.Extensions.DependencyInjection;

public static class DummyServiceCollectionExtensions
{
    /// <summary>
    /// Registers the dummy provider under <see cref="ProviderIds.Dummy"/>: options from <c>AI:Dummy</c>, and keyed
    /// <c>IAgentOrchestrator</c>, <c>IChatCompletion</c> (also <c>IStreamingChatCompletion</c>), <c>IEmbedding</c>
    /// and <c>IGenerationProvider</c>. No API key. Also calls <c>AddNiroAI</c>.
    /// </summary>
    public static IServiceCollection AddDummyAI(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddNiroAI(configuration);
        services.AddNiroProviderOptions<DummyProviderOptions>(configuration, ProviderIds.Dummy);
        services.AddNiroAgentOrchestrator<DummyAgentOrchestrator>(ProviderIds.Dummy);
        services.AddNiroChatCompletion<DummyChatCompletion>(ProviderIds.Dummy);
        services.AddNiroEmbedding<DummyEmbedding>(ProviderIds.Dummy);
        services.AddNiroGenerationProvider<DummyGenerationProvider>(ProviderIds.Dummy);
        return services;
    }
}
