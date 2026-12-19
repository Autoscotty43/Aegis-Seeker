using System.Text.RegularExpressions;

namespace AegisSeeker.Core;

public sealed record AegisSeekerSettings
{
    private static readonly HashSet<int> SupportedRefreshIntervals = [2, 5, 10, 30];
    private static readonly HashSet<int> SupportedRetentionPeriods = [7, 30, 90, 365];
    private static readonly Regex LocalModelNamePattern = new(
        "^[A-Za-z0-9][A-Za-z0-9._:/-]{0,127}$",
        RegexOptions.CultureInvariant);

    public int PerformanceRefreshIntervalSeconds { get; init; } = 2;

    public int TimelineRetentionDays { get; init; } = 90;

    public bool ShowInAppPerformanceAlerts { get; init; } = true;

    public bool ShowInAppSecurityAlerts { get; init; } = true;

    public bool PauseMonitoringWhenMinimized { get; init; } = true;

    public bool GameModeEnabled { get; init; }

    public bool LaunchOnStartup { get; init; }

    public bool MinimizeToTray { get; init; }

    public string Theme { get; init; } = "Dark";

    public bool LocalAssistantEnabled { get; init; } = true;

    public string LocalAssistantModel { get; init; } = "llama3.2";

    public void Validate()
    {
        if (Theme is not ("Dark" or "Light"))
        {
            throw new ArgumentException("Choose the Dark or Light theme.", nameof(Theme));
        }

        if (!SupportedRefreshIntervals.Contains(PerformanceRefreshIntervalSeconds))
        {
            throw new ArgumentOutOfRangeException(
                nameof(PerformanceRefreshIntervalSeconds),
                "Choose a performance refresh interval of 2, 5, 10, or 30 seconds.");
        }

        if (!SupportedRetentionPeriods.Contains(TimelineRetentionDays))
        {
            throw new ArgumentOutOfRangeException(
                nameof(TimelineRetentionDays),
                "Choose a timeline retention period of 7, 30, 90, or 365 days.");
        }

        if (string.IsNullOrWhiteSpace(LocalAssistantModel) ||
            !LocalModelNamePattern.IsMatch(LocalAssistantModel))
        {
            throw new ArgumentException(
                "Enter a local model name using letters, numbers, dots, underscores, colons, slashes, or hyphens.",
                nameof(LocalAssistantModel));
        }
    }
}
