using LaptopInspector.Core.Services;
using Xunit;

namespace LaptopInspector.Tests;

public class CpuGenerationTests
{
    [Theory]
    [InlineData("Intel(R) Core(TM) i7-1165G7 @ 2.80GHz", "Intel 11th Gen")]
    [InlineData("Intel(R) Core(TM) i5-1035G1 CPU @ 1.00GHz", "Intel 10th Gen")]
    [InlineData("Intel(R) Core(TM) i5-8250U CPU @ 1.60GHz", "Intel 8th Gen")]
    [InlineData("Intel(R) Core(TM) i9-13900K", "Intel 13th Gen")]
    [InlineData("Intel(R) Core(TM) i7-8700K", "Intel 8th Gen")]
    [InlineData("Intel(R) Core(TM) i5-4200U", "Intel 4th Gen")]
    [InlineData("Intel Core Ultra 7 155H", "Intel Core Ultra")]
    [InlineData("AMD Ryzen 7 5800H with Radeon Graphics", "AMD Ryzen 5000 series")]
    [InlineData("AMD Ryzen 5 3600", "AMD Ryzen 3000 series")]
    [InlineData("Some Unknown CPU", "Unknown")]
    [InlineData("", "Unknown")]
    public void DetectCpuGeneration_ParsesFamilies(string name, string expected) =>
        Assert.Equal(expected, WmiSystemInfoService.DetectCpuGeneration(name));
}
