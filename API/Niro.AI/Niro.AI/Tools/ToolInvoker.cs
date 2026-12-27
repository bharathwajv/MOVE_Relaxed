using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;

namespace Niro.AI.Tools;

/// <summary>Reflection-based dispatch of a <see cref="ToolRequest"/> to the matching <see cref="ToolAttribute"/> method.</summary>
public static class ToolInvoker
{
    private sealed record ToolMethod(MethodInfo Method, Type? ParameterType);

    private static readonly ConcurrentDictionary<Type, Dictionary<string, ToolMethod>> Methods = new();

    /// <summary>
    /// Finds the tool method by name, deserializes the JSON arguments (case-insensitive) and invokes it.
    /// An unknown tool or invalid JSON returns <c>ToolResponse(false, ...)</c>; exceptions thrown by the tool itself propagate.
    /// </summary>
    /// <remarks>
    /// Supported return types: <see cref="ToolResponse"/>, <c>Task&lt;ToolResponse&gt;</c>, <c>ValueTask&lt;ToolResponse&gt;</c>,
    /// <see cref="Task"/>/<see cref="ValueTask"/> (empty success), or any other value/awaited value (serialized to JSON as a success).
    /// </remarks>
    public static async Task<ToolResponse> InvokeToolAsync(this IToolProvider provider, ToolRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(request);

        var methods = Methods.GetOrAdd(provider.GetType(), static t =>
            ToolMethods.Discover(t).ToDictionary(
                x => x.Attribute.Name,
                x => new ToolMethod(x.Method, x.ParameterType),
                StringComparer.OrdinalIgnoreCase));

        if (!methods.TryGetValue(request.Name, out var tool))
            return new ToolResponse(false, $"Unknown tool '{request.Name}'.");

        object? argument = null;
        if (tool.ParameterType is not null)
        {
            var json = string.IsNullOrWhiteSpace(request.Request) ? "{}" : request.Request;
            try
            {
                argument = JsonSerializer.Deserialize(json, tool.ParameterType, ToolSchemaJson.ArgumentSerializerOptions);
            }
            catch (JsonException ex)
            {
                return new ToolResponse(false, $"Invalid arguments for tool '{request.Name}': {ex.Message}");
            }

            if (argument is null)
                return new ToolResponse(false, $"Arguments are required for tool '{request.Name}'.");
        }

        var args = tool.Method.GetParameters()
            .Select(p => p.ParameterType == typeof(CancellationToken) ? ct : argument)
            .ToArray();

        object? returned;
        try
        {
            returned = tool.Method.Invoke(provider, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }

        var value = await UnwrapAsync(returned).ConfigureAwait(false);
        return value switch
        {
            ToolResponse r => r,
            null => new ToolResponse(true, string.Empty),
            string s => new ToolResponse(true, s),
            _ => new ToolResponse(true, JsonSerializer.Serialize(value, ToolSchemaJson.ArgumentSerializerOptions))
        };
    }

    private static async Task<object?> UnwrapAsync(object? returned)
    {
        switch (returned)
        {
            case null:
                return null;
            case Task task:
                await task.ConfigureAwait(false);
                return GetTaskResult(task);
            case ValueTask valueTask:
                await valueTask.ConfigureAwait(false);
                return null;
        }

        var type = returned.GetType();
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>))
        {
            var task = (Task)type.GetMethod(nameof(ValueTask<int>.AsTask))!.Invoke(returned, null)!;
            await task.ConfigureAwait(false);
            return GetTaskResult(task);
        }

        return returned;
    }

    private static object? GetTaskResult(Task task)
    {
        var type = task.GetType();
        if (!type.IsGenericType) return null;
        var result = type.GetProperty(nameof(Task<int>.Result))!.GetValue(task);
        // Task<VoidTaskResult> is how the runtime represents a non-generic async Task.
        return result?.GetType().Name == "VoidTaskResult" ? null : result;
    }
}
