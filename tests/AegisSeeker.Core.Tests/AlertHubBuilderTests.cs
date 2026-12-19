using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class AlertHubBuilderTests
{
    [Fact]
    public void Build_IncludesPerformanceObservationsWithEvidenceAndLimits()
    {
        var capturedAt = DateTimeOffset.UtcNow;
        var performance = new PerformanceSnapshot(capturedAt, 91, 1, 2, "C:", 1, 100);

        var alerts = AlertHubBuilder.Build(performance, null, includePerformance: true, includeSecurity: false);

        Assert.Contains(alerts, alert =>
            alert.Source == "Performance - CPU" &&
            alert.ObservedAt == capturedAt &&
            alert.Observation.Contains("91%", StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(alert.WhatItMayMean) &&
            !string.IsNullOrWhiteSpace(alert.Limitations) &&
            !string.IsNullOrWhiteSpace(alert.SuggestedNextStep));
    }

    [Fact]
    public void Build_ReportsDisabledAndUnknownSecurityStatesWithoutTreatingUnknownAsDisabled()
    {
        var capturedAt = DateTimeOffset.UtcNow;
        var security = new SecurityInventorySnapshot(
            capturedAt,
            [
                new SecurityPostureItem("Firewall", "Private profile", SecurityPostureState.Disabled,
                    "Windows reported disabled.", "Profile setting only."),
                new SecurityPostureItem("Antivirus", "Real-time protection", SecurityPostureState.Unknown,
                    "Windows did not return a status.", "Unavailable does not mean disabled.")
            ],
            [],
            "Metadata only.");

        var alerts = AlertHubBuilder.Build(null, security, includePerformance: false, includeSecurity: true);

        Assert.Equal(2, alerts.Count);
        Assert.Contains(alerts, alert => alert.Title.Contains("reported disabled", StringComparison.Ordinal));
        Assert.Contains(alerts, alert =>
            alert.Title.Contains("status unavailable", StringComparison.Ordinal) &&
            alert.SuggestedNextStep.Contains("not proof protection is off", StringComparison.Ordinal));
    }

    [Fact]
    public void Build_RespectsDisabledAlertCategories()
    {
        var security = new SecurityInventorySnapshot(
            DateTimeOffset.UtcNow,
            [new SecurityPostureItem("Firewall", "Public profile", SecurityPostureState.Disabled, "Disabled.", "Setting only.")],
            [],
            "Metadata only.");

        var alerts = AlertHubBuilder.Build(
            new PerformanceSnapshot(DateTimeOffset.UtcNow, 99, 1, 2, "C:", 1, 100),
            security,
            includePerformance: false,
            includeSecurity: false);

        Assert.Empty(alerts);
    }
}
