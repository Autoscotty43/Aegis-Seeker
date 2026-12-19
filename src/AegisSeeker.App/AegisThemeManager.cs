using System.Windows;
using System.Windows.Media;
using AegisSeeker.Core;
using WpfColor = System.Windows.Media.Color;
using WpfColorConverter = System.Windows.Media.ColorConverter;

namespace AegisSeeker.App;

internal static class AegisThemeManager
{
    public static void Apply(string theme, ResourceDictionary resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        foreach (var (key, color) in AegisThemePalette.GetColors(theme))
        {
            if (resources[key] is not SolidColorBrush)
            {
                throw new InvalidOperationException($"Theme resource '{key}' is not a solid color brush.");
            }

            resources[key] = new SolidColorBrush(
                (WpfColor)WpfColorConverter.ConvertFromString(color));
        }
    }
}
