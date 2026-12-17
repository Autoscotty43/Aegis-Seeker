namespace AegisSeeker.Core;

public static class AegisThemePalette
{
    private static readonly IReadOnlyDictionary<string, string> Dark = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["AegisBackgroundBrush"] = "#1D0326",
        ["AegisSurfaceBrush"] = "#210033",
        ["AegisSurfaceSubtleBrush"] = "#2B1439",
        ["AegisSurfaceRaisedBrush"] = "#391E48",
        ["AegisPrimaryBrush"] = "#004FA3",
        ["AegisPrimaryHoverBrush"] = "#1268C1",
        ["AegisAccentBrush"] = "#00656D",
        ["AegisAccentTextBrush"] = "#7CDCE3",
        ["AegisCautionBrush"] = "#FFD27A",
        ["AegisCautionSurfaceBrush"] = "#35240E",
        ["AegisTextPrimaryBrush"] = "#FFF8FF",
        ["AegisTextSecondaryBrush"] = "#DDD0E5",
        ["AegisTextMutedBrush"] = "#B7A7C2",
        ["AegisBorderBrush"] = "#60486C",
        ["AegisBorderSubtleBrush"] = "#46334F",
        ["AegisFocusBrush"] = "#8AC7FF",
        ["AegisSelectedBrush"] = "#004FA3",
        ["AegisOnPrimaryBrush"] = "#FFFFFF",
        ["AegisOnAccentBrush"] = "#FFFFFF",
        ["AegisHoverOverlayBrush"] = "#1268C1",
        ["AegisSuccessTextBrush"] = "#76D1DC",
        ["AegisComboTextBrush"] = "#004FA3",
        ["AegisComboSurfaceBrush"] = "#F0F3F4",
        ["AegisComboSelectedSurfaceBrush"] = "#DDEBF3",
        ["AegisComboSelectedTextBrush"] = "#004FA3",
        ["AegisComboDisabledTextBrush"] = "#004FA3"
    };

    private static readonly IReadOnlyDictionary<string, string> Light = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["AegisBackgroundBrush"] = "#E8E8E8",
        ["AegisSurfaceBrush"] = "#FFFFFF",
        ["AegisSurfaceSubtleBrush"] = "#F0F3F4",
        ["AegisSurfaceRaisedBrush"] = "#DBE4E8",
        ["AegisPrimaryBrush"] = "#7EAFCD",
        ["AegisPrimaryHoverBrush"] = "#6799B7",
        ["AegisAccentBrush"] = "#455E6E",
        ["AegisAccentTextBrush"] = "#334E5D",
        ["AegisCautionBrush"] = "#714B00",
        ["AegisCautionSurfaceBrush"] = "#FFF1CE",
        ["AegisTextPrimaryBrush"] = "#1A2930",
        ["AegisTextSecondaryBrush"] = "#2E3E46",
        ["AegisTextMutedBrush"] = "#455E6E",
        ["AegisBorderBrush"] = "#687F8A",
        ["AegisBorderSubtleBrush"] = "#ADB9BE",
        ["AegisFocusBrush"] = "#004FA3",
        ["AegisSelectedBrush"] = "#7EAFCD",
        ["AegisOnPrimaryBrush"] = "#13242D",
        ["AegisOnAccentBrush"] = "#FFFFFF",
        ["AegisHoverOverlayBrush"] = "#FFFFFF",
        ["AegisSuccessTextBrush"] = "#156044",
        ["AegisComboTextBrush"] = "#1A2930",
        ["AegisComboSurfaceBrush"] = "#F0F3F4",
        ["AegisComboSelectedSurfaceBrush"] = "#7EAFCD",
        ["AegisComboSelectedTextBrush"] = "#13242D",
        ["AegisComboDisabledTextBrush"] = "#455E6E"
    };

    public static IReadOnlyDictionary<string, string> GetColors(string theme) =>
        theme switch
        {
            "Dark" => Dark,
            "Light" => Light,
            _ => throw new ArgumentException("Choose the Dark or Light theme.", nameof(theme))
        };
}
