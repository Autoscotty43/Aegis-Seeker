namespace AegisSeeker.Core;

public static class PerformanceAdvisor
{
    private const double ElevatedUsagePercent = 85;
    private const double LowDriveSpacePercent = 10;

    public static IReadOnlyList<PerformanceFinding> Analyze(PerformanceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var findings = new List<PerformanceFinding>();
        if (snapshot.CpuUsagePercent is >= ElevatedUsagePercent)
        {
            findings.Add(new PerformanceFinding(
                "CPU",
                "Processor use is elevated",
                $"CPU use is {snapshot.CpuUsagePercent.Value:F0}%. If this continues while gaming, it may contribute to stutters.",
                "Open Task Manager > Processes and sort by CPU. Close only apps you recognize and are not using."));
        }

        if (snapshot.MemoryUsagePercent >= ElevatedUsagePercent)
        {
            findings.Add(new PerformanceFinding(
                "Memory",
                "Memory use is elevated",
                $"Memory use is {snapshot.MemoryUsagePercent:F0}%. Apps may be competing for available RAM.",
                "In Task Manager > Processes, sort by Memory. Save your work, then close only apps you recognize and do not need."));
        }

        if (snapshot.SystemDriveFreePercent is <= LowDriveSpacePercent)
        {
            var freePercent = snapshot.SystemDriveFreePercent!.Value;
            findings.Add(new PerformanceFinding(
                "Storage",
                "System drive space is low",
                $"{snapshot.SystemDrive} has {freePercent:F0}% free. Low free space can limit room for updates and temporary files.",
                "Open Settings > System > Storage to review what is using space. Check items carefully before deleting anything."));
        }

        return findings;
    }
}
