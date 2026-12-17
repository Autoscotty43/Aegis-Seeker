using System.Windows;
using System.Windows.Media;
using Color = System.Windows.Media.Color;

namespace AegisSeeker.App;

internal static class AegisThemeManager
{
    private static readonly IReadOnlyDictionary<string, (Color Dark, Color Light)> Colors =
        new Dictionary<string, (Color Dark, Color Light)>(StringComparer.Ordinal)
        {
            ["AegisBackgroundBrush"] = (Color.FromRgb(0x00, 0x00, 0x00), Color.FromRgb(0xE8, 0xE8, 0xE8)),
            ["AegisSurfaceBrush"] = (Color.FromRgb(0x21, 0x00, 0x33), Color.FromRgb(0xFF, 0xFF, 0xFF)),
            ["AegisSurfaceSubtleBrush"] = (Color.FromRgb(0x2B, 0x14, 0x39), Color.FromRgb(0xF0, 0xF3, 0xF4)),
            ["AegisSurfaceRaisedBrush"] = (Color.FromRgb(0x39, 0x1E, 0x48), Color.FromRgb(0xDB, 0xE4, 0xE8)),
            ["AegisPrimaryBrush"] = (Color.FromRgb(0x00, 0x4F, 0xA3), Color.FromRgb(0x7E, 0xAF, 0xCD)),
            ["AegisPrimaryHoverBrush"] = (Color.FromRgb(0x12, 0x68, 0xC1), Color.FromRgb(0x67, 0x99, 0xB7)),
            ["AegisAccentBrush"] = (Color.FromRgb(0x00, 0x65, 0x6D), Color.FromRgb(0x45, 0x5E, 0x6E)),
            ["AegisAccentTextBrush"] = (Color.FromRgb(0x7C, 0xDC, 0xE3), Color.FromRgb(0x33, 0x4E, 0x5D)),
            ["AegisCautionBrush"] = (Color.FromRgb(0xFF, 0xD2, 0x7A), Color.FromRgb(0x71, 0x4B, 0x00)),
            ["AegisCautionSurfaceBrush"] = (Color.FromRgb(0x35, 0x24, 0x0E), Color.FromRgb(0xFF, 0xF1, 0xCE)),
            ["AegisTextPrimaryBrush"] = (Color.FromRgb(0xFF, 0xF8, 0xFF), Color.FromRgb(0x1A, 0x29, 0x30)),
            ["AegisTextSecondaryBrush"] = (Color.FromRgb(0xDD, 0xD0, 0xE5), Color.FromRgb(0x2E, 0x3E, 0x46)),
            ["AegisTextMutedBrush"] = (Color.FromRgb(0xB7, 0xA7, 0xC2), Color.FromRgb(0x45, 0x5E, 0x6E)),
            ["AegisBorderBrush"] = (Color.FromRgb(0x60, 0x48, 0x6C), Color.FromRgb(0x68, 0x7F, 0x8A)),
            ["AegisBorderSubtleBrush"] = (Color.FromRgb(0x46, 0x33, 0x4F), Color.FromRgb(0xAD, 0xB9, 0xBE)),
            ["AegisFocusBrush"] = (Color.FromRgb(0x8A, 0xC7, 0xFF), Color.FromRgb(0x00, 0x4F, 0xA3)),
            ["AegisSelectedBrush"] = (Color.FromRgb(0x00, 0x4F, 0xA3), Color.FromRgb(0x7E, 0xAF, 0xCD)),
            ["AegisOnPrimaryBrush"] = (System.Windows.Media.Colors.White, Color.FromRgb(0x13, 0x24, 0x2D)),
            ["AegisOnAccentBrush"] = (System.Windows.Media.Colors.White, System.Windows.Media.Colors.White),
            ["AegisHoverOverlayBrush"] = (Color.FromRgb(0x12, 0x68, 0xC1), System.Windows.Media.Colors.White),
            ["AegisSuccessTextBrush"] = (Color.FromRgb(0x76, 0xD1, 0xDC), Color.FromRgb(0x15, 0x60, 0x44))
        };

    public static void Apply(string theme, ResourceDictionary resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        if (theme is not ("Dark" or "Light"))
        {
            throw new ArgumentException("Choose the Dark or Light theme.", nameof(theme));
        }

        foreach (var (key, colors) in Colors)
        {
            if (resources[key] is not SolidColorBrush)
            {
                throw new InvalidOperationException($"Theme resource '{key}' is not a solid color brush.");
            }

            resources[key] = new SolidColorBrush(theme == "Dark" ? colors.Dark : colors.Light);
        }
    }
}
