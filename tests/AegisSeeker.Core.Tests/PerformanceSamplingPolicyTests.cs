using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class PerformanceSamplingPolicyTests
{
    [Theory]
    [InlineData(2, 2)]
    [InlineData(10, 10)]
    public void GetRefreshIntervalSeconds_UsesUserCadenceOutsideGameMode(int configured, int expected)
    {
        var settings = new AegisSeekerSettings
        {
            PerformanceRefreshIntervalSeconds = configured
        };

        Assert.Equal(expected, PerformanceSamplingPolicy.GetRefreshIntervalSeconds(settings));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(30)]
    public void GetRefreshIntervalSeconds_ThrottlesOnlyAppSamplingDuringGameMode(int configured)
    {
        var settings = new AegisSeekerSettings
        {
            PerformanceRefreshIntervalSeconds = configured,
            GameModeEnabled = true
        };

        Assert.Equal(30, PerformanceSamplingPolicy.GetRefreshIntervalSeconds(settings));
    }
}
