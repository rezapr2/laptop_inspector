using LaptopInspector.Core.Services.Formatting;
using Xunit;

namespace LaptopInspector.Tests;

public class HumanReadableTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(1073741824, "1 GB")]
    public void Bytes_FormatsBinaryPrefixes(long bytes, string expected) =>
        Assert.Equal(expected, HumanReadable.Bytes(bytes));

    [Fact]
    public void MilliwattHours_ConvertsToWattHours() =>
        Assert.Equal("52.3 Wh", HumanReadable.MilliwattHours(52_300));

    [Fact]
    public void Duration_Zero_ReturnsDash() =>
        Assert.Equal("—", HumanReadable.Duration(TimeSpan.Zero));

    [Fact]
    public void Duration_FormatsDaysHours() =>
        Assert.Equal("3d 4h", HumanReadable.Duration(new TimeSpan(3, 4, 30, 0)));
}
