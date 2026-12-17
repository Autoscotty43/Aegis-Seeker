using System.Management;
using System.Runtime.Versioning;

namespace AegisSeeker.Core;

[SupportedOSPlatform("windows")]
public sealed class WindowsSecurityInventoryReader
{
    public SecurityInventorySnapshot ReadSnapshot()
    {
        var capturedAt = DateTimeOffset.UtcNow;
        var (defenderAntivirusEnabled, defenderRealtimeEnabled) = ReadDefenderStatus();
        var firewallProfiles = ReadFirewallProfiles();
        var registeredAntivirusCount = ReadRegisteredAntivirusCount();
        IReadOnlyList<ProcessConnection> connections;
        string connectionCollectionNote;
        try
        {
            connections = new WindowsNetworkConnectionReader().ReadConnections(capturedAt);
            connectionCollectionNote =
                "IPv4 TCP and UDP endpoint snapshot from Windows. UDP has no remote endpoint here; established TCP direction can be unknown. Connections can change between captures.";
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            connections = Array.Empty<ProcessConnection>();
            connectionCollectionNote = $"The Windows connection table could not be read: {exception.Message}";
        }
        catch (InvalidOperationException exception)
        {
            connections = Array.Empty<ProcessConnection>();
            connectionCollectionNote = $"The Windows connection snapshot was incomplete: {exception.Message}";
        }

        var posture = SecurityPostureAdvisor.CreateChecks(
            defenderAntivirusEnabled,
            defenderRealtimeEnabled,
            firewallProfiles,
            registeredAntivirusCount)
            .Concat(new WindowsAdditionalSecurityChecksReader().ReadChecks())
            .ToArray();
        return new SecurityInventorySnapshot(
            capturedAt,
            posture,
            connections,
            connectionCollectionNote);
    }

    private static (bool? AntivirusEnabled, bool? RealTimeEnabled) ReadDefenderStatus()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"\\.\root\Microsoft\Windows\Defender",
                "SELECT AntivirusEnabled, RealTimeProtectionEnabled FROM MSFT_MpComputerStatus");
            using var results = searcher.Get();
            using var status = results.Cast<ManagementObject>().FirstOrDefault();
            if (status is null)
            {
                return (null, null);
            }

            return (ReadBoolean(status, "AntivirusEnabled"), ReadBoolean(status, "RealTimeProtectionEnabled"));
        }
        catch (ManagementException)
        {
            return (null, null);
        }
        catch (UnauthorizedAccessException)
        {
            return (null, null);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            return (null, null);
        }
    }

    private static IReadOnlyList<(string Profile, bool? Enabled)> ReadFirewallProfiles()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"\\.\root\StandardCimv2",
                "SELECT Name, Enabled FROM MSFT_NetFirewallProfile");
            using var results = searcher.Get();
            return results.Cast<ManagementObject>()
                .Select(profile =>
                {
                    using (profile)
                    {
                        var name = profile["Name"]?.ToString() ?? "Unidentified";
                        return (name, ReadBoolean(profile, "Enabled"));
                    }
                })
                .ToArray();
        }
        catch (ManagementException)
        {
            return Array.Empty<(string Profile, bool? Enabled)>();
        }
        catch (UnauthorizedAccessException)
        {
            return Array.Empty<(string Profile, bool? Enabled)>();
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            return Array.Empty<(string Profile, bool? Enabled)>();
        }
    }

    private static int? ReadRegisteredAntivirusCount()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"\\.\root\SecurityCenter2",
                "SELECT displayName FROM AntiVirusProduct");
            using var results = searcher.Get();
            return results.Count;
        }
        catch (ManagementException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    private static bool? ReadBoolean(ManagementBaseObject source, string propertyName)
    {
        var value = source[propertyName];
        return value is null ? null : Convert.ToBoolean(value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
