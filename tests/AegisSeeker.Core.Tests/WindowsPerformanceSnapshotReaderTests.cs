using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class WindowsPerformanceSnapshotReaderTests
{
    [Fact]
    public void ReadSnapshot_CollectsWindowsSystemMetricsAndCpuDelta()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var reader = new WindowsPerformanceSnapshotReader();

        var first = reader.ReadSnapshot();
        Thread.Sleep(250);
        var second = reader.ReadSnapshot();

        Assert.Null(first.CpuUsagePercent);
        Assert.InRange(second.CpuUsagePercent!.Value, 0d, 100d);
        Assert.True(second.MemoryTotalBytes > 0);
        Assert.InRange(second.MemoryUsedBytes, 0UL, second.MemoryTotalBytes);
        Assert.True(second.SystemDriveTotalBytes > 0);
        Assert.InRange(second.SystemDriveFreeBytes, 0UL, second.SystemDriveTotalBytes);
    }
}
