namespace Niro.AI.Agent;

/// <summary>Per-call options for an agent run. Null values fall back to the provider's configured defaults.</summary>
public sealed record AgentRunOptions
{
    public const int DefaultMaxIterations = 10;
    public const string DefaultFallbackResult = "Sorry, I could not complete that request.";

    /// <summary>Model id; defaults to the provider's <see cref="NiroProviderOptions.ChatModel"/>.</summary>
    public string? Model { get; init; }

    public float? Temperature { get; init; }
    public int? MaxOutputTokens { get; init; }

    /// <summary>Upper bound on model calls in one turn (loop guard).</summary>
    public int MaxIterations { get; init; } = DefaultMaxIterations;

    /// <summary>If set, the history is trimmed with <see cref="ConversationContext.TrimTo"/> before the first model call.</summary>
    public int? MaxHistoryMessages { get; init; }

    /// <summary>Returned (and stored as the assistant reply) when <see cref="MaxIterations"/> is reached.</summary>
    public string FallbackResult { get; init; } = DefaultFallbackResult;

    /// <summary>Provider-specific extras (e.g. <c>"reasoningEffort"</c>). Providers document the keys they read.</summary>
    public Dictionary<string, string> Extra { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>See <see cref="ExtraExtensions.GetExtra"/>.</summary>
    public string? GetExtra(string key) => Extra.GetExtra(key);

    /// <summary>See <see cref="ExtraExtensions.TryGetExtra{T}"/>.</summary>
    public bool TryGetExtra<T>(string key, out T value) where T : IParsable<T> => Extra.TryGetExtra(key, out value);

    /// <summary>Fills unset <see cref="Model"/>, <see cref="Temperature"/> and <see cref="MaxOutputTokens"/> from provider options.</summary>
    public AgentRunOptions WithDefaults(NiroProviderOptions providerOptions) => this with
    {
        Model = Model ?? providerOptions.ChatModel,
        Temperature = Temperature ?? providerOptions.Temperature,
        MaxOutputTokens = MaxOutputTokens ?? providerOptions.MaxOutputTokens
    };
}
