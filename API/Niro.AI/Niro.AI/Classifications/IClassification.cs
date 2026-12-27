using System.Text.Json.Nodes;

namespace Niro.AI.Classifications;

/// <summary>
/// One classification call: several questions about the same state, answered independently.
/// Registered as a keyed service under its <see cref="ProviderId"/>.
/// </summary>
public interface IClassification
{
    string ProviderId { get; }

    Task<ClassificationResult> ClassifyAsync(ClassificationRequest request, CancellationToken ct = default);
}

/// <summary>
/// Normalized classification request. Every question sees <see cref="State"/> and is answered under its own id.
/// </summary>
public sealed record ClassificationRequest
{
    /// <summary>Text, object, or array to evaluate. The value itself must not be null.</summary>
    public required JsonNode State { get; init; }

    /// <summary>At least one question. Ids are unique and are not sent to the model.</summary>
    public required IReadOnlyList<ClassificationQuestion> Questions { get; init; }

    /// <summary>Overrides the provider's configured model.</summary>
    public string? Model { get; init; }

    public static ClassificationRequest ForText(string state, params ClassificationQuestion[] questions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
        return new ClassificationRequest
        {
            State = JsonValue.Create(state)!,
            Questions = questions
        };
    }
}
