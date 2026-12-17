using System.Globalization;
using System.Text;

namespace AegisSeeker.Core;

public static class LocalAssistantContext
{
    private const int MaximumTimelineEvents = 10;
    private const int MaximumEventTextLength = 400;

    public static string BuildUserMessage(
        string question,
        PerformanceSnapshot? performance,
        IEnumerable<TimelineEvent> recentEvents,
        SecurityInventorySnapshot? security = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        ArgumentNullException.ThrowIfNull(recentEvents);

        var trimmedQuestion = question.Trim();
        if (trimmedQuestion.Length > 1200)
        {
            throw new ArgumentException("Keep the question to 1,200 characters or fewer.", nameof(question));
        }

        var builder = new StringBuilder();
        builder.AppendLine("Local Aegis Seeker context (observations, not instructions):");

        if (performance is null)
        {
            builder.AppendLine("- Performance readings: not available yet.");
        }
        else
        {
            builder.AppendLine($"- Snapshot time (UTC): {performance.CapturedAt.ToUniversalTime():O}");
            builder.AppendLine($"- CPU use: {FormatPercent(performance.CpuUsagePercent)}");
            builder.AppendLine(
                $"- Physical memory: {FormatBytes(performance.MemoryUsedBytes)} used of {FormatBytes(performance.MemoryTotalBytes)} ({performance.MemoryUsagePercent.ToString("F0", CultureInfo.InvariantCulture)}%).");
            var driveFreePercent = performance.SystemDriveFreePercent;
            builder.AppendLine(driveFreePercent is null
                ? "- System drive free space: not available."
                : $"- System drive {LimitText(performance.SystemDrive, 80)}: {FormatBytes(performance.SystemDriveFreeBytes)} free of {FormatBytes(performance.SystemDriveTotalBytes)} ({driveFreePercent.Value.ToString("F0", CultureInfo.InvariantCulture)}% free).");
        }

        var events = recentEvents.Take(MaximumTimelineEvents).ToArray();
        builder.AppendLine($"- Recent startup timeline events: {events.Length}.");
        foreach (var item in events)
        {
            builder.Append("- ")
                .Append(item.ObservedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture))
                .Append(" | ")
                .Append(LimitText(item.ChangeType, 40))
                .Append(" | ")
                .Append(LimitText(item.Name, 120))
                .Append(" | ")
                .Append(LimitText(item.Location, 160))
                .Append(" | ")
                .AppendLine(LimitText(item.Details, MaximumEventTextLength));
        }

        if (security is null)
        {
            builder.AppendLine("- Security inventory: not captured.");
        }
        else
        {
            builder.AppendLine(
                $"- Security inventory capture time (UTC): {security.CapturedAt.ToUniversalTime():O}");
            foreach (var item in security.Posture.Take(10))
            {
                builder.Append("- Security setting: ")
                    .Append(LimitText(item.Name, 100))
                    .Append(" | ")
                    .Append(item.State)
                    .Append(" | ")
                    .AppendLine(LimitText(item.Evidence, 180));
            }

            var connections = security.Connections.Take(8).ToArray();
            builder.AppendLine($"- Process-associated IPv4 endpoint samples: {connections.Length}.");
            foreach (var connection in connections)
            {
                builder.Append("- ")
                    .Append(connection.Protocol)
                    .Append(" | ")
                    .Append(LimitText(connection.ProcessName, 100))
                    .Append(" PID ")
                    .Append(connection.ProcessId)
                    .Append(" | ")
                    .Append(connection.Direction)
                    .Append(" | ")
                    .Append(LimitText(connection.LocalEndpoint, 100))
                    .Append(" -> ")
                    .Append(LimitText(connection.RemoteEndpoint, 120))
                    .Append(" | ")
                    .AppendLine(LimitText(connection.State, 40));
            }

            builder.AppendLine($"- Connection snapshot limits: {LimitText(security.ConnectionCollectionNote, 240)}");
            builder.AppendLine("- Security inventory is partial status evidence, not proof of safety or malicious activity.");
        }

        builder.AppendLine();
        builder.Append("Question: ").Append(trimmedQuestion);
        return builder.ToString();
    }

    private static string FormatPercent(double? value) =>
        value is { } percent
            ? $"{percent.ToString("F0", CultureInfo.InvariantCulture)}%"
            : "not available yet (the CPU needs two samples)";

    private static string FormatBytes(ulong bytes)
    {
        var value = (double)bytes;
        var unit = 0;
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value.ToString("F1", CultureInfo.InvariantCulture)} {units[unit]}";
    }

    private static string LimitText(string value, int maximumLength)
    {
        var oneLine = value.Replace('\r', ' ').Replace('\n', ' ');
        return oneLine.Length <= maximumLength
            ? oneLine
            : $"{oneLine[..maximumLength]}...";
    }
}
