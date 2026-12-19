using System.Security.Cryptography;
using System.Text;

namespace AegisSeeker.Core;

public sealed record AegisAlert(
    string Title,
    string Source,
    DateTimeOffset ObservedAt,
    string Observation,
    string WhatItMayMean,
    string Limitations,
    string SuggestedNextStep)
{
    public int OccurrenceCount { get; init; } = 1;

    public bool IsDismissed { get; init; }

    public string DismissActionLabel => IsDismissed ? "Restore" : "Dismiss";

    public string HistorySummary => OccurrenceCount > 1
        ? $"Observed {OccurrenceCount} times"
        : "One observation";

    public string Fingerprint
    {
        get
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{Source}\0{Title}"));
            return Convert.ToHexString(bytes);
        }
    }
}
