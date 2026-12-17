using System.Globalization;
using Microsoft.Data.Sqlite;

namespace AegisSeeker.Core;

public sealed class StartupTimelineRepository
{
    private readonly string _connectionString;

    public StartupTimelineRepository(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        SqliteProviderInitializer.Initialize();
        var fullPath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString();
        Initialize();
    }

    public IReadOnlyList<TimelineEvent> GetRecentEvents(int limit = 100)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, ObservedAt, ChangeType, Name, Location, Details
            FROM TimelineEvents
            ORDER BY Id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);

        using var reader = command.ExecuteReader();
        var events = new List<TimelineEvent>();
        while (reader.Read())
        {
            events.Add(new TimelineEvent(
                reader.GetInt64(0),
                DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5)));
        }

        return events;
    }

    public int PruneEventsOlderThan(int retentionDays, DateTimeOffset? now = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(retentionDays);
        var cutoff = (now ?? DateTimeOffset.UtcNow).ToUniversalTime().AddDays(-retentionDays);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM TimelineEvents WHERE ObservedAt < $cutoff;";
        command.Parameters.AddWithValue("$cutoff", cutoff.ToString("O", CultureInfo.InvariantCulture));
        return command.ExecuteNonQuery();
    }

    public void ClearAllData()
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM TimelineEvents;
            DELETE FROM CurrentStartupItems;
            DELETE FROM AlertHistory;
            UPDATE CaptureMetadata SET HasBaseline = 0 WHERE Id = 1;
            """;
        command.ExecuteNonQuery();
        transaction.Commit();

        using var cleanup = connection.CreateCommand();
        cleanup.CommandText = """
            PRAGMA wal_checkpoint(TRUNCATE);
            VACUUM;
            """;
        cleanup.ExecuteNonQuery();
    }

    public IReadOnlyList<TimelineEvent> RecordCapture(
        IEnumerable<StartupItem> currentItems,
        DateTimeOffset? observedAt = null)
    {
        ArgumentNullException.ThrowIfNull(currentItems);
        var snapshot = currentItems.ToArray();
        var current = ToDictionary(snapshot);
        var timestamp = (observedAt ?? DateTimeOffset.UtcNow).ToUniversalTime();

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        var previous = ReadCurrentItems(connection, transaction);
        var hasBaseline = ReadHasBaseline(connection, transaction);
        var changes = hasBaseline
            ? StartupInventoryDiff.Compare(previous, snapshot)
            : Array.Empty<StartupChange>();

        var events = changes.Count == 0
            ? new List<TimelineEvent>
            {
                hasBaseline
                    ? new TimelineEvent(0, timestamp, "No changes", "Startup inventory", "Registry",
                        $"{snapshot.Length} startup entries checked; no changes detected.")
                    : new TimelineEvent(0, timestamp, "Baseline", "Startup inventory", "Registry",
                        $"Initial baseline recorded with {snapshot.Length} startup entries.")
            }
            : changes.Select(change => ToTimelineEvent(change, timestamp)).ToList();

        foreach (var timelineEvent in events)
        {
            InsertTimelineEvent(connection, transaction, timelineEvent);
        }

        using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM CurrentStartupItems;";
            delete.ExecuteNonQuery();
        }

        foreach (var item in current.Values)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO CurrentStartupItems (Location, Name, Command)
                VALUES ($location, $name, $command);
                """;
            insert.Parameters.AddWithValue("$location", item.Location);
            insert.Parameters.AddWithValue("$name", item.Name);
            insert.Parameters.AddWithValue("$command", item.Command);
            insert.ExecuteNonQuery();
        }

        using (var baseline = connection.CreateCommand())
        {
            baseline.Transaction = transaction;
            baseline.CommandText = "UPDATE CaptureMetadata SET HasBaseline = 1 WHERE Id = 1;";
            baseline.ExecuteNonQuery();
        }

        transaction.Commit();
        return events;
    }

    private void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode = WAL;
            CREATE TABLE IF NOT EXISTS CaptureMetadata (
                Id INTEGER PRIMARY KEY CHECK (Id = 1),
                HasBaseline INTEGER NOT NULL
            );
            INSERT OR IGNORE INTO CaptureMetadata (Id, HasBaseline) VALUES (1, 0);
            CREATE TABLE IF NOT EXISTS CurrentStartupItems (
                Location TEXT NOT NULL,
                Name TEXT NOT NULL,
                Command TEXT NOT NULL,
                PRIMARY KEY (Location, Name)
            );
            CREATE TABLE IF NOT EXISTS TimelineEvents (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ObservedAt TEXT NOT NULL,
                ChangeType TEXT NOT NULL,
                Name TEXT NOT NULL,
                Location TEXT NOT NULL,
                Details TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS AlertHistory (
                Fingerprint TEXT PRIMARY KEY,
                Title TEXT NOT NULL,
                Source TEXT NOT NULL,
                ObservedAt TEXT NOT NULL,
                Observation TEXT NOT NULL,
                WhatItMayMean TEXT NOT NULL,
                Limitations TEXT NOT NULL,
                SuggestedNextStep TEXT NOT NULL,
                OccurrenceCount INTEGER NOT NULL,
                IsDismissed INTEGER NOT NULL DEFAULT 0
            );
            """;
        command.ExecuteNonQuery();
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static Dictionary<string, StartupItem> ToDictionary(IEnumerable<StartupItem> items)
    {
        var dictionary = new Dictionary<string, StartupItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item);
            var identity = $"{item.Location}\0{item.Name}";
            if (!dictionary.TryAdd(identity, item))
            {
                throw new ArgumentException($"Duplicate startup entry: {item.Location} / {item.Name}", nameof(items));
            }
        }

        return dictionary;
    }

    private static IReadOnlyList<StartupItem> ReadCurrentItems(
        SqliteConnection connection,
        SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT Location, Name, Command
            FROM CurrentStartupItems
            ORDER BY Location, Name;
            """;
        using var reader = command.ExecuteReader();
        var items = new List<StartupItem>();
        while (reader.Read())
        {
            items.Add(new StartupItem(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }

        return items;
    }

    private static bool ReadHasBaseline(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT HasBaseline FROM CaptureMetadata WHERE Id = 1;";
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
    }

    private static TimelineEvent ToTimelineEvent(StartupChange change, DateTimeOffset timestamp)
    {
        var details = change.Kind switch
        {
            StartupChangeKind.Added => $"Added with command: {change.CurrentCommand}",
            StartupChangeKind.Removed => $"Removed; previous command: {change.PreviousCommand}",
            StartupChangeKind.Changed =>
                $"Command changed from \"{change.PreviousCommand}\" to \"{change.CurrentCommand}\".",
            _ => throw new ArgumentOutOfRangeException(nameof(change))
        };

        return new TimelineEvent(0, timestamp, change.Kind.ToString(), change.Item.Name, change.Item.Location, details);
    }

    private static void InsertTimelineEvent(
        SqliteConnection connection,
        SqliteTransaction transaction,
        TimelineEvent timelineEvent)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO TimelineEvents (ObservedAt, ChangeType, Name, Location, Details)
            VALUES ($observedAt, $changeType, $name, $location, $details);
            """;
        command.Parameters.AddWithValue("$observedAt", timelineEvent.ObservedAt.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$changeType", timelineEvent.ChangeType);
        command.Parameters.AddWithValue("$name", timelineEvent.Name);
        command.Parameters.AddWithValue("$location", timelineEvent.Location);
        command.Parameters.AddWithValue("$details", timelineEvent.Details);
        command.ExecuteNonQuery();
    }
}
