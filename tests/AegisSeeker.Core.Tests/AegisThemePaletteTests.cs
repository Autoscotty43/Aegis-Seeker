using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class AegisThemePaletteTests
{
    [Fact]
    public void GetColors_UsesExactRequestedBrandColorsForBothThemes()
    {
        var dark = AegisThemePalette.GetColors("Dark");
        var light = AegisThemePalette.GetColors("Light");

        Assert.Equal("#1D0326", dark["AegisBackgroundBrush"]);
        Assert.Equal("#210033", dark["AegisSurfaceBrush"]);
        Assert.Equal("#004FA3", dark["AegisPrimaryBrush"]);
        Assert.Equal("#004FA3", dark["AegisComboTextBrush"]);
        Assert.Equal("#004FA3", dark["AegisComboSelectedTextBrush"]);
        Assert.Equal("#004FA3", dark["AegisComboDisabledTextBrush"]);
        Assert.True(GetContrastRatio(
            dark["AegisComboTextBrush"],
            dark["AegisComboSurfaceBrush"]) >= 4.5);
        Assert.True(GetContrastRatio(
            dark["AegisComboDisabledTextBrush"],
            dark["AegisComboSurfaceBrush"]) >= 4.5);
        Assert.True(GetContrastRatio(
            dark["AegisComboSelectedTextBrush"],
            dark["AegisComboSelectedSurfaceBrush"]) >= 4.5);
        Assert.Equal("#E8E8E8", light["AegisBackgroundBrush"]);
        Assert.Equal("#7EAFCD", light["AegisPrimaryBrush"]);
        Assert.Equal("#455E6E", light["AegisAccentBrush"]);
        Assert.Equal("#13242D", light["AegisComboSelectedTextBrush"]);
    }

    [Fact]
    public void GetColors_RejectsUnknownThemeNames()
    {
        Assert.Throws<ArgumentException>(() => AegisThemePalette.GetColors("System"));
    }

    private static double GetContrastRatio(string foreground, string background)
    {
        static double Luminance(string color)
        {
            var channels = Enumerable.Range(0, 3)
                .Select(index => Convert.ToInt32(color.Substring(1 + index * 2, 2), 16) / 255d)
                .Select(channel => channel <= 0.04045
                    ? channel / 12.92
                    : Math.Pow((channel + 0.055) / 1.055, 2.4))
                .ToArray();
            return 0.2126 * channels[0] + 0.7152 * channels[1] + 0.0722 * channels[2];
        }

        var foregroundLuminance = Luminance(foreground);
        var backgroundLuminance = Luminance(background);
        return (Math.Max(foregroundLuminance, backgroundLuminance) + 0.05) /
               (Math.Min(foregroundLuminance, backgroundLuminance) + 0.05);
    }

    [Theory]
    [InlineData("Dark", "#004FA3")]
    [InlineData("Light", "#7EAFCD")]
    public void SaveSelection_PersistsAndResolvesSelectedPaletteImmediately(string theme, string expectedPrimary)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"aegis-seeker-theme-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var store = new AegisSeekerSettingsStore(Path.Combine(directory, "settings.json"));
            var service = new AegisThemePreferenceService(store);

            var selected = service.SaveSelection(new AegisSeekerSettings(), theme);

            Assert.Equal(theme, selected.Theme);
            Assert.Equal(theme, store.Load().Theme);
            Assert.Equal(expectedPrimary, AegisThemePalette.GetColors(selected.Theme)["AegisPrimaryBrush"]);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
