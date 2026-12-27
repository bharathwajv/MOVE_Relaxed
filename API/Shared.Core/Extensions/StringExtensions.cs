using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Shared.Core.Extensions;

/// <summary>
/// A collection of common extension methods for System.String.
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// Serializes the string to a JSON value using the default .NET JsonSerializer.
    /// </summary>
    public static string ToJson<T>(this T value)
    {
        return JsonSerializer.Serialize(value);
    }

    /// <summary>
    /// Deserializes the JSON string to a .NET type T.
    /// </summary>
    public static T FromJson<T>(this string json)
    {
        return JsonSerializer.Deserialize<T>(json)!;
    }

    /// <summary>
    /// Returns true if the string is null or empty.
    /// </summary>
    public static bool IsNullOrEmpty(this string? value)
    {
        return string.IsNullOrEmpty(value);
    }

    /// <summary>
    /// Returns true if the string is null, empty, or consists only of white-space characters.
    /// </summary>
    public static bool IsNullOrWhiteSpace(this string? value)
    {
        return string.IsNullOrWhiteSpace(value);
    }

    /// <summary>
    /// Truncates the string to the specified maximum length, adding an optional suffix if truncated.
    /// </summary>
    public static string Truncate(this string? value, int maxLength, string? suffix = null)
    {
        if (string.IsNullOrEmpty(value) || maxLength < 0)
            return string.Empty;

        if (value.Length <= maxLength)
            return value;

        var truncated = value.Substring(0, maxLength);
        return suffix is null ? truncated : truncated + suffix;
    }

    /// <summary>
    /// Reverses the characters in the string.
    /// </summary>
    public static string Reverse(this string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var chars = value.ToCharArray();
        Array.Reverse(chars);
        return new string(chars);
    }

    /// <summary>
    /// Converts a snake_case or kebab-case string to PascalCase.
    /// </summary>
    public static string ToPascalCase(this string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var parts = Regex.Split(value, "[_-]");
        var result = parts
            .Where(p => p.Length > 0)
            .Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1).ToLowerInvariant());

        return string.Concat(result);
    }

    /// <summary>
    /// Converts a snake_case or kebab-case string to camelCase.
    /// </summary>
    public static string ToCamelCase(this string? value)
    {
        var pascal = value.ToPascalCase();
        if (string.IsNullOrEmpty(pascal))
            return string.Empty;

        return char.ToLowerInvariant(pascal[0]) + pascal.Substring(1);
    }

    /// <summary>
    /// Encodes the string to a Base64 representation.
    /// </summary>
    public static string ToBase64(this string? value)
    {
        if (value is null)
            return string.Empty;

        var bytes = Encoding.UTF8.GetBytes(value);
        return Convert.ToBase64String(bytes);
    }

    /// <summary>
    /// Decodes a Base64-encoded string.
    /// </summary>
    public static string FromBase64(this string? base64)
    {
        if (string.IsNullOrEmpty(base64))
            return string.Empty;

        var bytes = Convert.FromBase64String(base64);
        return Encoding.UTF8.GetString(bytes);
    }
}