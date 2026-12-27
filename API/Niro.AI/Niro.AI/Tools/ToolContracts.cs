namespace Niro.AI.Tools;

/// <summary>
/// A set of functions exposed to the model. <see cref="Name"/> must be unique across the app
/// because it is the tool-schema cache key.
/// </summary>
/// <remarks>
/// Typical implementation: <c>GetTools =&gt; Task.FromResult(this.CreateTools())</c> and
/// <c>ExecuteToolAsync =&gt; this.InvokeToolAsync(request, ct)</c>, with one <see cref="ToolAttribute"/> method per tool.
/// </remarks>
public interface IToolProvider
{
    string Name { get; }

    Task<List<Tool>> GetTools(CancellationToken ct = default);

    Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default);
}

/// <summary>A tool call from the model. <paramref name="Request"/> is the raw JSON arguments.</summary>
public sealed record ToolRequest(string Name, string Request);

/// <summary>A tool result. <paramref name="Data"/> is JSON or error text and is sent back to the model verbatim.</summary>
public sealed record ToolResponse(bool Success, string Data);

/// <summary>
/// Marks a public instance method of an <see cref="IToolProvider"/> as a tool.
/// The method takes zero or one POCO parameter (plus an optional <see cref="CancellationToken"/>).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ToolAttribute(string name, string description) : Attribute
{
    public string Name { get; } = name;
    public string Description { get; } = description;
}
