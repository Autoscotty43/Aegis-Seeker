namespace AegisSeeker.Core;

public static class StartupInventoryDiff
{
    public static IReadOnlyList<StartupChange> Compare(
        IEnumerable<StartupItem> previousItems,
        IEnumerable<StartupItem> currentItems)
    {
        ArgumentNullException.ThrowIfNull(previousItems);
        ArgumentNullException.ThrowIfNull(currentItems);

        var previous = ToDictionary(previousItems);
        var current = ToDictionary(currentItems);
        var identities = previous.Keys
            .Union(current.Keys, StringComparer.OrdinalIgnoreCase)
            .OrderBy(identity => identity, StringComparer.OrdinalIgnoreCase);
        var changes = new List<StartupChange>();

        foreach (var identity in identities)
        {
            var wasPresent = previous.TryGetValue(identity, out var oldItem);
            var isPresent = current.TryGetValue(identity, out var newItem);

            if (!wasPresent && newItem is not null)
            {
                changes.Add(new StartupChange(StartupChangeKind.Added, newItem, null, newItem.Command));
            }
            else if (!isPresent && oldItem is not null)
            {
                changes.Add(new StartupChange(StartupChangeKind.Removed, oldItem, oldItem.Command, null));
            }
            else if (oldItem is not null && newItem is not null &&
                     !string.Equals(oldItem.Command, newItem.Command, StringComparison.Ordinal))
            {
                changes.Add(new StartupChange(StartupChangeKind.Changed, newItem, oldItem.Command, newItem.Command));
            }
        }

        return changes;
    }

    private static Dictionary<string, StartupItem> ToDictionary(IEnumerable<StartupItem> items)
    {
        var result = new Dictionary<string, StartupItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item);
            var identity = $"{item.Location}\0{item.Name}";
            if (!result.TryAdd(identity, item))
            {
                throw new ArgumentException($"Duplicate startup entry: {item.Location} / {item.Name}", nameof(items));
            }
        }

        return result;
    }
}
