using Microsoft.Win32;

namespace AegisSeeker.App;

internal sealed class CurrentUserStartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "AegisSeeker";

    public const string RegistryValuePath = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run\AegisSeeker";

    public void SetEnabled(bool enabled)
    {
        using var runKey = enabled
            ? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            : Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);

        if (runKey is null)
        {
            return;
        }

        if (enabled)
        {
            var executablePath = Environment.ProcessPath
                ?? throw new InvalidOperationException("The current executable path could not be determined.");
            runKey.SetValue(ValueName, $"\"{executablePath}\"", RegistryValueKind.String);
        }
        else
        {
            runKey.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
