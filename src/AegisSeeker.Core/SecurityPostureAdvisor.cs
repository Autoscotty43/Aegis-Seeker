namespace AegisSeeker.Core;

public static class SecurityPostureAdvisor
{
    public static IReadOnlyList<SecurityPostureItem> CreateChecks(
        bool? defenderAntivirusEnabled,
        bool? defenderRealTimeProtectionEnabled,
        IReadOnlyList<(string Profile, bool? Enabled)> firewallProfiles,
        int? registeredAntivirusProductCount)
    {
        ArgumentNullException.ThrowIfNull(firewallProfiles);

        var checks = new List<SecurityPostureItem>
        {
            CreateBooleanCheck(
                "Antivirus",
                "Microsoft Defender antivirus",
                defenderAntivirusEnabled,
                "Whether Windows reports Microsoft Defender antivirus as enabled. This does not confirm that all threats are detected or blocked.",
                "Microsoft Defender status"),
            CreateBooleanCheck(
                "Real-time protection",
                "Microsoft Defender real-time protection",
                defenderRealTimeProtectionEnabled,
                "Whether Windows reports Defender real-time protection as enabled at the time of this check.",
                "Microsoft Defender status")
        };

        if (registeredAntivirusProductCount is { } productCount)
        {
            checks.Add(new SecurityPostureItem(
                "Antivirus",
                "Antivirus registrations",
                SecurityPostureState.Informational,
                $"{productCount} product registration(s) reported by Windows Security Center.",
                "Registration is inventory information, not proof that a product is current, active, or providing protection.")
            {
                Source = "Windows Security Center"
            });
        }
        else
        {
            checks.Add(UnknownCheck(
                "Antivirus",
                "Antivirus registrations",
                "Windows Security Center registration information could not be read.",
                "Windows Security Center"));
        }

        if (firewallProfiles.Count == 0)
        {
            checks.Add(UnknownCheck(
                "Firewall",
                "Windows firewall profiles",
                "No firewall profile data was returned. This does not establish whether another firewall is active."));
        }
        else
        {
            foreach (var (profile, enabled) in firewallProfiles)
            {
                checks.Add(CreateBooleanCheck(
                    "Firewall",
                    $"{profile} profile",
                    enabled,
                    "This is the Windows Firewall profile setting reported by Windows. Third-party firewall status is not assessed.",
                    "Windows Firewall profile status"));
            }
        }

        return checks;
    }

    public static ConnectionDirection ClassifyDirection(TcpConnectionState state) =>
        state switch
        {
            TcpConnectionState.Listen => ConnectionDirection.Listening,
            TcpConnectionState.SynSent => ConnectionDirection.OutgoingAttempt,
            TcpConnectionState.SynReceived => ConnectionDirection.IncomingAttempt,
            TcpConnectionState.Established => ConnectionDirection.EstablishedDirectionUnknown,
            _ => ConnectionDirection.DirectionUnknown
        };

    public static string DescribeDirection(ConnectionDirection direction) =>
        direction switch
        {
            ConnectionDirection.Listening => "Listening endpoint; this does not show that a remote device connected.",
            ConnectionDirection.IncomingAttempt => "Windows reported an incoming TCP connection attempt at capture time.",
            ConnectionDirection.OutgoingAttempt => "Windows reported an outgoing TCP connection attempt at capture time.",
            ConnectionDirection.EstablishedDirectionUnknown => "Connection was established; direction cannot be inferred reliably from this snapshot.",
            _ => "Direction is not available from this connection-table snapshot."
        };

    internal static SecurityPostureItem CreateBooleanCheck(
        string category,
        string name,
        bool? value,
        string explanation,
        string source = "Windows-reported status") =>
        value switch
        {
            true => new SecurityPostureItem(
                category,
                name,
                SecurityPostureState.Enabled,
                "Windows reported enabled at capture time.",
                explanation)
            {
                Source = source
            },
            false => new SecurityPostureItem(
                category,
                name,
                SecurityPostureState.Disabled,
                "Windows reported disabled at capture time.",
                explanation)
            {
                Source = source
            },
            null => UnknownCheck(category, name, $"Windows did not provide a readable status for {name.ToLowerInvariant()}.", source)
        };

    internal static SecurityPostureItem UnknownCheck(string category, string name, string evidence, string source = "Windows-reported status") =>
        new(
            category,
            name,
            SecurityPostureState.Unknown,
            evidence,
            "Status unavailable is not the same as protection being disabled.")
        {
            Source = source
        };
}
