using System.Text.Json.Nodes;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Chat;
using Niro.AI.Tools;

namespace Niro.AI.Gemini;

/// <summary>
/// Single Gemini call without tools. <see cref="ChatCompletionRequest.ResponseFormat"/> maps to native structured output
/// (<c>ResponseMimeType = application/json</c> + <c>ResponseJsonSchema</c>, see <see cref="ToResponseSchema"/>).
/// Tool calls and tool results in <see cref="ChatCompletionRequest.History"/> are dropped; assistant text is kept.
/// </summary>
public sealed class GeminiChatCompletion(
    [FromKeyedServices(ProviderIds.Gemini)] Client client,
    IOptions<GeminiProviderOptions> options) : IChatCompletion
{
    private const string JsonMimeType = "application/json";

    private readonly GeminiProviderOptions _options = options.Value;

    public string ProviderId => ProviderIds.Gemini;

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var model = request.Model ?? _options.ChatModel ?? throw new InvalidOperationException("No Gemini chat model configured.");

        var config = new GenerateContentConfig
        {
            SystemInstruction = GeminiMapper.SystemInstruction(request.Instructions),
            Temperature = request.Temperature ?? _options.Temperature,
            MaxOutputTokens = request.MaxOutputTokens ?? _options.MaxOutputTokens,
            ThinkingConfig = GeminiMapper.ThinkingConfig(request.Extra)
        };
        if (request.ResponseFormat is { } format)
        {
            config.ResponseMimeType = JsonMimeType;
            config.ResponseJsonSchema = ToResponseSchema(format);
        }

        var messages = (request.History ?? []).Append(ChatMessage.User(request.Prompt)).ToList();
        var response = await client.Models
            .GenerateContentAsync(model, GeminiMapper.ToContents(messages, includeToolMessages: false), config, ct)
            .ConfigureAwait(false);

        var (input, cached, output) = GeminiMapper.Usage(response.UsageMetadata);
        return new ChatCompletionResult
        {
            Text = GeminiMapper.ResponseText(response),
            ProviderId = ProviderId,
            Model = response.ModelVersion ?? model,
            FinishReason = GeminiMapper.FinishReason(response),
            InputTokens = input,
            CachedInputTokens = cached,
            OutputTokens = output
        };
    }

    /// <summary>
    /// Gemini has no strict/non-strict switch (the schema always constrains decoding), so <see cref="JsonResponseFormat.Strict"/>
    /// applies <see cref="ToolSchemaJson.ToStrictSchema"/> for the same shape as OpenAI/Anthropic (all properties required,
    /// no additional properties). <see cref="JsonResponseFormat.Description"/> becomes the root schema's <c>description</c>
    /// unless it already has one; <see cref="JsonResponseFormat.Name"/> has no Gemini equivalent.
    /// </summary>
    internal static JsonNode ToResponseSchema(JsonResponseFormat format)
    {
        var schema = format.Strict ? ToolSchemaJson.ToStrictSchema(format.Schema) : format.Schema.DeepClone();
        if (!string.IsNullOrWhiteSpace(format.Description) && schema is JsonObject obj && !obj.ContainsKey("description"))
            obj["description"] = format.Description;
        return schema;
    }
}
