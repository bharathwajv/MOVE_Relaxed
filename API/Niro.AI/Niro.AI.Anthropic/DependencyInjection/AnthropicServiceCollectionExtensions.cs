using Anthropic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Niro.AI;
using Niro.AI.Anthropic;

namespace Microsoft.Extensions.DependencyInjection;

public static class AnthropicServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Anthropic provider under <see cref="ProviderIds.Anthropic"/>: options from <c>AI:Anthropic</c>, a keyed
    /// <see cref="AnthropicClient"/> (register your own first to override it), and keyed <c>IAgentOrchestrator</c> and
    /// <c>IChatCompletion</c>. Claude has no embedding or generation API. Also calls <c>AddNiroAI</c>.
    /// </summary>
    public static IServiceCollection AddAnthropicAI(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddNiroAI(configuration);
        services.AddNiroProviderOptions<AnthropicProviderOptions>(configuration, ProviderIds.Anthropic);
        services.TryAddKeyedSingleton<AnthropicClient>(ProviderIds.Anthropic, (sp, _) =>
            AnthropicClientFactory.Create(sp.GetRequiredService<IOptions<AnthropicProviderOptions>>().Value));

        services.AddNiroAgentOrchestrator<AnthropicAgentOrchestrator>(ProviderIds.Anthropic);
        services.AddNiroChatCompletion<AnthropicChatCompletion>(ProviderIds.Anthropic);
        return services;
    }
}
