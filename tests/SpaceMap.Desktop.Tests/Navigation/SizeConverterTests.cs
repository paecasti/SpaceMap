using System.Globalization;
using SpaceMap.App.Controls;

namespace SpaceMap.Desktop.Tests.Navigation;

public sealed class SizeConverterTests
{
    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1023L, "1023 B")]
    [InlineData(1024L, "1 KiB")]
    [InlineData(1536L, "1.5 KiB")]
    [InlineData(26524883L, "25.3 MiB")]
    [InlineData(long.MaxValue, "8 EiB")]
    public void FormatsBinarySizes(long bytes, string expected)
    {
        Assert.Equal(expected, new SizeConverter().Convert(bytes, typeof(string), null!, CultureInfo.InvariantCulture));
    }
}
