using System.Globalization;

namespace Niro.AI;

/// <summary>
/// Reads provider-specific <c>Extra</c> values (<see cref="Agent.AgentRunOptions.Extra"/>,
/// <see cref="Chat.ChatCompletionRequest.Extra"/>, <see cref="Generation.GenerationRequest.Extra"/>,
/// <see cref="Embeddings.EmbeddingOptions.Extra"/>). Keys match case-insensitively whatever comparer the dictionary uses;
/// values are trimmed and blank values count as missing.
/// </summary>
public static class ExtraExtensions
{
    public static string? GetExtra(this IReadOnlyDictionary<string, string>? extra, string key)
    {
        if (extra is null) return null;
        if (!extra.TryGetValue(key, out var value))
            value = extra.FirstOrDefault(kv => string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>Parses the value with <see cref="CultureInfo.InvariantCulture"/> (e.g. <c>bool</c>, <c>int</c>).</summary>
    public static bool TryGetExtra<T>(this IReadOnlyDictionary<string, string>? extra, string key, out T value) where T : IParsable<T>
    {
        if (extra.GetExtra(key) is { } raw && T.TryParse(raw, CultureInfo.InvariantCulture, out var parsed))
        {
            value = parsed;
            return true;
        }

        value = default!;
        return false;
    }
}
