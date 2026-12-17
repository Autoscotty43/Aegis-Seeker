namespace AegisSeeker.Core;

public sealed class AegisThemePreferenceService(AegisSeekerSettingsStore settingsStore)
{
    public AegisSeekerSettings SaveSelection(AegisSeekerSettings currentSettings, string selectedTheme)
    {
        ArgumentNullException.ThrowIfNull(currentSettings);
        ArgumentNullException.ThrowIfNull(settingsStore);

        var updatedSettings = currentSettings with { Theme = selectedTheme };
        updatedSettings.Validate();
        settingsStore.Save(updatedSettings);
        return updatedSettings;
    }
}
