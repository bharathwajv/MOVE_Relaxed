using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Module.AI.Core.Models;

public sealed class AiProvidersResponse
{
    public string? DefaultProvider { get; set; }
    public List<string> ChatProviders { get; set; } = [];
    public List<AiGenerationProviderInfo> GenerationProviders { get; set; } = [];
}

public sealed class AiGenerationProviderInfo
{
    public string ProviderId { get; set; } = "";
    public List<string> Modalities { get; set; } = [];
    public List<string> Operations { get; set; } = [];
}

public sealed class AiChatResponse
{
    public string ProviderId { get; set; } = "";
    public string? Model { get; set; }
    public string Text { get; set; } = "";
    public string? FinishReason { get; set; }
    public int InputTokens { get; set; }
    public int CachedInputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens { get; set; }
}

/// <summary>One server-sent event from <c>POST /api/ai/chat/stream</c>.</summary>
public sealed class AiStreamEvent
{
    public string? Delta { get; set; }
    public bool Done { get; set; }

    /// <summary>Full reply, set on the last event together with token counts.</summary>
    public string? Text { get; set; }

    public string? ProviderId { get; set; }
    public string? Model { get; set; }
    public string? FinishReason { get; set; }
    public int? InputTokens { get; set; }
    public int? OutputTokens { get; set; }
    public int? TotalTokens { get; set; }
}

public sealed class AiJsonResponse
{
    public string ProviderId { get; set; } = "";
    public string? Model { get; set; }
    public SampleClassification? Value { get; set; }
}

/// <summary>Fixed schema used by <c>POST /api/ai/chat/json</c> so structured output can be tried without sending a schema.</summary>
public sealed class SampleClassification
{
    [Required]
    [Description("Short label for the prompt, for example refund, question or other.")]
    public string Category { get; set; } = "";

    [Required]
    [Description("Confidence from 0 to 1.")]
    public double Confidence { get; set; }

    [Description("One sentence summary of the prompt.")]
    public string Summary { get; set; } = "";
}

public sealed class AiAgentResponse
{
    public string SessionId { get; set; } = "";
    public string ProviderId { get; set; } = "";
    public string Result { get; set; } = "";
    public List<string> ToolCalls { get; set; } = [];
    public int Iterations { get; set; }
    public bool MaxIterationsReached { get; set; }
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens { get; set; }

    /// <summary>Neutral conversation JSON. The same document is stored under <see cref="SessionId"/>.</summary>
    public string History { get; set; } = "";
}

public sealed class AiEmbeddingResponse
{
    public string ProviderId { get; set; } = "";
    public int Dimensions { get; set; }
    public List<float[]> Vectors { get; set; } = [];
}

public sealed class AiGenerationResponse
{
    public string JobId { get; set; } = "";
    public string ProviderId { get; set; } = "";
    public string Status { get; set; } = "";
    public string? ProviderJobId { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public bool? ErrorRetryable { get; set; }
    public List<AiAsset> Outputs { get; set; } = [];
}

public sealed class AiAsset
{
    public string MimeType { get; set; } = "";
    public string? Uri { get; set; }
    public string? AssetId { get; set; }
    public int? ByteLength { get; set; }

    /// <summary>Present when the provider returned bytes and they are small enough to inline.</summary>
    public string? Base64 { get; set; }
}
