using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class SecurityCheckupAdvisorTests
{
    [Fact]
    public void CreateSecureBootCheck_MapsUnavailableStateToUnknown()
    {
        var check = SecurityCheckupAdvisor.CreateSecureBootCheck(null);

        Assert.Equal(SecurityPostureState.Unknown, check.State);
        Assert.Contains("Secure Boot", check.Name);
        Assert.Contains("UEFI", check.Source);
    }

    [Fact]
    public void CreateTpmCheck_RequiresEnabledAndActivatedStatus()
    {
        var enabled = SecurityCheckupAdvisor.CreateTpmCheck(true, true, "2.0");
        var inactive = SecurityCheckupAdvisor.CreateTpmCheck(true, false, "2.0");
        var unavailable = SecurityCheckupAdvisor.CreateTpmCheck(null, true, null);

        Assert.Equal(SecurityPostureState.Enabled, enabled.State);
        Assert.Equal(SecurityPostureState.Disabled, inactive.State);
        Assert.Equal(SecurityPostureState.Unknown, unavailable.State);
        Assert.Contains("2.0", enabled.Evidence);
    }

    [Fact]
    public void CreateBitLockerCheck_ReportsPartialCoverageAndUnknownVolumes()
    {
        var mixed = SecurityCheckupAdvisor.CreateBitLockerCheck([("C:", 1), ("D:", 0)]);
        var unknown = SecurityCheckupAdvisor.CreateBitLockerCheck([("C:", 2)]);
        var unavailable = SecurityCheckupAdvisor.CreateBitLockerCheck([]);

        Assert.Equal(SecurityPostureState.Disabled, mixed.State);
        Assert.Contains("C:", mixed.Evidence);
        Assert.Contains("D:", mixed.Evidence);
        Assert.Equal(SecurityPostureState.Unknown, unknown.State);
        Assert.Equal(SecurityPostureState.Unknown, unavailable.State);
    }

    [Fact]
    public void ReadBitLockerOrUnknown_MapsUnsupportedWmiOperationsToUnknown()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var check = WindowsAdditionalSecurityChecksReader.ReadBitLockerOrUnknown(
            () => throw new InvalidOperationException("The WMI method is unsupported."));

        Assert.Equal(SecurityPostureState.Unknown, check.State);
        Assert.Contains("could not read BitLocker", check.Evidence);
        Assert.Contains("volume-encryption provider", check.Source);
    }

    [Fact]
    public void CreateUpdateHistoryCheck_ExplainsHistoryIsNotAnUpToDateCheck()
    {
        var check = SecurityCheckupAdvisor.CreateUpdateHistoryCheck(
            DateTimeOffset.UtcNow,
            "Cumulative update",
            2);

        Assert.Equal(SecurityPostureState.Informational, check.State);
        Assert.Contains("succeeded", check.Evidence);
        Assert.Contains("does not check for pending updates", check.Explanation);
    }
}
