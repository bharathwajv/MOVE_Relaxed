using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Niro.AI;
using Niro.AI.OpenAI;
using OpenAI;

namespace Microsoft.Extensions.DependencyInjection;

public static class OpenAIServiceCollectionExtensions
{
    /// <summary>
    /// Registers the OpenAI provider under <see cref="ProviderIds.OpenAI"/>: options from <c>AI:OpenAI</c>, a keyed
    /// <see cref="OpenAIClient"/> (register your own first to override it), and keyed <c>IAgentOrchestrator</c>,
    /// <c>IChatCompletion</c>, <c>IEmbedding</c> and <c>IGenerationProvider</c>. Also calls <c>AddNiroAI</c>.
    /// </summary>
    public static IServiceCollection AddOpenAIAI(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddNiroAI(configuration);
        services.AddNiroProviderOptions<OpenAIProviderOptions>(configuration, ProviderIds.OpenAI);
        services.TryAddKeyedSingleton<OpenAIClient>(ProviderIds.OpenAI, (sp, _) =>
            OpenAIClientFactory.Create(sp.GetRequiredService<IOptions<OpenAIProviderOptions>>().Value));

        services.AddNiroAgentOrchestrator<OpenAIAgentOrchestrator>(ProviderIds.OpenAI);
        services.AddNiroChatCompletion<OpenAIChatCompletion>(ProviderIds.OpenAI);
        services.AddNiroEmbedding<OpenAIEmbedding>(ProviderIds.OpenAI);
        services.AddNiroGenerationProvider<OpenAIGenerationProvider>(ProviderIds.OpenAI);
        return services;
    }
}
