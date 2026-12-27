namespace Niro.AI.Chat;

/// <summary>
/// Optional token stream for <see cref="IChatCompletion"/>. Providers that only implement
/// <see cref="IChatCompletion"/> still work: the host can present <see cref="IChatCompletion.CompleteAsync"/>
/// as a single chunk with the same event shape.
/// </summary>
public interface IStreamingChatCompletion : IChatCompletion
{
    IAsyncEnumerable<ChatStreamUpdate> StreamAsync(ChatCompletionRequest request, CancellationToken ct = default);
}

/// <summary>
/// One piece of a streamed reply. Intermediate updates carry <see cref="Delta"/> only.
/// The last update has <see cref="Done"/> and the same <see cref="Result"/> <see cref="IChatCompletion.CompleteAsync"/> would return.
/// </summary>
public sealed record ChatStreamUpdate
{
    public string Delta { get; init; } = string.Empty;
    public bool Done { get; init; }
    public ChatCompletionResult? Result { get; init; }
}
