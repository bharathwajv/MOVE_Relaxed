namespace Niro.AI.Tools;

/// <summary>
/// Provider-neutral tool definition. Serialize with <see cref="ToolSchemaJson.SerializerOptions"/>
/// (camelCase, nulls omitted) to get a standard JSON-schema function declaration.
/// </summary>
public sealed record Tool
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public Parameter Parameters { get; init; } = new();
}

/// <summary>Root JSON schema of a tool's arguments. Always <c>type: "object"</c>.</summary>
public sealed record Parameter
{
    public string Type { get; init; } = "object";
    public List<string>? Required { get; init; }
    public Dictionary<string, Property>? Properties { get; init; }
}

/// <summary>JSON schema for one property. <see cref="Enum"/> is set for C# enums (<c>type: "string"</c>).</summary>
public sealed record Property
{
    public required string Type { get; init; }
    public string? Format { get; init; }
    public string? Description { get; init; }
    public Dictionary<string, Property>? Properties { get; init; }
    public List<string>? Required { get; init; }
    public Property? Items { get; init; }
    public List<string>? Enum { get; init; }
}
