namespace AegisSeeker.Core;

public static class PerformanceSamplingPolicy
{
    public static int GetRefreshIntervalSeconds(AegisSeekerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.GameModeEnabled
            ? Math.Max(30, settings.PerformanceRefreshIntervalSeconds)
            : settings.PerformanceRefreshIntervalSeconds;
    }
}
