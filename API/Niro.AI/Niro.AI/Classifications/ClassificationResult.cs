namespace Niro.AI.Classifications;

public abstract record ClassificationAnswer
{
    public required string Id { get; init; }
}

/// <summary>Yes-probability. Near 1 is a strong yes, near 0 is a strong no, near 0.5 is uncertain.</summary>
public sealed record NoulAnswer : ClassificationAnswer
{
    public required double Probability { get; init; }
}

/// <summary>The winning label, the API's confidence, and the probability of each option.</summary>
public sealed record ChoiceAnswer : ClassificationAnswer
{
    public required string Label { get; init; }
    public required double Confidence { get; init; }
    public IReadOnlyDictionary<string, double> Probabilities { get; init; } = new Dictionary<string, double>();
}

/// <summary>
/// Probability-weighted position on the rubric (<see cref="Score"/>), plus confidence,
/// the level descriptions (<see cref="Legend"/>, keyed by level index), and per-level probabilities.
/// </summary>
public sealed record ScoreAnswer : ClassificationAnswer
{
    public required double Score { get; init; }
    public required double Confidence { get; init; }
    public IReadOnlyDictionary<string, string> Legend { get; init; } = new Dictionary<string, string>();
    public IReadOnlyDictionary<string, double> Probabilities { get; init; } = new Dictionary<string, double>();
}

public sealed record ClassificationResult
{
    public required string ProviderId { get; init; }
    public string? Model { get; init; }
    public IReadOnlyDictionary<string, ClassificationAnswer> Answers { get; init; } =
        new Dictionary<string, ClassificationAnswer>();

    public int InputTokens { get; init; }
    public int OutputTokens { get; init; }
    public int TotalTokens => InputTokens + OutputTokens;

    /// <summary>Provider request id when the API sent one (Jev: <c>x-typesafe-request-id</c>).</summary>
    public string? RequestId { get; init; }

    public bool Contains(string id) => Answers.ContainsKey(id);

    public bool TryGet(string id, out ClassificationAnswer? answer) => Answers.TryGetValue(id, out answer);

    public NoulAnswer Noul(string id) => Get<NoulAnswer>(id);

    public ChoiceAnswer Choice(string id) => Get<ChoiceAnswer>(id);

    public ScoreAnswer Score(string id) => Get<ScoreAnswer>(id);

    public T Get<T>(string id) where T : ClassificationAnswer
    {
        if (!Answers.TryGetValue(id, out var answer))
            throw new KeyNotFoundException($"No classification answer for '{id}'.");
        if (answer is not T typed)
            throw new InvalidOperationException($"Answer '{id}' is {answer.GetType().Name}, not {typeof(T).Name}.");
        return typed;
    }
}
