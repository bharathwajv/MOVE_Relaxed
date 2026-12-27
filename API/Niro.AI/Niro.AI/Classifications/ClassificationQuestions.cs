namespace Niro.AI.Classifications;

/// <summary>One judgment about the request state. The <see cref="Id"/> is a local key; it is not part of inference.</summary>
public abstract record ClassificationQuestion
{
    public required string Id { get; init; }

    /// <summary>The question itself. Write it in full even when the id looks obvious.</summary>
    public required string Instructions { get; init; }
}

/// <summary>
/// Yes/no judgment. The answer is the probability that the answer is yes, from 0 to 1.
/// There is no confidence: the probability is the signal.
/// </summary>
public sealed record NoulQuestion : ClassificationQuestion
{
    /// <summary>What counts as yes. Omitted from the request when null.</summary>
    public string? Yes { get; init; }

    /// <summary>What counts as no. Omitted from the request when null.</summary>
    public string? No { get; init; }
}

/// <summary>One option of a <see cref="ChoiceQuestion"/>. <see cref="Description"/> may be null when the label is enough.</summary>
public sealed record ChoiceOption(string Label, string? Description = null);

/// <summary>Pick one label from an unordered set. Labels are echoed back byte-for-byte.</summary>
public sealed record ChoiceQuestion : ClassificationQuestion
{
    public const int MaxOptions = 255;

    public required IReadOnlyList<ChoiceOption> Options { get; init; }

    public static ChoiceQuestion FromLabels(string id, string instructions, params string[] labels) =>
        new()
        {
            Id = id,
            Instructions = instructions,
            Options = labels.Select(label => new ChoiceOption(label)).ToArray()
        };
}

/// <summary>
/// A position on an ordered rubric. Levels are numbered from zero, low end first.
/// The answer can land between levels.
/// </summary>
public sealed record ScoreQuestion : ClassificationQuestion
{
    public const int MinLevels = 2;
    public const int MaxLevels = 10;

    public required IReadOnlyList<string> Levels { get; init; }
}
