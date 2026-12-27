using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;
using Niro.AI.Attributes;

namespace Niro.AI.Tools;

/// <summary>Builds <see cref="Tool"/> schemas by reflection over <see cref="ToolAttribute"/> methods.</summary>
public static class ToolSchemaBuilder
{
    [ThreadStatic] private static HashSet<Type>? _visiting;

    /// <summary>
    /// Creates one <see cref="Tool"/> per public instance method marked with <see cref="ToolAttribute"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">A tool method has more than one non-<see cref="CancellationToken"/> parameter, or its parameter is not a POCO.</exception>
    public static List<Tool> CreateTools(this IToolProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        return CreateTools(provider.GetType());
    }

    public static List<Tool> CreateTools(Type toolProviderType)
    {
        var tools = new List<Tool>();
        foreach (var (attribute, method, parameterType) in ToolMethods.Discover(toolProviderType))
        {
            tools.Add(new Tool
            {
                Name = attribute.Name,
                Description = attribute.Description,
                Parameters = parameterType is null
                    ? new Parameter { Properties = new Dictionary<string, Property>() }
                    : CreateParameter(parameterType)
            });
        }

        return tools;
    }

    /// <summary>Builds the root object schema for a POCO type (also used for JSON-schema chat responses).</summary>
    public static Parameter CreateParameter(Type pocoType)
    {
        ArgumentNullException.ThrowIfNull(pocoType);
        var visiting = _visiting ??= [];
        visiting.Add(pocoType);
        try
        {
            var (properties, required) = CreateProperties(pocoType);
            return new Parameter { Properties = properties, Required = required };
        }
        finally
        {
            visiting.Remove(pocoType);
        }
    }

    public static Parameter CreateParameter<T>() => CreateParameter(typeof(T));

    private static (Dictionary<string, Property> Properties, List<string>? Required) CreateProperties(Type type)
    {
        var properties = new Dictionary<string, Property>();
        var required = new List<string>();

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanRead || prop.GetIndexParameters().Length > 0) continue;
            if (prop.IsDefined(typeof(IgnoreAttribute), true) || prop.IsDefined(typeof(JsonIgnoreAttribute), true)) continue;

            var name = prop.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? ToCamelCase(prop.Name);
            var schema = CreatePropertySchema(prop.PropertyType);
            var description = prop.GetCustomAttribute<DescriptionAttribute>()?.Description;
            if (description is not null) schema = schema with { Description = description };

            properties[name] = schema;

            if (IsRequired(prop)) required.Add(name);
        }

        return (properties, required.Count > 0 ? required : null);
    }

    private static bool IsRequired(PropertyInfo prop) =>
        prop.IsDefined(typeof(Attributes.RequiredAttribute), true)
        || prop.IsDefined(typeof(System.ComponentModel.DataAnnotations.RequiredAttribute), true)
        || prop.IsDefined(typeof(JsonRequiredAttribute), true);

    private static Property CreatePropertySchema(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        if (type.IsEnum)
            return new Property { Type = "string", Enum = [.. Enum.GetNames(type)] };

        if (type == typeof(string) || type == typeof(char)) return new Property { Type = "string" };
        if (type == typeof(bool)) return new Property { Type = "boolean" };
        if (IsInteger(type)) return new Property { Type = "integer" };
        if (type == typeof(decimal) || type == typeof(double) || type == typeof(float)) return new Property { Type = "number" };
        if (type == typeof(DateTime) || type == typeof(DateTimeOffset)) return new Property { Type = "string", Format = "date-time" };
        if (type == typeof(DateOnly)) return new Property { Type = "string", Format = "date" };
        if (type == typeof(TimeOnly) || type == typeof(TimeSpan)) return new Property { Type = "string", Format = "time" };
        if (type == typeof(Guid)) return new Property { Type = "string", Format = "uuid" };
        if (type == typeof(Uri)) return new Property { Type = "string", Format = "uri" };

        if (IsDictionary(type)) return new Property { Type = "object" };

        var elementType = GetElementType(type);
        if (elementType is not null)
            return new Property { Type = "array", Items = CreatePropertySchema(elementType) };

        if (type.IsClass || (type.IsValueType && !type.IsPrimitive))
            return CreateObjectSchema(type);

        return new Property { Type = "string" };
    }

    private static Property CreateObjectSchema(Type type)
    {
        if (type == typeof(object)) return new Property { Type = "object" };

        var visiting = _visiting ??= [];
        if (!visiting.Add(type)) return new Property { Type = "object" };
        try
        {
            var (properties, required) = CreateProperties(type);
            return new Property { Type = "object", Properties = properties, Required = required };
        }
        finally
        {
            visiting.Remove(type);
        }
    }

    private static bool IsInteger(Type t) =>
        t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte)
        || t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort) || t == typeof(sbyte);

    private static bool IsDictionary(Type t) =>
        typeof(IDictionary).IsAssignableFrom(t)
        || t.GetInterfaces().Append(t).Any(i => i.IsGenericType &&
            (i.GetGenericTypeDefinition() == typeof(IDictionary<,>) || i.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));

    private static Type? GetElementType(Type t)
    {
        if (t == typeof(string)) return null;
        if (t.IsArray) return t.GetElementType();
        var enumerable = t.GetInterfaces().Append(t)
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return enumerable?.GetGenericArguments()[0];
    }

    internal static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) || char.IsLower(name[0]) ? name : char.ToLowerInvariant(name[0]) + name[1..];
}

/// <summary>Shared discovery of <see cref="ToolAttribute"/> methods for the schema builder and the invoker.</summary>
internal static class ToolMethods
{
    public static IEnumerable<(ToolAttribute Attribute, MethodInfo Method, Type? ParameterType)> Discover(Type providerType)
    {
        foreach (var method in providerType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            var attribute = method.GetCustomAttribute<ToolAttribute>();
            if (attribute is null) continue;

            var parameters = method.GetParameters().Where(p => p.ParameterType != typeof(CancellationToken)).ToArray();
            if (parameters.Length > 1)
                throw new InvalidOperationException(
                    $"Tool method '{providerType.Name}.{method.Name}' must have zero or one parameter (plus an optional CancellationToken).");

            var parameterType = parameters.Length == 1 ? parameters[0].ParameterType : null;
            if (parameterType is not null && (parameterType == typeof(string) || !parameterType.IsClass))
                throw new InvalidOperationException(
                    $"Tool method '{providerType.Name}.{method.Name}' parameter must be a POCO class, not '{parameterType.Name}'.");

            yield return (attribute, method, parameterType);
        }
    }
}
