using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace AegisSeeker.Core;

[SupportedOSPlatform("windows")]
public sealed class WindowsPerformanceSnapshotReader : IPerformanceSnapshotReader
{
    private CpuTimes? _previousCpuTimes;

    public PerformanceSnapshot ReadSnapshot()
    {
        if (!GetSystemTimes(out var idleTime, out var kernelTime, out var userTime))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        var currentCpuTimes = new CpuTimes(idleTime.ToUInt64(), kernelTime.ToUInt64(), userTime.ToUInt64());
        var cpuUsagePercent = _previousCpuTimes is { } previous
            ? CalculateCpuUsage(previous, currentCpuTimes)
            : null;
        _previousCpuTimes = currentCpuTimes;

        var memoryStatus = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref memoryStatus))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        var availableMemoryBytes = Math.Min(memoryStatus.AvailablePhysicalBytes, memoryStatus.TotalPhysicalBytes);
        var driveRoot = Path.GetPathRoot(Environment.SystemDirectory)
            ?? throw new InvalidOperationException("The Windows system drive could not be determined.");
        var systemDrive = new DriveInfo(driveRoot);
        var totalDriveBytes = checked((ulong)systemDrive.TotalSize);
        var freeDriveBytes = checked((ulong)systemDrive.AvailableFreeSpace);

        return new PerformanceSnapshot(
            DateTimeOffset.UtcNow,
            cpuUsagePercent,
            memoryStatus.TotalPhysicalBytes - availableMemoryBytes,
            memoryStatus.TotalPhysicalBytes,
            driveRoot,
            freeDriveBytes,
            totalDriveBytes);
    }

    private static double? CalculateCpuUsage(CpuTimes previous, CpuTimes current)
    {
        if (current.Kernel < previous.Kernel ||
            current.User < previous.User ||
            current.Idle < previous.Idle)
        {
            return null;
        }

        var kernelDelta = current.Kernel - previous.Kernel;
        var userDelta = current.User - previous.User;
        var idleDelta = current.Idle - previous.Idle;
        var totalDelta = (double)kernelDelta + userDelta;

        if (totalDelta <= 0)
        {
            return null;
        }

        return Math.Clamp(100d * (totalDelta - Math.Min(idleDelta, totalDelta)) / totalDelta, 0, 100);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(
        out NativeFileTime idleTime,
        out NativeFileTime kernelTime,
        out NativeFileTime userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeFileTime
    {
        public uint LowDateTime;
        public uint HighDateTime;

        public readonly ulong ToUInt64() => ((ulong)HighDateTime << 32) | LowDateTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysicalBytes;
        public ulong AvailablePhysicalBytes;
        public ulong TotalPageFileBytes;
        public ulong AvailablePageFileBytes;
        public ulong TotalVirtualBytes;
        public ulong AvailableVirtualBytes;
        public ulong AvailableExtendedVirtualBytes;
    }

    private readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User);
}
