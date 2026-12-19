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
        ? BinarySizeFormatter.Format((ulong)Math.Max(0, bytes))
        : "Unavailable";

    public string IoLabel => ReadBytes is { } read && WrittenBytes is { } written
        ? $"{BinarySizeFormatter.Format(read)} read / {BinarySizeFormatter.Format(written)} written"
        : "Unavailable";
}
