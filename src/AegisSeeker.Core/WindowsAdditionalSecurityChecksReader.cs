using System.Management;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace AegisSeeker.Core;

[SupportedOSPlatform("windows")]
public sealed class WindowsAdditionalSecurityChecksReader
{
    public IReadOnlyList<SecurityPostureItem> ReadChecks()
    {
        return
        [
            SecurityCheckupAdvisor.CreateSecureBootCheck(ReadSecureBoot()),
            ReadTpm(),
            ReadBitLocker(),
            ReadUpdateHistory()
        ];
    }

    private static bool? ReadSecureBoot()
    {
        try
        {
            using var stateKey = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\SecureBoot\State",
                writable: false);
            return ReadInteger(stateKey?.GetValue("UEFISecureBootEnabled")) is { } value
                ? value == 1
                : null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (System.Security.SecurityException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static SecurityPostureItem ReadTpm()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"\\.\root\CIMV2\Security\MicrosoftTpm",
                "SELECT SpecVersion FROM Win32_Tpm");
            using var results = searcher.Get();
            using var tpm = results.Cast<ManagementObject>().FirstOrDefault();
            if (tpm is null)
            {
                return SecurityCheckupAdvisor.CreateTpmCheck(null, null, null);
            }

            using var enabledResult = tpm.InvokeMethod("IsEnabled", null, null);
            using var activatedResult = tpm.InvokeMethod("IsActivated", null, null);
            return SecurityCheckupAdvisor.CreateTpmCheck(
                ReadMethodBoolean(enabledResult, "IsEnabled"),
                ReadMethodBoolean(activatedResult, "IsActivated"),
                tpm["SpecVersion"]?.ToString());
        }
        catch (ManagementException)
        {
            return SecurityCheckupAdvisor.CreateTpmCheck(null, null, null);
        }
        catch (UnauthorizedAccessException)
        {
            return SecurityCheckupAdvisor.CreateTpmCheck(null, null, null);
        }
        catch (System.Security.SecurityException)
        {
            return SecurityCheckupAdvisor.CreateTpmCheck(null, null, null);
        }
        catch (COMException)
        {
            return SecurityCheckupAdvisor.CreateTpmCheck(null, null, null);
        }
        catch (FormatException)
        {
            return SecurityCheckupAdvisor.CreateTpmCheck(null, null, null);
        }
        catch (InvalidCastException)
        {
            return SecurityCheckupAdvisor.CreateTpmCheck(null, null, null);
        }
        catch (OverflowException)
        {
            return SecurityCheckupAdvisor.CreateTpmCheck(null, null, null);
        }
    }

    private static SecurityPostureItem ReadBitLocker() =>
        ReadBitLockerOrUnknown(ReadBitLockerQuery);

    internal static SecurityPostureItem ReadBitLockerOrUnknown(
        Func<SecurityPostureItem> readBitLockerStatus)
    {
        ArgumentNullException.ThrowIfNull(readBitLockerStatus);
        try
        {
            return readBitLockerStatus();
        }
        catch (InvalidOperationException)
        {
            return SecurityPostureAdvisor.UnknownCheck(
                "Drive encryption",
                "BitLocker protection",
                "Windows could not read BitLocker protection status for the available volumes.",
                "Windows volume-encryption provider");
        }
    }

    private static SecurityPostureItem ReadBitLockerQuery()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"\\.\root\CIMV2\Security\MicrosoftVolumeEncryption",
                "SELECT DriveLetter FROM Win32_EncryptableVolume");
            using var results = searcher.Get();
            var volumes = results.Cast<ManagementObject>()
                .Select(volume =>
                {
                    using (volume)
                    {
                        using var protectionResult = volume.InvokeMethod("GetProtectionStatus", null, null);
                        return (
                            volume["DriveLetter"]?.ToString(),
                            ReadMethodInteger(protectionResult, "ProtectionStatus"));
                    }
                })
                .ToArray();
            return SecurityCheckupAdvisor.CreateBitLockerCheck(volumes);
        }
        catch (ManagementException)
        {
            return SecurityCheckupAdvisor.CreateBitLockerCheck([]);
        }
        catch (UnauthorizedAccessException)
        {
            return SecurityCheckupAdvisor.CreateBitLockerCheck([]);
        }
        catch (System.Security.SecurityException)
        {
            return SecurityCheckupAdvisor.CreateBitLockerCheck([]);
        }
        catch (COMException)
        {
            return SecurityCheckupAdvisor.CreateBitLockerCheck([]);
        }
        catch (FormatException)
        {
            return SecurityCheckupAdvisor.CreateBitLockerCheck([]);
        }
        catch (InvalidCastException)
        {
            return SecurityCheckupAdvisor.CreateBitLockerCheck([]);
        }
        catch (OverflowException)
        {
            return SecurityCheckupAdvisor.CreateBitLockerCheck([]);
        }
    }

    private static SecurityPostureItem ReadUpdateHistory()
    {
        object? session = null;
        object? searcher = null;
        object? history = null;
        object? entry = null;
        try
        {
            var sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
            if (sessionType is null)
            {
                return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
            }

            session = Activator.CreateInstance(sessionType);
            if (session is null)
            {
                return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
            }

            dynamic updateSession = session;
            searcher = updateSession.CreateUpdateSearcher();
            dynamic updateSearcher = searcher;
            var count = Convert.ToInt32(updateSearcher.GetTotalHistoryCount(), System.Globalization.CultureInfo.InvariantCulture);
            if (count <= 0)
            {
                return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
            }

            history = updateSearcher.QueryHistory(0, 1);
            dynamic historyCollection = history;
            if (Convert.ToInt32(historyCollection.Count, System.Globalization.CultureInfo.InvariantCulture) == 0)
            {
                return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
            }

            entry = historyCollection.Item(0);
            dynamic updateEntry = entry;
            var installedAt = (DateTime)updateEntry.Date;
            var title = Convert.ToString(updateEntry.Title, System.Globalization.CultureInfo.InvariantCulture);
            var resultCode = Convert.ToInt32(updateEntry.ResultCode, System.Globalization.CultureInfo.InvariantCulture);
            return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(
                new DateTimeOffset(installedAt),
                title,
                resultCode);
        }
        catch (COMException)
        {
            return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
        }
        catch (System.Security.SecurityException)
        {
            return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
        }
        catch (InvalidCastException)
        {
            return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
        }
        catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
        }
        catch (FormatException)
        {
            return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
        }
        catch (OverflowException)
        {
            return SecurityCheckupAdvisor.CreateUpdateHistoryCheck(null, null, null);
        }
        finally
        {
            ReleaseComObject(entry);
            ReleaseComObject(history);
            ReleaseComObject(searcher);
            ReleaseComObject(session);
        }
    }

    private static bool? ReadBoolean(object? value)
    {
        try
        {
            return value is null ? null : Convert.ToBoolean(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            return null;
        }
        catch (InvalidCastException)
        {
            return null;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    private static bool? ReadMethodBoolean(ManagementBaseObject? result, string propertyName)
    {
        if (result is null || ReadInteger(result["ReturnValue"]) != 0)
        {
            return null;
        }

        return ReadBoolean(result[propertyName]);
    }

    private static int? ReadMethodInteger(ManagementBaseObject? result, string propertyName)
    {
        if (result is null || ReadInteger(result["ReturnValue"]) != 0)
        {
            return null;
        }

        return ReadInteger(result[propertyName]);
    }

    private static int? ReadInteger(object? value)
    {
        try
        {
            return value is null ? null : Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            return null;
        }
        catch (InvalidCastException)
        {
            return null;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    private static void ReleaseComObject(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            Marshal.FinalReleaseComObject(value);
        }
    }
}
