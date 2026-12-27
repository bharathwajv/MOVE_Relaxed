using System.Text.Json;
using System.Text.Json.Nodes;
using Niro.AI.Agent;
using Niro.AI.Tools;

namespace Niro.AI.Chat;

/// <summary>
/// A single model call with no tools, optionally constrained to a JSON schema (slot extraction, classification, etc.).
/// Registered as a keyed service under its <see cref="ProviderId"/>.
/// </summary>
public interface IChatCompletion
{
    string ProviderId { get; }

    Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default);
}

public sealed record ChatCompletionRequest
{
    public required string Prompt { get; init; }

    /// <summary>System instructions.</summary>
    public string? Instructions { get; init; }

    /// <summary>Optional prior messages (placed before <see cref="Prompt"/>). Tool messages may be ignored by providers.</summary>
    public IReadOnlyList<ChatMessage>? History { get; init; }

    /// <summary>When set, the provider must return JSON matching the schema (native structured output where available).</summary>
    public JsonResponseFormat? ResponseFormat { get; init; }

    /// <summary>Defaults to the provider's <see cref="NiroProviderOptions.ChatModel"/>.</summary>
    public string? Model { get; init; }

    public float? Temperature { get; init; }
    public int? MaxOutputTokens { get; init; }

    /// <summary>Provider-specific extras; keys are matched case-insensitively (<see cref="ExtraExtensions.GetExtra"/>).</summary>
    public Dictionary<string, string>? Extra { get; init; }
}

/// <summary>
/// JSON-schema response constraint. <see cref="Schema"/> is a standard JSON schema object; providers needing strict
/// schemas can use <see cref="ToolSchemaJson.ToStrictSchema"/>. Providers without native support should put the
/// schema in the instructions and ask for JSON only.
/// </summary>
public sealed record JsonResponseFormat(string Name, JsonNode Schema, string? Description = null, bool Strict = true)
{
    /// <summary>Builds the schema from a POCO with the same rules as tool parameters.</summary>
    public static JsonResponseFormat For<T>(string? name = null, string? description = null, bool strict = true) =>
        new(name ?? typeof(T).Name, ToolSchemaJson.ToJsonNode(ToolSchemaBuilder.CreateParameter<T>()), description, strict);

    public static JsonResponseFormat FromJson(string name, string jsonSchema, string? description = null, bool strict = true) =>
        new(name, JsonNode.Parse(jsonSchema) ?? throw new ArgumentException("Schema is empty.", nameof(jsonSchema)), description, strict);

    public string SchemaJson => Schema.ToJsonString();
}

public sealed record ChatCompletionResult
{
    public string Text { get; init; } = string.Empty;
    public string ProviderId { get; init; } = string.Empty;
    public string? Model { get; init; }
    public string? FinishReason { get; init; }

    /// <summary>All input tokens including cached ones (same convention as <see cref="ModelTurn"/>).</summary>
    public int InputTokens { get; init; }

    public int CachedInputTokens { get; init; }
    public int OutputTokens { get; init; }
    public int TotalTokens => InputTokens + OutputTokens;

    /// <summary>Deserializes <see cref="Text"/> (tolerating a surrounding ```json fence).</summary>
    public T? Deserialize<T>() => JsonSerializer.Deserialize<T>(StripCodeFence(Text), ToolSchemaJson.ArgumentSerializerOptions);

    internal static string StripCodeFence(string text)
    {
        var t = text.Trim();
        if (!t.StartsWith("```", StringComparison.Ordinal)) return t;
        var firstNewLine = t.IndexOf('\n');
        var lastFence = t.LastIndexOf("```", StringComparison.Ordinal);
        return firstNewLine >= 0 && lastFence > firstNewLine ? t[(firstNewLine + 1)..lastFence].Trim() : t;
    }
}

public static class ChatCompletionExtensions
{
    public static Task<ChatCompletionResult> CompleteAsync(
        this IChatCompletion chat, string prompt, string? instructions = null, CancellationToken ct = default) =>
        chat.CompleteAsync(new ChatCompletionRequest { Prompt = prompt, Instructions = instructions }, ct);

    /// <summary>Structured output: builds the schema from <typeparamref name="T"/>, calls the model and deserializes the reply.</summary>
    public static async Task<T?> CompleteJsonAsync<T>(
        this IChatCompletion chat, string prompt, string? instructions = null, CancellationToken ct = default)
    {
        var result = await chat.CompleteAsync(new ChatCompletionRequest
        {
            Prompt = prompt,
            Instructions = instructions,
            ResponseFormat = JsonResponseFormat.For<T>()
        }, ct).ConfigureAwait(false);
        return result.Deserialize<T>();
    }
}
