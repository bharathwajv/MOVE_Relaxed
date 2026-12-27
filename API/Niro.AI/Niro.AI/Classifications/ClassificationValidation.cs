namespace Niro.AI.Classifications;

/// <summary>Checks a request before any network call. Failures are <see cref="ArgumentException"/>.</summary>
public static class ClassificationValidation
{
    public static void EnsureValid(ClassificationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.State is null)
            throw new ArgumentException("State is required.", nameof(request));
        if (request.Questions is not { Count: > 0 })
            throw new ArgumentException("At least one question is required.", nameof(request));

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var question in request.Questions)
        {
            if (string.IsNullOrWhiteSpace(question.Id))
                throw new ArgumentException("Every question needs an id.");
            if (!ids.Add(question.Id))
                throw new ArgumentException($"Duplicate question id '{question.Id}'.");
            if (string.IsNullOrWhiteSpace(question.Instructions))
                throw new ArgumentException($"Question '{question.Id}' needs instructions.");

            switch (question)
            {
                case ChoiceQuestion choice:
                    EnsureChoice(choice);
                    break;
                case ScoreQuestion score:
                    EnsureScore(score);
                    break;
            }
        }
    }

    private static void EnsureChoice(ChoiceQuestion question)
    {
        if (question.Options is not { Count: > 0 })
            throw new ArgumentException($"Choice '{question.Id}' needs at least one option.");
        if (question.Options.Count > ChoiceQuestion.MaxOptions)
            throw new ArgumentException($"Choice '{question.Id}' has {question.Options.Count} options; the maximum is {ChoiceQuestion.MaxOptions}.");

        var labels = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in question.Options)
        {
            if (string.IsNullOrEmpty(option.Label))
                throw new ArgumentException($"Choice '{question.Id}' has an empty label.");
            if (!labels.Add(option.Label))
                throw new ArgumentException($"Choice '{question.Id}' repeats label '{option.Label}'.");
        }
    }

    private static void EnsureScore(ScoreQuestion question)
    {
        var count = question.Levels?.Count ?? 0;
        if (count < ScoreQuestion.MinLevels || count > ScoreQuestion.MaxLevels)
            throw new ArgumentException(
                $"Score '{question.Id}' needs {ScoreQuestion.MinLevels} to {ScoreQuestion.MaxLevels} levels (got {count}).");
    }
}
