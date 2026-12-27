using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Niro.AI.Chat;

namespace Niro.AI.Dummy;

/// <summary>
/// Stand-in chat completion. <see cref="CompleteAsync"/> returns the full reply.
/// <see cref="StreamAsync"/> yields the same text in word chunks, then a final update with the same result.
/// Structured output (<see cref="ChatCompletionRequest.ResponseFormat"/>) is filled from the schema.
/// </summary>
public sealed class DummyChatCompletion(IOptions<DummyProviderOptions> options) : IStreamingChatCompletion
{
    private readonly DummyProviderOptions _options = options.Value;

    public string ProviderId => ProviderIds.Dummy;

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await DummySimulator.DelayAsync(_options.SimulatedDelayMs, ct).ConfigureAwait(false);
        return Build(request);
    }

    public async IAsyncEnumerable<ChatStreamUpdate> StreamAsync(
        ChatCompletionRequest request,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = Build(request);
        foreach (var chunk in DummySimulator.Chunks(result.Text))
        {
            ct.ThrowIfCancellationRequested();
            await DummySimulator.DelayAsync(_options.StreamChunkDelayMs, ct).ConfigureAwait(false);
            yield return new ChatStreamUpdate { Delta = chunk };
        }

        yield return new ChatStreamUpdate { Done = true, Result = result };
    }

    private ChatCompletionResult Build(ChatCompletionRequest request)
    {
        var model = request.Model ?? _options.ChatModel ?? DummyProviderOptions.DefaultChatModel;
        return DummySimulator.ToResult(request, ProviderId, model, DummySimulator.BuildText(request));
    }
}
