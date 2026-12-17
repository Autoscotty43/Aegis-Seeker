namespace AegisSeeker.Core;

public sealed record ProcessPerformanceReading(
    int ProcessId,
    string ProcessName,
    double? CpuUsagePercent,
    long? WorkingSetBytes,
    ulong? ReadBytes,
    ulong? WrittenBytes,
    DateTimeOffset? StartedAt)
{
    public string CpuUsageLabel => CpuUsagePercent is { } value
        ? $"{value:F1}%"
        : "Collecting / unavailable";

    public string WorkingSetLabel => WorkingSetBytes is { } bytes
        ? FormatBytes((ulong)Math.Max(0, bytes))
        : "Unavailable";

    public string IoLabel => ReadBytes is { } read && WrittenBytes is { } written
        ? $"{FormatBytes(read)} read / {FormatBytes(written)} written"
        : "Unavailable";

    private static string FormatBytes(ulong bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:F1} {units[unit]}";
    }
}
