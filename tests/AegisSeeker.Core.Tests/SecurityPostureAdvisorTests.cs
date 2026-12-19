using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class SecurityPostureAdvisorTests
{
    [Fact]
    public void CreateChecks_ReportsEvidenceAndLimitationsForProtectionSettings()
    {
        var checks = SecurityPostureAdvisor.CreateChecks(
            true,
            false,
            [("Domain", true), ("Private", null)],
            2);

        Assert.Equal(SecurityPostureState.Enabled, checks[0].State);
        Assert.Equal(SecurityPostureState.Disabled, checks[1].State);
        Assert.Contains("at capture time", checks[1].Evidence);
        Assert.Equal(SecurityPostureState.Informational, checks[2].State);
        Assert.Contains("not proof", checks[2].Explanation);
        Assert.Equal(SecurityPostureState.Enabled, checks[3].State);
        Assert.Equal(SecurityPostureState.Unknown, checks[4].State);
        Assert.Contains("not the same", checks[4].Explanation);
    }

    [Fact]
    public void CreateChecks_RepresentsUnavailableDataAsUnknownRatherThanDisabled()
    {
        var checks = SecurityPostureAdvisor.CreateChecks(
            null,
            null,
            Array.Empty<(string Profile, bool? Enabled)>(),
            null);

        Assert.All(checks, check =>
            Assert.Contains(
                new[] { SecurityPostureState.Unknown, SecurityPostureState.Informational },
                state => state == check.State));
        Assert.Equal(4, checks.Count);
    }

    [Theory]
    [InlineData(TcpConnectionState.Listen, ConnectionDirection.Listening)]
    [InlineData(TcpConnectionState.SynSent, ConnectionDirection.OutgoingAttempt)]
    [InlineData(TcpConnectionState.SynReceived, ConnectionDirection.IncomingAttempt)]
    [InlineData(TcpConnectionState.Established, ConnectionDirection.EstablishedDirectionUnknown)]
    [InlineData(TcpConnectionState.TimeWait, ConnectionDirection.DirectionUnknown)]
    public void ClassifyDirection_PreservesAmbiguousStatesAsUnknown(
        TcpConnectionState state,
        ConnectionDirection expected)
    {
        var direction = SecurityPostureAdvisor.ClassifyDirection(state);

        Assert.Equal(expected, direction);
        if (state == TcpConnectionState.Established)
        {
            Assert.Contains("cannot be inferred", SecurityPostureAdvisor.DescribeDirection(direction));
        }
    }

    [Fact]
    public void LocalAssistantContext_IncludesSecurityStatusAndConnectionMetadataWithoutTrafficContents()
    {
        var security = new SecurityInventorySnapshot(
            DateTimeOffset.UtcNow,
            [
                new SecurityPostureItem(
                    "Firewall",
                    "Private profile",
                    SecurityPostureState.Enabled,
                    "Windows reported enabled at capture time.",
                    "Partial setting evidence.")
            ],
            [
                new ProcessConnection(
                    DateTimeOffset.UtcNow,
                    "GameClient",
                    1234,
                    ConnectionProtocol.Tcp,
                    ConnectionDirection.EstablishedDirectionUnknown,
                    "192.168.1.2:40000",
                    "192.168.1.3:443",
                    "Established",
                    "Direction cannot be inferred.")
            ],
            "Point-in-time endpoint metadata only.");

        var message = LocalAssistantContext.BuildUserMessage(
            "Why is a connection listed?",
            null,
            Array.Empty<TimelineEvent>(),
            security);

        Assert.Contains("Private profile", message);
        Assert.Contains("192.168.1.3:443", message);
        Assert.Contains("EstablishedDirectionUnknown", message);
        Assert.Contains("Point-in-time endpoint metadata only", message);
        Assert.DoesNotContain("payload", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProcessConnection_UsesPlainLanguageLabelsForAmbiguousConnectionStates()
    {
        var connection = new ProcessConnection(
            DateTimeOffset.UtcNow,
            "GameClient",
            1234,
            ConnectionProtocol.Tcp,
            ConnectionDirection.EstablishedDirectionUnknown,
            "192.168.1.2:40000",
            "192.168.1.3:443",
            nameof(TcpConnectionState.Established),
            "Direction cannot be inferred.");

        Assert.Equal("Established (direction unknown)", connection.DirectionLabel);
        Assert.Equal("Established", connection.StateLabel);
    }
}
