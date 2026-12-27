namespace Niro.AI.Gemini;

/// <summary>
/// Gemini options, bound from <c>AI:Gemini</c>. The Gemini Developer API needs <see cref="NiroProviderOptions.ApiKey"/>;
/// enterprise mode (Gemini Enterprise Agent Platform, formerly Vertex AI) uses <see cref="Project"/>/<see cref="Location"/>
/// with Google application default credentials, or an express-mode API key when no project is set.
/// </summary>
public sealed class GeminiProviderOptions : NiroProviderOptions
{
    public const string DefaultChatModel = "gemini-2.5-flash";
    public const string DefaultEmbeddingModel = "gemini-embedding-001";
    public const string DefaultImageModel = "imagen-4.0-generate-001";
    public const string DefaultImageEditModel = "gemini-2.5-flash-image";
    public const string DefaultMaskEditModel = "imagen-3.0-capability-001";
    public const string DefaultVideoModel = "veo-3.0-generate-001";

    /// <summary>Use the enterprise (Vertex AI) API instead of the Developer API. Required for mask edits.</summary>
    public bool Enterprise { get; set; }

    /// <summary>Google Cloud project id (enterprise only).</summary>
    public string? Project { get; set; }

    /// <summary>Google Cloud location, e.g. <c>us-central1</c> (enterprise only).</summary>
    public string? Location { get; set; }

    /// <summary>Gemini image model used for annotation edits and image-to-image (GenerateContent with IMAGE output).</summary>
    public string? ImageEditModel { get; set; }

    /// <summary>Imagen capability model used for mask edits (enterprise only).</summary>
    public string? MaskEditModel { get; set; }

    /// <summary>Fills unset model ids with the defaults above. Applied by <c>AddGeminiAI</c>.</summary>
    public void ApplyDefaults()
    {
        ChatModel ??= DefaultChatModel;
        EmbeddingModel ??= DefaultEmbeddingModel;
        ImageModel ??= DefaultImageModel;
        ImageEditModel ??= DefaultImageEditModel;
        MaskEditModel ??= DefaultMaskEditModel;
        VideoModel ??= DefaultVideoModel;
    }
}
