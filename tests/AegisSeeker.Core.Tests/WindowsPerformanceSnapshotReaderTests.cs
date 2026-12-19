using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class WindowsPerformanceSnapshotReaderTests
{
    [Fact]
    public void ProcessPerformanceReader_ReturnsPerProcessMemoryAndIoWhereWindowsAllows()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var currentProcess = System.Diagnostics.Process.GetCurrentProcess();
        var readings = new WindowsProcessPerformanceReader().ReadSnapshot();

        var current = Assert.Single(readings.Where(reading => reading.ProcessId == currentProcess.Id));
        Assert.Equal(currentProcess.ProcessName, current.ProcessName);
        Assert.True(current.WorkingSetBytes is > 0);
        Assert.NotNull(current.StartedAt);
    }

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
