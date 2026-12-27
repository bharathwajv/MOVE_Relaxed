namespace Niro.AI.Anthropic;

/// <summary>
/// Anthropic (Claude) options, bound from <c>AI:Anthropic</c>. Claude has no image, video or embedding API, so only
/// <see cref="NiroProviderOptions.ChatModel"/> is used. <see cref="NiroProviderOptions.MaxOutputTokens"/> is required by
/// the Messages API and defaults to <see cref="DefaultMaxOutputTokens"/>.
/// </summary>
public sealed class AnthropicProviderOptions : NiroProviderOptions
{
    public const string DefaultChatModel = "claude-sonnet-4-6";
    public const int DefaultMaxOutputTokens = 4096;

    public AnthropicProviderOptions()
    {
        ChatModel = DefaultChatModel;
        MaxOutputTokens = DefaultMaxOutputTokens;
    }

    /// <summary>API root (the SDK appends <c>v1/messages</c>), e.g. a proxy. Null means <c>https://api.anthropic.com/</c>.</summary>
    public string? BaseUrl { get; set; }
}
