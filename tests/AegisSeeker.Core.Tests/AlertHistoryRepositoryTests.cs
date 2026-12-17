using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class AlertHistoryRepositoryTests
{
    [Fact]
    public void RecordObservations_TracksDistinctSnapshotsAndPreservesDismissal()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var repository = new AlertHistoryRepository(Path.Combine(directory, "inventory.db"));
            var alert = CreateAlert(DateTimeOffset.UtcNow);
            repository.RecordObservations([alert]);
            repository.RecordObservations([alert]);
            repository.RecordObservations([alert with { ObservedAt = alert.ObservedAt.AddSeconds(5) }]);

            var active = Assert.Single(repository.GetHistory());
            Assert.Equal(2, active.OccurrenceCount);
            Assert.Equal(alert.ObservedAt.AddSeconds(5), active.ObservedAt);

            repository.SetDismissed(active.Fingerprint, true);

            Assert.Empty(repository.GetHistory());
            var dismissed = Assert.Single(repository.GetHistory(includeDismissed: true));
            Assert.True(dismissed.IsDismissed);
            Assert.Equal("Restore", dismissed.DismissActionLabel);

            repository.SetDismissed(dismissed.Fingerprint, false);

            var restored = Assert.Single(repository.GetHistory());
            Assert.False(restored.IsDismissed);
            Assert.Equal(2, restored.OccurrenceCount);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void PruneOlderThan_RemovesOldAlertHistory()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var repository = new AlertHistoryRepository(Path.Combine(directory, "inventory.db"));
            var now = DateTimeOffset.UtcNow;
            repository.RecordObservations([CreateAlert(now.AddDays(-20))]);
            repository.RecordObservations([CreateAlert(now, "Low disk space")]);

            Assert.Equal(1, repository.PruneOlderThan(10, now));
            Assert.Single(repository.GetHistory(includeDismissed: true));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static AegisAlert CreateAlert(DateTimeOffset observedAt, string title = "High CPU use") =>
        new(
            title,
            "Performance - CPU",
            observedAt,
            "The CPU reading was high.",
            "This may matter during gameplay.",
            "A brief reading is not a diagnosis.",
            "Check again if the slowdown continues.");

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"aegis-seeker-alerts-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
