using Microsoft.Win32;
using System.Runtime.Versioning;

namespace AegisSeeker.Core;

[SupportedOSPlatform("windows")]
public sealed class StartupRegistryReader
{
    private static readonly (RegistryHive Hive, string HiveName, string SubKey)[] StartupLocations =
    [
        (RegistryHive.CurrentUser, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Run"),
        (RegistryHive.CurrentUser, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\RunOnce"),
        (RegistryHive.LocalMachine, "HKLM", @"Software\Microsoft\Windows\CurrentVersion\Run"),
        (RegistryHive.LocalMachine, "HKLM", @"Software\Microsoft\Windows\CurrentVersion\RunOnce")
    ];

    public IReadOnlyList<StartupItem> ReadItems()
    {
        var items = new List<StartupItem>();

        foreach (var (hive, hiveName, subKeyPath) in StartupLocations)
        {
            using var hiveKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var startupKey = hiveKey.OpenSubKey(subKeyPath, writable: false);
            if (startupKey is null)
            {
                continue;
            }

            var location = $@"{hiveName}\{subKeyPath}";
            foreach (var name in startupKey.GetValueNames().OrderBy(value => value, StringComparer.OrdinalIgnoreCase))
            {
                var command = startupKey.GetValue(
                    name,
                    defaultValue: null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString();
                if (!string.IsNullOrWhiteSpace(command))
                {
                    items.Add(new StartupItem(location, name, command));
                }
            }
        }

        return items;
    }
}
