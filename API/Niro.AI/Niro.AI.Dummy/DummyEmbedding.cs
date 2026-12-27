using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Niro.AI.Embeddings;

namespace Niro.AI.Dummy;

/// <summary>Deterministic unit vectors derived from a hash of the input. The same text always maps to the same vector.</summary>
public sealed class DummyEmbedding(IOptions<DummyProviderOptions> options) : IEmbedding
{
    private readonly DummyProviderOptions _options = options.Value;

    public string ProviderId => ProviderIds.Dummy;

    public async Task<float[]> GenerateEmbeddingAsync(string text, EmbeddingOptions? options = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        var vectors = await GenerateEmbeddingsAsync([text], options, ct).ConfigureAwait(false);
        return vectors[0];
    }

    public async Task<List<float[]>> GenerateEmbeddingsAsync(
        IReadOnlyList<string> texts, EmbeddingOptions? options = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(texts);
        await DummySimulator.DelayAsync(_options.SimulatedDelayMs, ct).ConfigureAwait(false);

        var dimensions = options?.Dimensions ?? _options.EmbeddingDimensions;
        if (dimensions < 1)
            throw new ArgumentOutOfRangeException(nameof(options), "Embedding dimensions must be at least 1.");

        return texts.Select(text => Vector(text, dimensions)).ToList();
    }

    private static float[] Vector(string text, int dimensions)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        var values = new float[dimensions];
        for (var i = 0; i < dimensions; i++)
            values[i] = MathF.Sin((hash[i % hash.Length] / 255f) + i);

        var norm = MathF.Sqrt(values.Sum(value => value * value));
        if (norm > 0)
        {
            for (var i = 0; i < dimensions; i++)
                values[i] /= norm;
        }

        return values;
    }
}
