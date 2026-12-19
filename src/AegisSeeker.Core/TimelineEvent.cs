namespace AegisSeeker.Core;

public sealed record TimelineEvent(
    long Id,
    DateTimeOffset ObservedAt,
    string ChangeType,
    string Name,
    string Location,
    string Details);
