namespace Niro.AI.OpenAI;

/// <summary>
/// OpenAI options, bound from <c>AI:OpenAI</c>. Set <see cref="Endpoint"/> for Azure OpenAI (v1 API) or any
/// OpenAI-compatible server; leave it empty for api.openai.com.
/// </summary>
public sealed class OpenAIProviderOptions : NiroProviderOptions
{
    public const string DefaultChatModel = "gpt-4.1";
    public const string DefaultImageModel = "gpt-image-1";
    public const string DefaultEmbeddingModel = "text-embedding-3-small";

    public OpenAIProviderOptions()
    {
        ChatModel = DefaultChatModel;
        ImageModel = DefaultImageModel;
        EmbeddingModel = DefaultEmbeddingModel;
    }

    /// <summary>Base URL, e.g. <c>https://&lt;resource&gt;.openai.azure.com/openai/v1/</c>. Null means the public OpenAI API.</summary>
    public string? Endpoint { get; set; }

    /// <summary>Sent as the <c>OpenAI-Organization</c> header.</summary>
    public string? Organization { get; set; }

    /// <summary>Sent as the <c>OpenAI-Project</c> header.</summary>
    public string? Project { get; set; }
}
