using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Niro.AI.Embeddings;
using OpenAI;
using OpenAI.Embeddings;

namespace Niro.AI.OpenAI;

/// <summary>OpenAI text embeddings. <see cref="EmbeddingOptions.Dimensions"/> is honored by <c>text-embedding-3-*</c>; <see cref="EmbeddingOptions.TaskType"/> is ignored.</summary>
public sealed class OpenAIEmbedding(
    IOptions<OpenAIProviderOptions> options,
    [FromKeyedServices(ProviderIds.OpenAI)] OpenAIClient client) : IEmbedding
{
    /// <summary>OpenAI's per-request input limit.</summary>
    public const int MaxInputsPerRequest = 2048;

    private readonly OpenAIProviderOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, EmbeddingClient> _clients = new(StringComparer.Ordinal);

    public string ProviderId => ProviderIds.OpenAI;

    public async Task<float[]> GenerateEmbeddingAsync(string text, EmbeddingOptions? options = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        var result = await GetClient(options)
            .GenerateEmbeddingAsync(text, ToSdkOptions(options), ct)
            .ConfigureAwait(false);
        return result.Value.ToFloats().ToArray();
    }

    public async Task<List<float[]>> GenerateEmbeddingsAsync(
        IReadOnlyList<string> texts, EmbeddingOptions? options = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(texts);
        var vectors = new List<float[]>(texts.Count);
        if (texts.Count == 0) return vectors;

        var embeddingClient = GetClient(options);
        var sdkOptions = ToSdkOptions(options);
        foreach (var batch in texts.Chunk(MaxInputsPerRequest))
        {
            var result = await embeddingClient.GenerateEmbeddingsAsync(batch, sdkOptions, ct).ConfigureAwait(false);
            vectors.AddRange(result.Value.OrderBy(e => e.Index).Select(e => e.ToFloats().ToArray()));
        }

        return vectors;
    }

    private EmbeddingClient GetClient(EmbeddingOptions? options)
    {
        var model = options?.Model ?? _options.EmbeddingModel ?? OpenAIProviderOptions.DefaultEmbeddingModel;
        return _clients.GetOrAdd(model, client.GetEmbeddingClient);
    }

    private static EmbeddingGenerationOptions? ToSdkOptions(EmbeddingOptions? options) =>
        options?.Dimensions is { } dimensions ? new EmbeddingGenerationOptions { Dimensions = dimensions } : null;
}
