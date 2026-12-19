namespace AegisSeeker.Core;

public enum StartupChangeKind
{
    Added,
    Removed,
    Changed
}

public sealed record StartupChange(
    StartupChangeKind Kind,
    StartupItem Item,
    string? PreviousCommand,
    string? CurrentCommand);
