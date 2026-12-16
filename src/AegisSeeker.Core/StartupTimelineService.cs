using System.Runtime.Versioning;

namespace AegisSeeker.Core;

[SupportedOSPlatform("windows")]
public sealed class StartupTimelineService(
    StartupRegistryReader registryReader,
    StartupTimelineRepository repository)
{
    public IReadOnlyList<TimelineEvent> CaptureStartupInventory()
    {
        var items = registryReader.ReadItems();
        return repository.RecordCapture(items);
    }

    public IReadOnlyList<TimelineEvent> GetRecentEvents(int limit = 100) =>
        repository.GetRecentEvents(limit);
}
