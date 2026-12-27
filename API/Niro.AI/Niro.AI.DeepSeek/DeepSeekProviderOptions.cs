using DeepSeek.Core;

namespace Niro.AI.DeepSeek;

/// <summary>
/// DeepSeek options, bound from <c>AI:DeepSeek</c>. DeepSeek has no embedding or image/video generation API in
/// <c>Ater.DeepSeek.Core</c>, so only <see cref="NiroProviderOptions.ChatModel"/> is used.
/// <see cref="NiroProviderOptions.MaxOutputTokens"/> defaults to <see cref="DefaultMaxOutputTokens"/>.
/// </summary>
public sealed class DeepSeekProviderOptions : NiroProviderOptions
{
    public const string DefaultChatModel = DeepSeekModels.Flash;
    public const int DefaultMaxOutputTokens = 4096;

    public DeepSeekProviderOptions()
    {
        ChatModel = DefaultChatModel;
        MaxOutputTokens = DefaultMaxOutputTokens;
    }

    /// <summary>
    /// API root, for example a proxy or a local OpenAI-compatible server. Null means <c>https://api.deepseek.com/</c>.
    /// When set, <see cref="NiroProviderOptions.ApiKey"/> may be empty (local servers that do not check a key).
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>HttpClient timeout in seconds. Null means the SDK default of 120.</summary>
    public int? TimeoutSeconds { get; set; }
}
