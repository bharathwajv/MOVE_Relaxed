namespace Niro.AI;

/// <summary>
/// Provider ids. Each id is (1) the keyed-service key for that provider's <c>IAgentOrchestrator</c>,
/// <c>IChatCompletion</c>, <c>IEmbedding</c>, <c>IGenerationProvider</c> and <c>IClassification</c>, (2) the value of
/// <c>ProviderId</c>/<c>Capabilities.ProviderId</c>, and (3) the prefix for provider-owned metadata keys.
/// </summary>
public static class ProviderIds
{
    public const string OpenAI = "openai";
    public const string Gemini = "gemini";
    public const string Anthropic = "anthropic";
    public const string DeepSeek = "deepseek";

    /// <summary>TypeSafe Jev classifications (noul, choice, score). Not a chat provider.</summary>
    public const string Jev = "jev";

    /// <summary>In-process simulator. No API key and no network calls.</summary>
    public const string Dummy = "dummy";
}

/// <summary>Configuration keys. Provider options bind from <c>AI:&lt;Provider&gt;</c>, e.g. <c>AI:OpenAI</c>.</summary>
public static class NiroAIConfiguration
{
    public const string RootSection = "AI";
    public const string DefaultChatProviderKey = "AI:DefaultChatProvider";
    public const string OpenAISection = "AI:OpenAI";
    public const string GeminiSection = "AI:Gemini";
    public const string AnthropicSection = "AI:Anthropic";
    public const string DeepSeekSection = "AI:DeepSeek";
    public const string JevSection = "AI:Jev";
    public const string DummySection = "AI:Dummy";

    /// <summary>Configuration section for a provider id (config keys are case-insensitive): <c>"openai"</c> → <c>"AI:openai"</c>.</summary>
    public static string ProviderSection(string providerId) => providerId switch
    {
        ProviderIds.OpenAI => OpenAISection,
        ProviderIds.Gemini => GeminiSection,
        ProviderIds.Anthropic => AnthropicSection,
        ProviderIds.DeepSeek => DeepSeekSection,
        ProviderIds.Jev => JevSection,
        ProviderIds.Dummy => DummySection,
        _ => $"{RootSection}:{providerId}"
    };
}
