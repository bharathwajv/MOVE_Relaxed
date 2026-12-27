using System.Collections.Concurrent;
using Niro.AI.Agent;

namespace Module.AI.Infrastructure.Services;

/// <summary>Process-local agent history so the example API can continue a session without a database.</summary>
public sealed class InMemorySessionHistoryStore : ISessionHistoryStore
{
    private readonly ConcurrentDictionary<string, string> _sessions = new(StringComparer.Ordinal);

    public Task<string?> LoadAsync(string sessionId, CancellationToken ct = default) =>
        Task.FromResult(_sessions.TryGetValue(sessionId, out var history) ? history : null);

    public Task SaveAsync(string sessionId, string history, CancellationToken ct = default)
    {
        _sessions[sessionId] = history;
        return Task.CompletedTask;
    }
}
