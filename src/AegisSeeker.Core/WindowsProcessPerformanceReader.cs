using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace AegisSeeker.Core;

[SupportedOSPlatform("windows")]
public sealed class WindowsProcessPerformanceReader
{
    private readonly Dictionary<int, PriorCpuSample> _previousCpuSamples = [];

    public IReadOnlyList<ProcessPerformanceReading> ReadSnapshot()
    {
        var capturedAt = DateTimeOffset.UtcNow;
        var currentCpuSamples = new Dictionary<int, PriorCpuSample>();
        var readings = new List<ProcessPerformanceReading>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                var name = ReadName(process);
                var startedAt = ReadStartTime(process);
                var cpuTime = ReadCpuTime(process);
                var cpuPercent = CalculateCpuPercent(process.Id, startedAt, cpuTime, capturedAt);
                if (cpuTime is { } currentCpu)
                {
                    currentCpuSamples[process.Id] = new PriorCpuSample(
                        startedAt,
                        currentCpu,
                        capturedAt);
                }

                var io = ReadIoCounters(process);
                readings.Add(new ProcessPerformanceReading(
                    process.Id,
                    name,
                    cpuPercent,
                    ReadWorkingSet(process),
                    io?.ReadTransferCount,
                    io?.WriteTransferCount,
                    startedAt));
            }
        }

        _previousCpuSamples.Clear();
        foreach (var (processId, sample) in currentCpuSamples)
        {
            _previousCpuSamples.Add(processId, sample);
        }

        return readings
            .OrderByDescending(reading => reading.CpuUsagePercent ?? -1)
            .ThenBy(reading => reading.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private double? CalculateCpuPercent(
        int processId,
        DateTimeOffset? startedAt,
        TimeSpan? currentCpu,
        DateTimeOffset capturedAt)
    {
        if (startedAt is null ||
            currentCpu is null ||
            !_previousCpuSamples.TryGetValue(processId, out var previous) ||
            previous.StartedAt != startedAt)
        {
            return null;
        }

        return ProcessCpuUsageCalculator.CalculatePercent(
            previous.CpuTime,
            currentCpu.Value,
            capturedAt - previous.CapturedAt,
            Environment.ProcessorCount);
    }

    private static string ReadName(Process process)
    {
        try
        {
            return process.ProcessName;
        }
        catch (ArgumentException)
        {
            return "Process no longer available";
        }
        catch (InvalidOperationException)
        {
            return "Process no longer available";
        }
        catch (Win32Exception)
        {
            return "Process name unavailable";
        }
    }

    private static DateTimeOffset? ReadStartTime(Process process)
    {
        try
        {
            return new DateTimeOffset(process.StartTime);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static TimeSpan? ReadCpuTime(Process process)
    {
        try
        {
            return process.TotalProcessorTime;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static long? ReadWorkingSet(Process process)
    {
        try
        {
            return process.WorkingSet64;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static IoCounters? ReadIoCounters(Process process)
    {
        try
        {
            return GetProcessIoCounters(process.Handle, out var counters) ? counters : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessIoCounters(IntPtr processHandle, out IoCounters ioCounters);

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    private sealed record PriorCpuSample(
        DateTimeOffset? StartedAt,
        TimeSpan CpuTime,
        DateTimeOffset CapturedAt);
}
