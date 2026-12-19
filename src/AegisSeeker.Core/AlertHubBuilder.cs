namespace AegisSeeker.Core;

public static class AlertHubBuilder
{
    public static IReadOnlyList<AegisAlert> Build(
        PerformanceSnapshot? performanceSnapshot,
        SecurityInventorySnapshot? securitySnapshot,
        bool includePerformance,
        bool includeSecurity)
    {
        var alerts = new List<AegisAlert>();

        if (includePerformance && performanceSnapshot is { } performance)
        {
            foreach (var finding in PerformanceAdvisor.Analyze(performance))
            {
                alerts.Add(new AegisAlert(
                    finding.Headline,
                    $"Performance - {finding.Metric}",
                    performance.CapturedAt,
                    finding.Observation,
                    GetPerformanceMeaning(finding.Metric),
                    "This is a brief system-wide snapshot, not a diagnosis or proof of the cause.",
                    finding.ManualGuidance));
            }
        }

        if (includeSecurity && securitySnapshot is { } security)
        {
            foreach (var item in security.Posture.Where(item =>
                         item.State is SecurityPostureState.Disabled or SecurityPostureState.Unknown))
            {
                var isUnknown = item.State == SecurityPostureState.Unknown;
                alerts.Add(new AegisAlert(
                    $"{item.Name}: { (isUnknown ? "status unavailable" : "reported disabled")}",
                    $"Security - {item.Category}",
                    security.CapturedAt,
                    item.Evidence,
                    isUnknown
                        ? "This check could not confirm the reported state."
                        : "Windows reported this setting as disabled; that may be intentional or another security product may be in use.",
                    item.Explanation,
                    isUnknown
                        ? "Review the relevant Windows Security page or security product. An unavailable status is not proof protection is off."
                        : "Review the relevant Windows Security page or security product to confirm this matches your setup. Aegis Seeker will not change it."));
            }
        }

        return alerts
            .OrderByDescending(alert => alert.ObservedAt)
            .ThenBy(alert => alert.Source, StringComparer.Ordinal)
            .ThenBy(alert => alert.Title, StringComparer.Ordinal)
            .ToArray();
    }

    private static string GetPerformanceMeaning(string metric) =>
        metric switch
        {
            "CPU" => "Busy processor time may contribute to stutters if it persists during gameplay.",
            "Memory" => "Apps may be competing for available physical memory.",
            "Storage" => "Low free space can limit room for updates and temporary files.",
            _ => "This reading may be worth checking if you notice a related slowdown."
        };
}
