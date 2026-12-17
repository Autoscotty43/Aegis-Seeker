using System.Globalization;
using Microsoft.Data.Sqlite;

namespace AegisSeeker.Core;

public sealed class AlertHistoryRepository
{
    private readonly string _connectionString;

    public AlertHistoryRepository(string databasePath)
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

    public void RecordObservations(IEnumerable<AegisAlert> alerts)
    {
        ArgumentNullException.ThrowIfNull(alerts);
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var alert in alerts)
        {
            ArgumentNullException.ThrowIfNull(alert);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO AlertHistory (
                    Fingerprint, Title, Source, ObservedAt, Observation,
                    WhatItMayMean, Limitations, SuggestedNextStep, OccurrenceCount)
                VALUES (
                    $fingerprint, $title, $source, $observedAt, $observation,
                    $meaning, $limitations, $nextStep, 1)
                ON CONFLICT(Fingerprint) DO UPDATE SET
                    Title = excluded.Title,
                    Source = excluded.Source,
                    ObservedAt = excluded.ObservedAt,
                    Observation = excluded.Observation,
                    WhatItMayMean = excluded.WhatItMayMean,
                    Limitations = excluded.Limitations,
                    SuggestedNextStep = excluded.SuggestedNextStep,
                    OccurrenceCount = AlertHistory.OccurrenceCount +
                        CASE WHEN AlertHistory.ObservedAt <> excluded.ObservedAt THEN 1 ELSE 0 END;
                """;
            command.Parameters.AddWithValue("$fingerprint", alert.Fingerprint);
            command.Parameters.AddWithValue("$title", alert.Title);
            command.Parameters.AddWithValue("$source", alert.Source);
            command.Parameters.AddWithValue("$observedAt", alert.ObservedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$observation", alert.Observation);
            command.Parameters.AddWithValue("$meaning", alert.WhatItMayMean);
            command.Parameters.AddWithValue("$limitations", alert.Limitations);
            command.Parameters.AddWithValue("$nextStep", alert.SuggestedNextStep);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyList<AegisAlert> GetHistory(bool includeDismissed = false, int limit = 100)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Title, Source, ObservedAt, Observation, WhatItMayMean,
                   Limitations, SuggestedNextStep, OccurrenceCount, IsDismissed
            FROM AlertHistory
            WHERE $includeDismissed = 1 OR IsDismissed = 0
            ORDER BY ObservedAt DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$includeDismissed", includeDismissed ? 1 : 0);
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var history = new List<AegisAlert>();
        while (reader.Read())
        {
            history.Add(new AegisAlert(
                reader.GetString(0),
                reader.GetString(1),
                DateTimeOffset.Parse(reader.GetString(2), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6))
            {
                OccurrenceCount = reader.GetInt32(7),
                IsDismissed = reader.GetBoolean(8)
            });
        }

        return history;
    }

    public void SetDismissed(string fingerprint, bool dismissed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE AlertHistory SET IsDismissed = $dismissed WHERE Fingerprint = $fingerprint;";
        command.Parameters.AddWithValue("$dismissed", dismissed ? 1 : 0);
        command.Parameters.AddWithValue("$fingerprint", fingerprint);
        command.ExecuteNonQuery();
    }

    public int PruneOlderThan(int retentionDays, DateTimeOffset? now = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(retentionDays);
        var cutoff = (now ?? DateTimeOffset.UtcNow).ToUniversalTime().AddDays(-retentionDays);
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM AlertHistory WHERE ObservedAt < $cutoff;";
        command.Parameters.AddWithValue("$cutoff", cutoff.ToString("O", CultureInfo.InvariantCulture));
        return command.ExecuteNonQuery();
    }

    private void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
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
}
