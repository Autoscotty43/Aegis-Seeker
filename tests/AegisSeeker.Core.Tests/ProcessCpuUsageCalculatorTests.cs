using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class ProcessCpuUsageCalculatorTests
{
    [Fact]
    public void CalculatePercent_NormalizesProcessCpuToLogicalProcessors()
    {
        var usage = ProcessCpuUsageCalculator.CalculatePercent(
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(3),
            TimeSpan.FromSeconds(1),
            logicalProcessorCount: 4);

        Assert.Equal(50d, usage);
    }

    [Theory]
    [InlineData(-1, 1, 1, 4)]
    [InlineData(2, 1, 1, 4)]
    [InlineData(0, 1, 0, 4)]
    [InlineData(0, 1, 1, 0)]
    public void CalculatePercent_ReturnsUnknownForInvalidOrReversedSamples(
        double previousSeconds,
        double currentSeconds,
        double elapsedSeconds,
        int processors)
    {
        var usage = ProcessCpuUsageCalculator.CalculatePercent(
            TimeSpan.FromSeconds(previousSeconds),
            TimeSpan.FromSeconds(currentSeconds),
            TimeSpan.FromSeconds(elapsedSeconds),
            processors);

        Assert.Null(usage);
    }

    [Fact]
    public void CalculatePercent_ClampsAProcessThatExceedsItsObservedWallInterval()
    {
        var usage = ProcessCpuUsageCalculator.CalculatePercent(
            TimeSpan.Zero,
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(1),
            logicalProcessorCount: 1);

        Assert.Equal(100d, usage);
    }
}
