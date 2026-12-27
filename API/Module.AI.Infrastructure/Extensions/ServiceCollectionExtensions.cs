using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.AI.Core.Interfaces;
using Module.AI.Infrastructure.Services;
using Module.AI.Infrastructure.Tools;
using Niro.AI.Agent;

namespace Module.AI.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers Niro.AI. The dummy provider is always available. OpenAI, Gemini, Anthropic, DeepSeek and Jev are registered
    /// only when <c>AI:&lt;Provider&gt;:ApiKey</c> is set, so a missing key does not break provider discovery.
    /// </summary>
    public static IServiceCollection AddAiInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDummyAI(configuration);
        if (HasApiKey(configuration, "OpenAI")) services.AddOpenAIAI(configuration);
        if (HasApiKey(configuration, "Gemini")) services.AddGeminiAI(configuration);
        if (HasApiKey(configuration, "Anthropic")) services.AddAnthropicAI(configuration);
        if (HasApiKey(configuration, "DeepSeek")) services.AddDeepSeekAI(configuration);
        if (HasApiKey(configuration, "Jev")) services.AddJevAI(configuration);

        services.AddSingleton<DemoTools>();
        services.AddSingleton<ISessionHistoryStore, InMemorySessionHistoryStore>();
        services.AddScoped<IAiGateway, AiGateway>();
        services.AddScoped<IClassificationGateway, ClassificationGateway>();
        return services;
    }

    private static bool HasApiKey(IConfiguration configuration, string section) =>
        !string.IsNullOrWhiteSpace(configuration[$"AI:{section}:ApiKey"]);
}
