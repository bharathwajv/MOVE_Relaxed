using System.Collections;
using System.Collections.Concurrent;

namespace Niro.AI.Tools;

/// <summary>
/// The core tool schemas of one <see cref="IToolProvider"/>, tagged with the provider's <see cref="Name"/>
/// so SDK-specific conversions can be cached per <c>providerId:toolProvider.Name</c>.
/// </summary>
public sealed class ToolSet : IReadOnlyList<Tool>
{
    private readonly IReadOnlyList<Tool> _tools;

    public static ToolSet Empty { get; } = new(string.Empty, []);

    public ToolSet(string name, IEnumerable<Tool> tools)
    {
        Name = name ?? string.Empty;
        _tools = tools.ToList();
    }

    /// <summary>The <see cref="IToolProvider.Name"/> these tools came from; empty for <see cref="Empty"/>.</summary>
    public string Name { get; }

    public bool IsEmpty => _tools.Count == 0;
    public int Count => _tools.Count;
    public Tool this[int index] => _tools[index];
    public IEnumerator<Tool> GetEnumerator() => _tools.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Process-wide cache of tool schemas. Schemas are built once per <see cref="IToolProvider.Name"/>
/// (a schema change needs a restart or <see cref="Clear"/>), and each LLM provider caches its SDK
/// conversion under <c>providerId:toolProvider.Name</c>.
/// </summary>
public static class ToolSchemaCache
{
    private const string CoreKeyPrefix = "niro";

    private static readonly ConcurrentDictionary<string, Lazy<Task<ToolSet>>> CoreSchemas = new();
    private static readonly ConcurrentDictionary<(string Key, Type Type), object> Converted = new();

    /// <summary>Returns the cached core schemas for <paramref name="toolProvider"/>, calling <see cref="IToolProvider.GetTools"/> once.</summary>
    public static async Task<ToolSet> GetOrCreateAsync(IToolProvider toolProvider, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(toolProvider);
        var key = $"{CoreKeyPrefix}:{toolProvider.Name}";
        var lazy = CoreSchemas.GetOrAdd(key, _ => new Lazy<Task<ToolSet>>(async () =>
            new ToolSet(toolProvider.Name, await toolProvider.GetTools(CancellationToken.None).ConfigureAwait(false))));

        try
        {
            return await lazy.Value.WaitAsync(ct).ConfigureAwait(false);
        }
        catch (Exception) when (lazy.Value.IsFaulted)
        {
            CoreSchemas.TryRemove(new KeyValuePair<string, Lazy<Task<ToolSet>>>(key, lazy));
            throw;
        }
    }

    /// <summary>
    /// Converts each core <see cref="Tool"/> to an SDK tool type once per <c>providerId:tools.Name</c> and caches the result.
    /// Empty tool sets are not cached.
    /// </summary>
    public static IReadOnlyList<T> GetOrAdd<T>(string providerId, ToolSet tools, Func<Tool, T> convert)
    {
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(convert);
        if (tools.IsEmpty) return [];

        return (IReadOnlyList<T>)Converted.GetOrAdd(
            ($"{providerId}:{tools.Name}", typeof(T)),
            _ => tools.Select(convert).ToList().AsReadOnly());
    }

    public static void Clear()
    {
        CoreSchemas.Clear();
        Converted.Clear();
    }
}
