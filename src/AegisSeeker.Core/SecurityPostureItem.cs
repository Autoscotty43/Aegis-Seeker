namespace AegisSeeker.Core;

public enum SecurityPostureState
{
    Enabled,
    Disabled,
    Informational,
    Unknown
}

public sealed record SecurityPostureItem(
    string Category,
    string Name,
    SecurityPostureState State,
    string Evidence,
    string Explanation)
{
    public string Source { get; init; } = "Windows";
}
