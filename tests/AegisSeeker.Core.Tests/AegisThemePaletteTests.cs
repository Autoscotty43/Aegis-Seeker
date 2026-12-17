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
        Assert.Equal("#E8E8E8", light["AegisBackgroundBrush"]);
        Assert.Equal("#7EAFCD", light["AegisPrimaryBrush"]);
        Assert.Equal("#455E6E", light["AegisAccentBrush"]);
    }

    [Fact]
    public void GetColors_RejectsUnknownThemeNames()
    {
        Assert.Throws<ArgumentException>(() => AegisThemePalette.GetColors("System"));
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
