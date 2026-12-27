using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Niro.AI.Chat;
using Niro.AI.Tools;
using OpenAI;
using OpenAI.Chat;
using NiroChatMessage = Niro.AI.Agent.ChatMessage;

namespace Niro.AI.OpenAI;

/// <summary>
/// Single OpenAI chat call. <see cref="ChatCompletionRequest.ResponseFormat"/> maps to native structured output
/// (<c>json_schema</c>); strict formats are converted with <see cref="ToolSchemaJson.ToStrictSchema"/>.
/// </summary>
public sealed partial class OpenAIChatCompletion(
    IOptions<OpenAIProviderOptions> options,
    [FromKeyedServices(ProviderIds.OpenAI)] OpenAIClient client) : IChatCompletion
{
    private readonly OpenAIProviderOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, ChatClient> _chatClients = new(StringComparer.Ordinal);

    public string ProviderId => ProviderIds.OpenAI;

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var model = request.Model ?? _options.ChatModel ?? OpenAIProviderOptions.DefaultChatModel;
        var chat = _chatClients.GetOrAdd(model, client.GetChatClient);

        var completionOptions = new ChatCompletionOptions
        {
            Temperature = request.Temperature ?? _options.Temperature,
            MaxOutputTokenCount = request.MaxOutputTokens ?? _options.MaxOutputTokens
        };
        if (request.ResponseFormat is { } format) completionOptions.ResponseFormat = ToResponseFormat(format);
        OpenAIChatMapping.ApplyExtras(completionOptions, request.Extra, hasTools: false);

        var messages = OpenAIChatMapping.ToMessages(request.History ?? [], request.Instructions, includeToolMessages: false);
        messages.Add(new UserChatMessage(request.Prompt));

        ChatCompletion completion = await chat.CompleteChatAsync(messages, completionOptions, ct).ConfigureAwait(false);

        var (input, cached, output) = OpenAIChatMapping.GetUsage(completion);
        return new ChatCompletionResult
        {
            Text = OpenAIChatMapping.GetText(completion) ?? string.Empty,
            ProviderId = ProviderId,
            Model = completion.Model ?? model,
            FinishReason = OpenAIChatMapping.ToFinishReason(completion.FinishReason),
            InputTokens = input,
            CachedInputTokens = cached,
            OutputTokens = output
        };
    }

    private static ChatResponseFormat ToResponseFormat(JsonResponseFormat format)
    {
        var schema = format.Strict ? ToolSchemaJson.ToStrictSchema(format.Schema) : format.Schema;
        return ChatResponseFormat.CreateJsonSchemaFormat(
            ToSchemaName(format.Name),
            BinaryData.FromString(schema.ToJsonString()),
            format.Description,
            format.Strict);
    }

    /// <summary>OpenAI requires <c>^[a-zA-Z0-9_-]{1,64}$</c>.</summary>
    private static string ToSchemaName(string name)
    {
        var sanitized = InvalidSchemaNameChars().Replace(name ?? string.Empty, "_");
        if (sanitized.Length == 0) return "response";
        return sanitized.Length <= 64 ? sanitized : sanitized[..64];
    }

    [GeneratedRegex("[^a-zA-Z0-9_-]")]
    private static partial Regex InvalidSchemaNameChars();
}
