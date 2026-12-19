using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class WindowsNetworkConnectionReaderTests
{
    [Fact]
    public void ReadSnapshot_ReturnsSelectedWindowsSecurityEvidence()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var snapshot = new WindowsSecurityInventoryReader().ReadSnapshot();

        Assert.NotEmpty(snapshot.Posture);
        Assert.Contains(snapshot.Posture, item => item.Category == "Firewall");
        Assert.Contains(snapshot.Posture, item => item.Name == "Microsoft Defender antivirus");
        Assert.False(string.IsNullOrWhiteSpace(snapshot.ConnectionCollectionNote));
    }

    [Fact]
    public void ReadConnections_ReturnsOnlyEndpointAndProcessMetadata()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var observedAt = DateTimeOffset.UtcNow;
        var connections = new WindowsNetworkConnectionReader().ReadConnections(observedAt);

        Assert.All(connections, connection =>
        {
            Assert.Equal(observedAt, connection.ObservedAt);
            Assert.True(connection.ProcessId >= 0);
            Assert.False(string.IsNullOrWhiteSpace(connection.LocalEndpoint));
            Assert.False(string.IsNullOrWhiteSpace(connection.DirectionNote));
            Assert.Contains(connection.Protocol, new[] { ConnectionProtocol.Tcp, ConnectionProtocol.Udp });
            if (connection.Protocol == ConnectionProtocol.Udp)
            {
                Assert.Equal(ConnectionDirection.DirectionUnknown, connection.Direction);
                Assert.Contains("not provided", connection.RemoteEndpoint, StringComparison.OrdinalIgnoreCase);
            }
        });
    }
}
