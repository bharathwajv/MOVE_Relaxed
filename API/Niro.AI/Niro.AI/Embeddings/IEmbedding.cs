namespace Niro.AI.Embeddings;

/// <summary>Text embeddings. Registered as a keyed service under its <see cref="ProviderId"/> (OpenAI, Gemini).</summary>
public interface IEmbedding
{
    string ProviderId { get; }

    Task<float[]> GenerateEmbeddingAsync(string text, EmbeddingOptions? options = null, CancellationToken ct = default);

    /// <summary>Returns one vector per input, in input order.</summary>
    Task<List<float[]>> GenerateEmbeddingsAsync(IReadOnlyList<string> texts, EmbeddingOptions? options = null, CancellationToken ct = default);
}

public sealed record EmbeddingOptions
{
    /// <summary>Defaults to the provider's <see cref="NiroProviderOptions.EmbeddingModel"/>.</summary>
    public string? Model { get; init; }

    /// <summary>Output dimensionality, where the model supports it.</summary>
    public int? Dimensions { get; init; }

    /// <summary>Provider task hint, e.g. Gemini <c>RETRIEVAL_QUERY</c>.</summary>
    public string? TaskType { get; init; }

    /// <summary>Provider-specific extras; keys are matched case-insensitively (<see cref="ExtraExtensions.GetExtra"/>). No built-in provider reads any yet.</summary>
    public Dictionary<string, string>? Extra { get; init; }
}
