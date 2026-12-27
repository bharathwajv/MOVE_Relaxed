namespace Module.AI.Core.Models;

/// <summary>
/// Common body for the example AI endpoints. Set <see cref="Provider"/> to <c>dummy</c>, <c>openai</c>,
/// <c>gemini</c> or <c>anthropic</c>. Omit it to use <c>AI:DefaultChatProvider</c>.
/// Each endpoint reads the fields it needs and ignores the rest.
/// </summary>
public sealed class AiRequest
{
    /// <summary>Provider id. <c>dummy</c> simulates every operation without an API key.</summary>
    public string? Provider { get; set; }

    public string? Prompt { get; set; }
    public string? Instructions { get; set; }
    public string? Model { get; set; }
    public float? Temperature { get; set; }
    public int? MaxOutputTokens { get; set; }

    /// <summary>Prior chat messages. Roles: <c>User</c>, <c>Assistant</c>, <c>Tool</c>.</summary>
    public List<AiHistoryMessage>? History { get; set; }

    /// <summary>Agent session. Send it back on the next call to continue the same history.</summary>
    public string? SessionId { get; set; }

    /// <summary>When true (the default for the agent endpoint), the demo Echo and GetTime tools are exposed.</summary>
    public bool? UseTools { get; set; }

    public int? MaxIterations { get; set; }

    /// <summary>Embedding inputs. When empty, <see cref="Prompt"/> is embedded on its own.</summary>
    public List<string>? Texts { get; set; }

    public int? Dimensions { get; set; }
    public string? TaskType { get; set; }

    /// <summary><c>TextToImage</c>, <c>ImageEdit</c>, <c>ImageToImage</c>, <c>TextToVideo</c> or <c>ImageToVideo</c>.</summary>
    public string? Operation { get; set; }

    public string? AspectRatio { get; set; }
    public string? Quality { get; set; }
    public string? NegativePrompt { get; set; }
    public int? Count { get; set; }
    public int? DurationSec { get; set; }
    public string? ReferenceImageBase64 { get; set; }
    public string? ReferenceMimeType { get; set; }
    public string? MaskImageBase64 { get; set; }

    /// <summary><c>TransparentIsEdit</c> (dummy and OpenAI) or <c>WhiteIsEdit</c> (Gemini Enterprise).</summary>
    public string? MaskFormat { get; set; }
}

public sealed class AiHistoryMessage
{
    public string Role { get; set; } = "User";
    public string Content { get; set; } = "";
}
