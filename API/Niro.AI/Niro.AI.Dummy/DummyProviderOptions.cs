namespace Niro.AI.Dummy;

/// <summary>
/// Dummy provider options, bound from <c>AI:Dummy</c>. No API key is required.
/// The provider never calls the network; it returns deterministic stand-in results for every contract.
/// </summary>
public sealed class DummyProviderOptions : NiroProviderOptions
{
    public const string DefaultChatModel = "dummy-chat";
    public const string DefaultEmbeddingModel = "dummy-embedding";
    public const string DefaultImageModel = "dummy-image";
    public const string DefaultVideoModel = "dummy-video";
    public const int DefaultEmbeddingDimensions = 8;

    public DummyProviderOptions()
    {
        ChatModel = DefaultChatModel;
        EmbeddingModel = DefaultEmbeddingModel;
        ImageModel = DefaultImageModel;
        VideoModel = DefaultVideoModel;
        MaxOutputTokens = 1024;
    }

    /// <summary>Pause between streamed chat chunks. <c>0</c> yields the whole reply immediately.</summary>
    public int StreamChunkDelayMs { get; set; } = 20;

    /// <summary>Pause before a completed chat, agent, embedding or generation call. <c>0</c> returns immediately.</summary>
    public int SimulatedDelayMs { get; set; }

    /// <summary>Vector length when a request does not set <c>EmbeddingOptions.Dimensions</c>.</summary>
    public int EmbeddingDimensions { get; set; } = DefaultEmbeddingDimensions;
}
