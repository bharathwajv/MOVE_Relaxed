using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DeepSeek.Core;
using DeepSeek.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Chat;
using Niro.AI.Tools;
using DeepSeekMessage = DeepSeek.Core.Models.Message;
using DeepSeekTool = DeepSeek.Core.Models.Tool;

namespace Niro.AI.DeepSeek;

/// <summary>
/// Single DeepSeek chat call, plus token streaming. <see cref="ChatCompletionRequest.ResponseFormat"/> is implemented
/// as one forced tool whose input schema is the requested schema; the tool input is returned as
/// <see cref="ChatCompletionResult.Text"/>. Chat Completions <c>response_format</c> only supports <c>json_object</c>,
/// which does not carry a schema. Non-object schemas are wrapped in <c>{"value": ...}</c> and unwrapped again.
/// When <see cref="JsonResponseFormat.Strict"/> is set, the schema goes through <see cref="ToolSchemaJson.ToStrictSchema"/>.
/// DeepSeek has no strict switch of its own.
/// </summary>
public sealed partial class DeepSeekChatCompletion(
    IOptions<DeepSeekProviderOptions> options,
    [FromKeyedServices(ProviderIds.DeepSeek)] DeepSeekClient client) : IStreamingChatCompletion
{
    private const string WrappedValueProperty = "value";
    private const string StreamDone = "[DONE]";

    private readonly DeepSeekProviderOptions _options = options.Value;

    public string ProviderId => ProviderIds.DeepSeek;

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (chatRequest, model, wrapped) = BuildRequest(request);
        var response = DeepSeekMapping.RequireResponse(client, await client.ChatAsync(chatRequest, ct).ConfigureAwait(false));
        return ToResult(response, model, request.ResponseFormat is not null, wrapped);
    }

    public async IAsyncEnumerable<ChatStreamUpdate> StreamAsync(
        ChatCompletionRequest request,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.ResponseFormat is not null)
        {
            var completed = await CompleteAsync(request, ct).ConfigureAwait(false);
            if (completed.Text.Length > 0)
                yield return new ChatStreamUpdate { Delta = completed.Text };
            yield return new ChatStreamUpdate { Done = true, Result = completed };
            yield break;
        }

        var (chatRequest, model, _) = BuildRequest(request);
        chatRequest.StreamOptions = new StreamOptions { IncludeUsage = true };

        var text = new StringBuilder();
        string? finish = null;
        string? responseModel = null;
        var usage = (Input: 0, Cached: 0, Output: 0);
        var sawChunk = false;

        var lines = client.ChatStreamWithStringAsync(chatRequest, ct)
            ?? throw new InvalidOperationException(client.ErrorMsg ?? "DeepSeek streaming is unavailable.");
        await foreach (var line in lines.ConfigureAwait(false))
        {
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                continue;

            var json = line["data:".Length..].Trim();
            if (json == StreamDone) break;

            var chunk = JsonSerializer.Deserialize<ChatResponse>(json, client.JsonSerializerOptions);
            if (chunk is null) continue;
            sawChunk = true;
            if (!string.IsNullOrEmpty(chunk.Model)) responseModel = chunk.Model;
            if (chunk.Usage is not null) usage = DeepSeekMapping.GetUsage(chunk);

            var choice = chunk.Choices.FirstOrDefault();
            if (choice is null) continue;
            if (!string.IsNullOrEmpty(choice.FinishReason)) finish = choice.FinishReason;

            var delta = choice.Delta?.GetTextContent();
            if (string.IsNullOrEmpty(delta)) continue;
            text.Append(delta);
            yield return new ChatStreamUpdate { Delta = delta };
        }

        if (!sawChunk && !string.IsNullOrWhiteSpace(client.ErrorMsg))
            throw new InvalidOperationException(client.ErrorMsg);

        yield return new ChatStreamUpdate
        {
            Done = true,
            Result = new ChatCompletionResult
            {
                Text = text.ToString(),
                ProviderId = ProviderId,
                Model = responseModel ?? model,
                FinishReason = finish,
                InputTokens = usage.Input,
                CachedInputTokens = usage.Cached,
                OutputTokens = usage.Output
            }
        };
    }

    private (ChatRequest Request, string Model, bool Wrapped) BuildRequest(ChatCompletionRequest request)
    {
        var model = request.Model ?? _options.ChatModel ?? DeepSeekProviderOptions.DefaultChatModel;
        var chatRequest = new ChatRequest
        {
            Model = model,
            MaxTokens = request.MaxOutputTokens ?? _options.MaxOutputTokens ?? DeepSeekProviderOptions.DefaultMaxOutputTokens,
            Messages = DeepSeekMapping.ToMessages(request.History ?? [], request.Instructions, includeToolMessages: false)
        };
        chatRequest.Messages.Add(DeepSeekMessage.NewUserMessage(request.Prompt));
        DeepSeekMapping.SetTemperature(chatRequest, request.Temperature ?? _options.Temperature);
        DeepSeekMapping.ApplyExtras(chatRequest, request.Extra);

        var wrapped = false;
        if (request.ResponseFormat is { } format)
        {
            var (tool, isWrapped) = ToResponseTool(format);
            wrapped = isWrapped;
            chatRequest.Tools = [tool];
            chatRequest.ToolChoice = JsonSerializer.SerializeToElement(new Dictionary<string, object>
            {
                ["type"] = "function",
                ["function"] = new Dictionary<string, string> { ["name"] = tool.Function.Name }
            });
        }

        return (chatRequest, model, wrapped);
    }

    private ChatCompletionResult ToResult(ChatResponse response, string model, bool expectsJson, bool wrapped)
    {
        var choice = response.Choices.FirstOrDefault();
        var (input, cached, output) = DeepSeekMapping.GetUsage(response);
        return new ChatCompletionResult
        {
            Text = GetResultText(choice?.Message, expectsJson, wrapped),
            ProviderId = ProviderId,
            Model = string.IsNullOrEmpty(response.Model) ? model : response.Model,
            FinishReason = choice?.FinishReason,
            InputTokens = input,
            CachedInputTokens = cached,
            OutputTokens = output
        };
    }

    private static (DeepSeekTool Tool, bool Wrapped) ToResponseTool(JsonResponseFormat format)
    {
        var schema = format.Schema.DeepClone();
        var wrapped = schema is not JsonObject obj || obj["type"]?.GetValue<string>() != "object";
        if (wrapped)
            schema = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject { [WrappedValueProperty] = schema },
                ["required"] = new JsonArray(WrappedValueProperty)
            };
        if (format.Strict) schema = ToolSchemaJson.ToStrictSchema(schema);

        var tool = new DeepSeekTool
        {
            Function = new RequestFunction
            {
                Name = ToToolName(format.Name),
                Description = format.Description ?? "Return the response as the input of this tool.",
                Parameters = schema
            }
        };
        return (tool, wrapped);
    }

    private static string GetResultText(DeepSeekMessage? message, bool expectsJson, bool wrapped)
    {
        var call = expectsJson ? message?.ToolCalls?.FirstOrDefault() : null;
        if (call is null) return DeepSeekMapping.GetText(message) ?? string.Empty;

        var json = string.IsNullOrWhiteSpace(call.Function?.Arguments) ? "{}" : call.Function.Arguments;
        if (!wrapped) return json;
        return JsonNode.Parse(json) is JsonObject obj && obj.TryGetPropertyValue(WrappedValueProperty, out var value)
            ? value?.ToJsonString() ?? "null"
            : json;
    }

    /// <summary>DeepSeek function names follow <c>^[a-zA-Z0-9_-]{1,64}$</c>.</summary>
    private static string ToToolName(string name)
    {
        var sanitized = InvalidToolNameChars().Replace(name ?? string.Empty, "_");
        if (sanitized.Length == 0) return "response";
        return sanitized.Length <= 64 ? sanitized : sanitized[..64];
    }

    [GeneratedRegex("[^a-zA-Z0-9_-]")]
    private static partial Regex InvalidToolNameChars();
}
