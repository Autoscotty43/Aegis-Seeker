using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class StartupTimelineRepositoryTests
{
    [Fact]
    public void RecordCapture_StoresBaselineThenObservedChanges()
    {
        var temporaryDirectory = CreateTemporaryDirectory();
        try
        {
            var repository = new StartupTimelineRepository(Path.Combine(temporaryDirectory, "inventory.db"));
            var observedAt = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
            var baselineItem = new StartupItem("HKCU\\Run", "Agent", "agent.exe");

            var baseline = repository.RecordCapture([baselineItem], observedAt);
            var unchanged = repository.RecordCapture([baselineItem], observedAt.AddMinutes(1));
            var updated = repository.RecordCapture(
                [baselineItem with { Command = "new-agent.exe" }],
                observedAt.AddMinutes(2));

            Assert.Equal("Baseline", baseline[0].ChangeType);
            Assert.Equal("No changes", unchanged[0].ChangeType);
            Assert.Equal("Changed", updated[0].ChangeType);

            var recentEvents = repository.GetRecentEvents();
            Assert.Equal(new[] { "Changed", "No changes", "Baseline" }, recentEvents.Select(item => item.ChangeType));
            Assert.All(recentEvents, item => Assert.Equal(TimeSpan.Zero, item.ObservedAt.Offset));
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Fact]
    public void RecordCapture_EmptyBaselineStillDetectsStartupEntriesAddedLater()
    {
        var temporaryDirectory = CreateTemporaryDirectory();
        try
        {
            var repository = new StartupTimelineRepository(Path.Combine(temporaryDirectory, "inventory.db"));
            repository.RecordCapture([]);

            var changes = repository.RecordCapture(
                [new StartupItem("HKCU\\Run", "Agent", "agent.exe")]);

            Assert.Single(changes);
            Assert.Equal("Added", changes[0].ChangeType);
            Assert.Equal("Agent", changes[0].Name);
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Fact]
    public void PruneEventsOlderThan_RemovesOnlyEventsBeforeTheRetentionCutoff()
    {
        var temporaryDirectory = CreateTemporaryDirectory();
        try
        {
            var repository = new StartupTimelineRepository(Path.Combine(temporaryDirectory, "inventory.db"));
            var now = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
            repository.RecordCapture([], now.AddDays(-8));
            repository.RecordCapture([], now.AddDays(-7));
            repository.RecordCapture([], now);

            var removedCount = repository.PruneEventsOlderThan(7, now);

            Assert.Equal(1, removedCount);
            Assert.Equal(2, repository.GetRecentEvents().Count);
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Fact]
    public void ClearAllData_RemovesSavedInventoryAndRestartsTheTimelineBaseline()
    {
        var temporaryDirectory = CreateTemporaryDirectory();
        try
        {
            var repository = new StartupTimelineRepository(Path.Combine(temporaryDirectory, "inventory.db"));
            var alerts = new AlertHistoryRepository(Path.Combine(temporaryDirectory, "inventory.db"));
            repository.RecordCapture([new StartupItem("HKCU\\Run", "Agent", "agent.exe")]);
            alerts.RecordObservations(
            [
                new AegisAlert(
                    "High CPU use",
                    "Performance - CPU",
                    DateTimeOffset.UtcNow,
                    "The CPU reading was high.",
                    "May contribute to a slowdown.",
                    "Brief readings are not diagnostic.",
                    "Check again if it continues.")
            ]);

            repository.ClearAllData();

            Assert.Empty(repository.GetRecentEvents());
            Assert.Empty(alerts.GetHistory(includeDismissed: true));
            var firstCaptureAfterClear = repository.RecordCapture([]);
            Assert.Equal("Baseline", Assert.Single(firstCaptureAfterClear).ChangeType);
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"aegis-seeker-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
