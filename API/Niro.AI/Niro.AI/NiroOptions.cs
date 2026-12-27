namespace Niro.AI;

/// <summary>
/// Base options for a provider, bound from <c>AI:&lt;Provider&gt;</c>. Providers derive from it and add their own settings
/// (endpoint, organization, enterprise flags, ...).
/// </summary>
public abstract class NiroProviderOptions
{
    public string? ApiKey { get; set; }

    /// <summary>Default model for agents and <c>IChatCompletion</c>.</summary>
    public string? ChatModel { get; set; }

    public string? ImageModel { get; set; }
    public string? VideoModel { get; set; }
    public string? EmbeddingModel { get; set; }
    public float? Temperature { get; set; }

    /// <summary>Default output-token cap (required by some APIs, e.g. Anthropic).</summary>
    public int? MaxOutputTokens { get; set; }

    /// <summary>Returns <see cref="ApiKey"/> or throws a descriptive error naming the config section.</summary>
    public string GetRequiredApiKey(string providerId) =>
        string.IsNullOrWhiteSpace(ApiKey)
            ? throw new InvalidOperationException(
                $"Missing API key for AI provider '{providerId}'. Set '{NiroAIConfiguration.ProviderSection(providerId)}:ApiKey'.")
            : ApiKey;
}

/// <summary>Library-wide options, bound from the <c>AI</c> section.</summary>
public sealed class NiroAIOptions
{
    /// <summary>Provider id used by <c>IAgentOrchestratorFactory</c> when none is given (<c>AI:DefaultChatProvider</c>).</summary>
    public string? DefaultChatProvider { get; set; }
}
