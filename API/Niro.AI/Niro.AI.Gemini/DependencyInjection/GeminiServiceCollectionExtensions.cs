using Google.GenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Niro.AI;
using Niro.AI.Gemini;

namespace Microsoft.Extensions.DependencyInjection;

public static class GeminiServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Gemini provider under <see cref="ProviderIds.Gemini"/>: options from <c>AI:Gemini</c>, a keyed singleton
    /// Google.GenAI <see cref="Client"/>, and keyed <c>IAgentOrchestrator</c>, <c>IChatCompletion</c>, <c>IEmbedding</c>
    /// and <c>IGenerationProvider</c>. Also calls <c>AddNiroAI</c>.
    /// </summary>
    public static IServiceCollection AddGeminiAI(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddNiroAI(configuration);
        services.AddNiroProviderOptions<GeminiProviderOptions>(configuration, ProviderIds.Gemini)
            .PostConfigure(o => o.ApplyDefaults());
        services.TryAddKeyedSingleton(ProviderIds.Gemini, (sp, _) =>
            CreateClient(sp.GetRequiredService<IOptions<GeminiProviderOptions>>().Value));

        services.AddNiroAgentOrchestrator<GeminiAgentOrchestrator>(ProviderIds.Gemini);
        services.AddNiroChatCompletion<GeminiChatCompletion>(ProviderIds.Gemini);
        services.AddNiroEmbedding<GeminiEmbedding>(ProviderIds.Gemini);
        services.AddNiroGenerationProvider<GeminiGenerationProvider>(ProviderIds.Gemini);
        return services;
    }

    /// <summary>
    /// Developer API: API key required. Enterprise: project/location with application default credentials, or an
    /// express-mode API key when no project is set (the SDK rejects a key combined with project/location).
    /// </summary>
    internal static Client CreateClient(GeminiProviderOptions options)
    {
        if (!options.Enterprise)
            return new Client(apiKey: options.GetRequiredApiKey(ProviderIds.Gemini));

        return string.IsNullOrWhiteSpace(options.Project)
            ? new Client(enterprise: true, apiKey: options.ApiKey)
            : new Client(enterprise: true, project: options.Project, location: options.Location);
    }
}
