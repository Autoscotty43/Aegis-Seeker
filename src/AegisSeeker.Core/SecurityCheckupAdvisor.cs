namespace AegisSeeker.Core;

public static class SecurityCheckupAdvisor
{
    public static SecurityPostureItem CreateSecureBootCheck(bool? enabled) =>
        SecurityPostureAdvisor.CreateBooleanCheck(
            "Boot security",
            "Secure Boot",
            enabled,
            "This reflects the Secure Boot state reported by Windows. It does not confirm that every boot component is trusted.",
            "UEFI Secure Boot state");

    public static SecurityPostureItem CreateTpmCheck(bool? enabled, bool? activated, string? specificationVersion)
    {
        var state = enabled is null || activated is null
            ? (bool?)null
            : enabled.Value && activated.Value;
        var evidence = state switch
        {
            true => $"Windows reports an enabled and activated TPM (specification {specificationVersion ?? "not reported"}).",
            false => $"Windows reports the TPM is not both enabled and activated (specification {specificationVersion ?? "not reported"}).",
            _ => "Windows could not provide the TPM enabled and activated state."
        };
        return state switch
        {
            true => new SecurityPostureItem(
                "Hardware security",
                "TPM",
                SecurityPostureState.Enabled,
                evidence,
                "A TPM can support Windows security features. Its presence alone does not show that those features are configured or working.")
            {
                Source = "Windows TPM WMI provider"
            },
            false => new SecurityPostureItem(
                "Hardware security",
                "TPM",
                SecurityPostureState.Disabled,
                evidence,
                "Some Windows security features may depend on a TPM. This check does not show whether your PC uses other protections.")
            {
                Source = "Windows TPM WMI provider"
            },
            _ => SecurityPostureAdvisor.UnknownCheck(
                "Hardware security",
                "TPM",
                evidence,
                "Windows TPM WMI provider")
        };
    }

    public static SecurityPostureItem CreateBitLockerCheck(
        IReadOnlyList<(string? Drive, int? ProtectionStatus)> volumes)
    {
        ArgumentNullException.ThrowIfNull(volumes);
        if (volumes.Count == 0 || volumes.Any(volume => volume.ProtectionStatus is null or < 0 or > 2))
        {
            return SecurityPostureAdvisor.UnknownCheck(
                "Drive encryption",
                "BitLocker protection",
                "Windows did not return protection status for every checked volume.",
                "Windows volume-encryption provider");
        }

        var protectedVolumes = volumes.Count(volume => volume.ProtectionStatus == 1);
        var unprotectedVolumes = volumes.Count(volume => volume.ProtectionStatus == 0);
        var state = unprotectedVolumes > 0
            ? SecurityPostureState.Disabled
            : protectedVolumes == volumes.Count
                ? SecurityPostureState.Enabled
                : SecurityPostureState.Unknown;
        var driveSummary = string.Join(
            ", ",
            volumes.Select(volume =>
                $"{volume.Drive ?? "Unidentified volume"}: {volume.ProtectionStatus switch
                {
                    1 => "protection on",
                    0 => "protection off",
                    _ => "status unknown"
                }}"));
        var evidence = $"{protectedVolumes} of {volumes.Count} volume(s) report protection on. {driveSummary}";
        var explanation =
            "This is the protection state reported by Windows for the volumes returned to this app. It does not verify recovery-key availability or the encryption of every device.";

        return state switch
        {
            SecurityPostureState.Enabled => new SecurityPostureItem(
                "Drive encryption", "BitLocker protection", state, evidence, explanation)
            {
                Source = "Windows volume-encryption provider"
            },
            SecurityPostureState.Disabled => new SecurityPostureItem(
                "Drive encryption", "BitLocker protection", state, evidence, explanation)
            {
                Source = "Windows volume-encryption provider"
            },
            _ => SecurityPostureAdvisor.UnknownCheck(
                "Drive encryption", "BitLocker protection", evidence, "Windows volume-encryption provider")
        };
    }

    public static SecurityPostureItem CreateUpdateHistoryCheck(
        DateTimeOffset? installedAt,
        string? title,
        int? resultCode)
    {
        if (installedAt is null || string.IsNullOrWhiteSpace(title))
        {
            return SecurityPostureAdvisor.UnknownCheck(
                "Windows updates",
                "Recent update history",
                "Windows Update did not return a recent history entry.",
                "Local Windows Update history");
        }

        var result = resultCode switch
        {
            2 => "succeeded",
            3 => "succeeded with errors",
            4 => "failed",
            5 => "was cancelled",
            _ => "reported an unknown result"
        };
        return new SecurityPostureItem(
            "Windows updates",
            "Most recent update",
            SecurityPostureState.Informational,
            $"{title} — {result} on {installedAt.Value.ToLocalTime():g}.",
            "This shows the newest entry in local Windows Update history. It does not check for pending updates or prove the PC is fully up to date.")
        {
            Source = "Local Windows Update history"
        };
    }
}
