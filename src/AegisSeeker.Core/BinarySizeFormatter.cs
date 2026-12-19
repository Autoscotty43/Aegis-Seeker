using System.Globalization;

namespace AegisSeeker.Core;

public static class BinarySizeFormatter
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB"];

    public static string Format(ulong bytes, IFormatProvider? formatProvider = null)
    {
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value.ToString("F1", formatProvider ?? CultureInfo.CurrentCulture)} {Units[unit]}";
    }
}
