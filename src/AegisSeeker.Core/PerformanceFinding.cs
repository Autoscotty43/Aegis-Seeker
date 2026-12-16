namespace AegisSeeker.Core;

public sealed record PerformanceFinding(
    string Metric,
    string Headline,
    string Observation,
    string ManualGuidance);
