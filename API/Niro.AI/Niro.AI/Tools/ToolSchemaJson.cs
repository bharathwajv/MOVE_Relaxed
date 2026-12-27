using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Niro.AI.Tools;

/// <summary>
/// JSON helpers providers use to map core <see cref="Tool"/> schemas to their SDK types
/// (e.g. OpenAI <c>BinaryData</c>, Gemini <c>ParametersJsonSchema</c>, Anthropic <c>InputSchema</c>).
/// </summary>
public static class ToolSchemaJson
{
    /// <summary>camelCase, nulls omitted. The canonical way to serialize <see cref="Tool"/>/<see cref="Parameter"/>/<see cref="Property"/>.</summary>
    public static JsonSerializerOptions SerializerOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Case-insensitive, string enums, numbers from strings. Used to read model-produced tool arguments.</summary>
    public static JsonSerializerOptions ArgumentSerializerOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>The tool's argument schema as a JSON string, e.g. <c>{"type":"object","properties":{...}}</c>.</summary>
    public static string ParametersToJson(this Tool tool) => ToJson(tool.Parameters);

    /// <summary>The tool's argument schema as a mutable <see cref="JsonNode"/>.</summary>
    public static JsonObject ParametersToJsonNode(this Tool tool) => ToJsonNode(tool.Parameters);

    /// <summary>The tool's argument schema as a <see cref="JsonElement"/>.</summary>
    public static JsonElement ParametersToJsonElement(this Tool tool) =>
        JsonSerializer.SerializeToElement(tool.Parameters, SerializerOptions);

    public static string ToJson(Parameter parameter) => JsonSerializer.Serialize(parameter, SerializerOptions);

    public static JsonObject ToJsonNode(Parameter parameter) =>
        JsonSerializer.SerializeToNode(parameter, SerializerOptions)!.AsObject();

    public static string ToJson(Tool tool) => JsonSerializer.Serialize(tool, SerializerOptions);

    /// <summary>
    /// Returns a copy of <paramref name="schema"/> adapted for strict structured outputs (e.g. OpenAI <c>strict: true</c>):
    /// every object gets <c>additionalProperties: false</c> and all of its properties listed in <c>required</c>.
    /// </summary>
    public static JsonNode ToStrictSchema(JsonNode schema)
    {
        var copy = schema.DeepClone();
        MakeStrict(copy);
        return copy;
    }

    private static void MakeStrict(JsonNode? node)
    {
        if (node is not JsonObject obj) return;

        if (obj["type"]?.GetValue<string>() == "object")
        {
            obj["additionalProperties"] = false;
            if (obj["properties"] is JsonObject props)
            {
                obj["required"] = new JsonArray(props.Select(p => (JsonNode)JsonValue.Create(p.Key)!).ToArray());
                foreach (var (_, child) in props) MakeStrict(child);
            }
            else
            {
                obj["properties"] = new JsonObject();
                obj["required"] = new JsonArray();
            }
        }

        MakeStrict(obj["items"]);
    }
}
