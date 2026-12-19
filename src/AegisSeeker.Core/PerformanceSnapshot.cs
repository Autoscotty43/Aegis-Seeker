namespace AegisSeeker.Core;

public sealed record PerformanceSnapshot(
    DateTimeOffset CapturedAt,
    double? CpuUsagePercent,
    ulong MemoryUsedBytes,
    ulong MemoryTotalBytes,
    string SystemDrive,
    ulong SystemDriveFreeBytes,
    ulong SystemDriveTotalBytes)
{
    public double MemoryUsagePercent =>
        MemoryTotalBytes == 0 ? 0 : Math.Clamp(100d * MemoryUsedBytes / MemoryTotalBytes, 0, 100);

    public double? SystemDriveFreePercent =>
        SystemDriveTotalBytes == 0
            ? null
            : Math.Clamp(100d * SystemDriveFreeBytes / SystemDriveTotalBytes, 0, 100);
}
