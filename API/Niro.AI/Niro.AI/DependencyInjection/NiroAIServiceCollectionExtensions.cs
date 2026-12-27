using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Niro.AI;
using Niro.AI.Agent;
using Niro.AI.Chat;
using Niro.AI.Classifications;
using Niro.AI.DependencyInjection;
using Niro.AI.Embeddings;
using Niro.AI.Generation;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// DI entry points. Provider packages follow this convention in their <c>Add&lt;Provider&gt;AI(services, configuration)</c>:
/// <code>
/// services.AddNiroAI(configuration);                                             // idempotent
/// services.AddNiroProviderOptions&lt;OpenAIProviderOptions&gt;(configuration, ProviderIds.OpenAI); // binds AI:OpenAI
/// services.AddNiroAgentOrchestrator&lt;OpenAIAgentOrchestrator&gt;(ProviderIds.OpenAI);
/// services.AddNiroChatCompletion&lt;OpenAIChatCompletion&gt;(ProviderIds.OpenAI);
/// services.AddNiroEmbedding&lt;OpenAIEmbedding&gt;(ProviderIds.OpenAI);
/// services.AddNiroGenerationProvider&lt;OpenAIGenerationProvider&gt;(ProviderIds.OpenAI);
/// </code>
/// Everything is a keyed singleton under the provider id; consumers use <c>[FromKeyedServices("openai")]</c>,
/// <see cref="IAgentOrchestratorFactory"/> or <see cref="IGenerationProviderRegistry"/>.
/// </summary>
public static class NiroAIServiceCollectionExtensions
{
    private sealed class NiroAIMarker;

    /// <summary>
    /// Registers core services: <see cref="NiroAIOptions"/> (bound from <c>AI</c>), <see cref="IAgentOrchestratorFactory"/>
    /// and <see cref="IGenerationProviderRegistry"/>. Safe to call more than once.
    /// </summary>
    public static IServiceCollection AddNiroAI(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        if (services.Any(d => d.ServiceType == typeof(NiroAIMarker))) return services;

        services.AddSingleton<NiroAIMarker>();
        services.AddOptions<NiroAIOptions>().Bind(configuration.GetSection(NiroAIConfiguration.RootSection));
        services.TryAddSingleton<IAgentOrchestratorFactory, AgentOrchestratorFactory>();
        services.TryAddSingleton<IGenerationProviderRegistry, GenerationProviderRegistry>();
        return services;
    }

    /// <summary>Binds <typeparamref name="TOptions"/> from <c>AI:&lt;Provider&gt;</c> (see <see cref="NiroAIConfiguration.ProviderSection"/>).</summary>
    public static OptionsBuilder<TOptions> AddNiroProviderOptions<TOptions>(
        this IServiceCollection services, IConfiguration configuration, string providerId)
        where TOptions : NiroProviderOptions
    {
        return services.AddOptions<TOptions>().Bind(configuration.GetSection(NiroAIConfiguration.ProviderSection(providerId)));
    }

    public static IServiceCollection AddNiroAgentOrchestrator<TImplementation>(this IServiceCollection services, string providerId)
        where TImplementation : class, IAgentOrchestrator =>
        services.AddNiroKeyed<IAgentOrchestrator, TImplementation>(providerId);

    public static IServiceCollection AddNiroChatCompletion<TImplementation>(this IServiceCollection services, string providerId)
        where TImplementation : class, IChatCompletion =>
        services.AddNiroKeyed<IChatCompletion, TImplementation>(providerId);

    public static IServiceCollection AddNiroEmbedding<TImplementation>(this IServiceCollection services, string providerId)
        where TImplementation : class, IEmbedding =>
        services.AddNiroKeyed<IEmbedding, TImplementation>(providerId);

    public static IServiceCollection AddNiroGenerationProvider<TImplementation>(this IServiceCollection services, string providerId)
        where TImplementation : class, IGenerationProvider =>
        services.AddNiroKeyed<IGenerationProvider, TImplementation>(providerId);

    public static IServiceCollection AddNiroClassification<TImplementation>(this IServiceCollection services, string providerId)
        where TImplementation : class, IClassification =>
        services.AddNiroKeyed<IClassification, TImplementation>(providerId);

    /// <summary>
    /// Registers <typeparamref name="TImplementation"/> as a keyed singleton <typeparamref name="TService"/> under
    /// <paramref name="providerId"/> and records it for enumeration. First registration for a key wins.
    /// </summary>
    public static IServiceCollection AddNiroKeyed<TService, TImplementation>(this IServiceCollection services, string providerId)
        where TService : class
        where TImplementation : class, TService
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        services.TryAddKeyedSingleton<TService, TImplementation>(providerId);
        AddRegistration(services, typeof(TService), providerId);
        return services;
    }

    /// <summary>Factory overload of <see cref="AddNiroKeyed{TService, TImplementation}(IServiceCollection, string)"/>.</summary>
    public static IServiceCollection AddNiroKeyed<TService>(
        this IServiceCollection services, string providerId, Func<IServiceProvider, TService> factory)
        where TService : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentNullException.ThrowIfNull(factory);
        services.TryAddKeyedSingleton<TService>(providerId, (sp, _) => factory(sp));
        AddRegistration(services, typeof(TService), providerId);
        return services;
    }

    private static void AddRegistration(IServiceCollection services, Type serviceType, string providerId)
    {
        var registration = new NiroProviderRegistration(serviceType, providerId);
        if (!services.Any(d => d.ServiceType == typeof(NiroProviderRegistration) && !d.IsKeyedService && Equals(d.ImplementationInstance, registration)))
            services.AddSingleton(registration);
    }
}
