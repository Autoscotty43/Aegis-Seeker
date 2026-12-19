using System.Globalization;
using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class BinarySizeFormatterTests
{
    [Theory]
    [InlineData(0, "0.0 B")]
    [InlineData(1024, "1.0 KB")]
    [InlineData(1048576, "1.0 MB")]
    public void Format_UsesBinaryUnits(ulong bytes, string expected)
    {
        Assert.Equal(expected, BinarySizeFormatter.Format(bytes, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Format_RespectsTheRequestedNumberCulture()
    {
        Assert.Equal(
            "1,5 KB",
            BinarySizeFormatter.Format(1536, CultureInfo.GetCultureInfo("fr-FR")));
    }
}
