namespace AegisSeeker.Core;

public static class ProcessCpuUsageCalculator
{
    public static double? CalculatePercent(
        TimeSpan previousCpuTime,
        TimeSpan currentCpuTime,
        TimeSpan elapsed,
        int logicalProcessorCount)
    {
        if (previousCpuTime < TimeSpan.Zero ||
            currentCpuTime < previousCpuTime ||
            elapsed <= TimeSpan.Zero ||
            logicalProcessorCount <= 0)
        {
            return null;
        }

        var cpuSeconds = (currentCpuTime - previousCpuTime).TotalSeconds;
        return Math.Clamp(100d * cpuSeconds / (elapsed.TotalSeconds * logicalProcessorCount), 0, 100);
    }
}
