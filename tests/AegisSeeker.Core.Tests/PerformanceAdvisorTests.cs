using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class PerformanceAdvisorTests
{
    [Fact]
    public void Analyze_ReportsEachHighPressureIndicatorWithManualGuidance()
    {
        var snapshot = new PerformanceSnapshot(
            DateTimeOffset.UtcNow,
            90,
            900,
            1000,
            "C:\\",
            50,
            1000);

        var findings = PerformanceAdvisor.Analyze(snapshot);

        Assert.Collection(
            findings,
            finding =>
            {
                Assert.Equal("CPU", finding.Metric);
                Assert.Contains("Task Manager", finding.ManualGuidance);
            },
            finding =>
            {
                Assert.Equal("Memory", finding.Metric);
                Assert.Contains("Save your work", finding.ManualGuidance);
            },
            finding =>
            {
                Assert.Equal("Storage", finding.Metric);
                Assert.Contains("review", finding.ManualGuidance);
            });
    }

    [Fact]
    public void Analyze_DoesNotFlagMetricsBelowThresholdsOrUnavailableCpu()
    {
        var snapshot = new PerformanceSnapshot(
            DateTimeOffset.UtcNow,
            null,
            849,
            1000,
            "C:\\",
            101,
            1000);

        var findings = PerformanceAdvisor.Analyze(snapshot);

        Assert.Empty(findings);
    }

    [Fact]
    public void Analyze_FlagsMetricsAtTheirThresholds()
    {
        var snapshot = new PerformanceSnapshot(
            DateTimeOffset.UtcNow,
            85,
            850,
            1000,
            "C:\\",
            100,
            1000);

        var findings = PerformanceAdvisor.Analyze(snapshot);

        Assert.Equal(new[] { "CPU", "Memory", "Storage" }, findings.Select(finding => finding.Metric));
    }

    [Fact]
    public void Snapshot_ReturnsNoStoragePercentWhenCapacityIsUnavailable()
    {
        var snapshot = new PerformanceSnapshot(
            DateTimeOffset.UtcNow,
            null,
            0,
            0,
            "C:\\",
            0,
            0);

        Assert.Null(snapshot.SystemDriveFreePercent);
        Assert.Equal(0, snapshot.MemoryUsagePercent);
    }
}
