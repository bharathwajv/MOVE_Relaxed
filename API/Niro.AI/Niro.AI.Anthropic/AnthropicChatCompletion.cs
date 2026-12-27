using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Anthropic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Chat;
using Niro.AI.Tools;
using AnthropicTool = Anthropic.Tool;
using JsonValue = System.Text.Json.Nodes.JsonValue;

namespace Niro.AI.Anthropic;

/// <summary>
/// Single Claude call. <see cref="ChatCompletionRequest.ResponseFormat"/> is implemented as one forced tool
/// (<c>tool_choice: tool</c>) whose input schema is the requested schema; the tool input is returned as
/// <see cref="ChatCompletionResult.Text"/>. Non-object schemas are wrapped in <c>{"value": ...}</c> and unwrapped again.
/// Strict formats set <c>strict: true</c> with <see cref="ToolSchemaJson.ToStrictSchema"/>.
/// </summary>
public sealed partial class AnthropicChatCompletion(
    IOptions<AnthropicProviderOptions> options,
    [FromKeyedServices(ProviderIds.Anthropic)] AnthropicClient client) : IChatCompletion
{
    private const string WrappedValueProperty = "value";

    private readonly AnthropicProviderOptions _options = options.Value;

    public string ProviderId => ProviderIds.Anthropic;

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var model = request.Model ?? _options.ChatModel ?? AnthropicProviderOptions.DefaultChatModel;

        var createParams = new CreateMessageParams
        {
            Model = model,
            MaxTokens = request.MaxOutputTokens ?? _options.MaxOutputTokens ?? AnthropicProviderOptions.DefaultMaxOutputTokens,
            Messages = AnthropicMapping.ToMessages([.. request.History ?? [], ChatMessage.User(request.Prompt)], includeToolMessages: false)
        };
        AnthropicMapping.SetTemperature(createParams, request.Temperature ?? _options.Temperature);
        if (!string.IsNullOrWhiteSpace(request.Instructions)) createParams.System = request.Instructions;

        var wrapped = false;
        if (request.ResponseFormat is { } format)
        {
            var (tool, isWrapped) = ToResponseTool(format);
            wrapped = isWrapped;
            createParams.Tools = [tool];
            createParams.ToolChoice = new ToolChoiceTool { Name = tool.Name };
        }

        var message = await client.MessagesPostAsync(createParams, cancellationToken: ct).ConfigureAwait(false);

        var (input, cached, output) = AnthropicMapping.GetUsage(message);
        return new ChatCompletionResult
        {
            Text = GetResultText(message, request.ResponseFormat is not null, wrapped),
            ProviderId = ProviderId,
            Model = (string?)message.Model ?? model,
            FinishReason = AnthropicMapping.ToFinishReason(message.StopReason),
            InputTokens = input,
            CachedInputTokens = cached,
            OutputTokens = output
        };
    }

    private static (AnthropicTool Tool, bool Wrapped) ToResponseTool(JsonResponseFormat format)
    {
        var schema = format.Schema.DeepClone();
        var wrapped = !(schema is JsonObject obj && obj["type"] is JsonValue type
                        && type.TryGetValue<string>(out var typeName) && typeName == "object");
        if (wrapped)
            schema = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject { [WrappedValueProperty] = schema },
                ["required"] = new JsonArray(WrappedValueProperty)
            };
        if (format.Strict) schema = ToolSchemaJson.ToStrictSchema(schema);

        var tool = new AnthropicTool
        {
            Name = ToToolName(format.Name),
            Description = format.Description ?? "Return the response as the input of this tool.",
            InputSchema = AnthropicMapping.ToInputSchema(schema),
            Strict = format.Strict ? true : null
        };
        return (tool, wrapped);
    }

    /// <summary>Returns the forced tool's input JSON, or the text when no tool was called (e.g. <c>max_tokens</c>).</summary>
    private static string GetResultText(Message message, bool expectsJson, bool wrapped)
    {
        var toolUse = expectsJson ? message.Content.FirstOrDefault(b => b.IsToolUse).ToolUse : null;
        if (toolUse is null) return AnthropicMapping.GetText(message) ?? string.Empty;

        var json = AnthropicMapping.InputToJson(toolUse.Input);
        if (!wrapped) return json;
        return JsonNode.Parse(json) is JsonObject obj && obj.TryGetPropertyValue(WrappedValueProperty, out var value)
            ? value?.ToJsonString() ?? "null"
            : json;
    }

    /// <summary>Anthropic requires <c>^[a-zA-Z0-9_-]{1,64}$</c>.</summary>
    private static string ToToolName(string name)
    {
        var sanitized = InvalidToolNameChars().Replace(name ?? string.Empty, "_");
        if (sanitized.Length == 0) return "response";
        return sanitized.Length <= 64 ? sanitized : sanitized[..64];
    }

    [GeneratedRegex("[^a-zA-Z0-9_-]")]
    private static partial Regex InvalidToolNameChars();
}
