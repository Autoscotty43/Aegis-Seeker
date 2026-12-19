using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class StartupInventoryDiffTests
{
    [Fact]
    public void Compare_ReportsAddedRemovedAndChangedEntries()
    {
        StartupItem[] previous =
        [
            new StartupItem("HKCU\\Run", "Existing", "old.exe"),
            new StartupItem("HKLM\\Run", "Removed", "gone.exe")
        ];
        StartupItem[] current =
        [
            new StartupItem("HKCU\\Run", "Existing", "new.exe"),
            new StartupItem("HKCU\\RunOnce", "Added", "new-entry.exe")
        ];

        var changes = StartupInventoryDiff.Compare(previous, current);

        Assert.Collection(
            changes,
            change =>
            {
                Assert.Equal(StartupChangeKind.Changed, change.Kind);
                Assert.Equal("Existing", change.Item.Name);
                Assert.Equal("old.exe", change.PreviousCommand);
                Assert.Equal("new.exe", change.CurrentCommand);
            },
            change =>
            {
                Assert.Equal(StartupChangeKind.Added, change.Kind);
                Assert.Equal("Added", change.Item.Name);
            },
            change =>
            {
                Assert.Equal(StartupChangeKind.Removed, change.Kind);
                Assert.Equal("Removed", change.Item.Name);
            });
    }

    [Fact]
    public void Compare_IsCaseInsensitiveForEntryIdentityAndReportsNoChangeForSameCommand()
    {
        var previous = new[] { new StartupItem("HKCU\\Run", "Agent", "agent.exe") };
        var current = new[] { new StartupItem("hkcu\\run", "agent", "agent.exe") };

        var changes = StartupInventoryDiff.Compare(previous, current);

        Assert.Empty(changes);
    }
}
