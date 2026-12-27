namespace Niro.AI.Tests.Integration;

/// <summary>A <see cref="FactAttribute"/> that is skipped unless environment variable <c>variable</c> is set.</summary>
public sealed class EnvironmentFactAttribute : FactAttribute
{
    public EnvironmentFactAttribute(string variable)
    {
        Variable = variable;
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable)))
            Skip = $"Set {variable} to run this live integration test.";
    }

    public string Variable { get; }
}
