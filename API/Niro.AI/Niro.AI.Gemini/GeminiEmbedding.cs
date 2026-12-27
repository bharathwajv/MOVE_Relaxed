using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Niro.AI.Embeddings;

namespace Niro.AI.Gemini;

/// <summary>Gemini text embeddings (<c>Models.EmbedContentAsync</c>). Batches are sent in chunks of <see cref="MaxBatchSize"/>.</summary>
public sealed class GeminiEmbedding(
    [FromKeyedServices(ProviderIds.Gemini)] Client client,
    IOptions<GeminiProviderOptions> options) : IEmbedding
{
    /// <summary>Developer API limit for one batch embed request.</summary>
    public const int MaxBatchSize = 100;

    private readonly GeminiProviderOptions _options = options.Value;

    public string ProviderId => ProviderIds.Gemini;

    public async Task<float[]> GenerateEmbeddingAsync(string text, EmbeddingOptions? options = null, CancellationToken ct = default)
    {
        var vectors = await GenerateEmbeddingsAsync([text], options, ct).ConfigureAwait(false);
        return vectors[0];
    }

    public async Task<List<float[]>> GenerateEmbeddingsAsync(
        IReadOnlyList<string> texts, EmbeddingOptions? options = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(texts);
        var model = options?.Model ?? _options.EmbeddingModel ?? throw new InvalidOperationException("No Gemini embedding model configured.");
        var config = new EmbedContentConfig { TaskType = options?.TaskType, OutputDimensionality = options?.Dimensions };

        var result = new List<float[]>(texts.Count);
        foreach (var chunk in texts.Chunk(MaxBatchSize))
        {
            var contents = chunk.Select(t => new Content { Parts = [Part.FromText(t)] }).ToList();
            var response = await client.Models.EmbedContentAsync(model, contents, config, ct).ConfigureAwait(false);
            var embeddings = response.Embeddings ?? [];
            if (embeddings.Count != chunk.Length)
                throw new InvalidOperationException($"Gemini returned {embeddings.Count} embeddings for {chunk.Length} inputs.");

            result.AddRange(embeddings.Select(e => (e.Values ?? []).Select(v => (float)v).ToArray()));
        }

        return result;
    }
}
