using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services;
using Xunit;

namespace LaptopInspector.Tests;

public class HealthScoreServiceTests
{
    private readonly HealthScoreService _sut = new();

    private static BatteryInfo HealthyBattery => new()
    {
        IsPresent = true,
        DesignCapacityMwh = 50_000,
        FullChargeCapacityMwh = 45_000, // 90 % health
        CycleCount = 120,
    };

    [Fact]
    public void Calculate_WithNoSignals_ReturnsZeroPoor()
    {
        var score = _sut.Calculate(null, null, null, null, null, null, null);

        Assert.Equal(0, score.Overall);
        Assert.Equal(HealthRating.Poor, score.Rating);
        Assert.Empty(score.Components);
    }

    [Fact]
    public void Calculate_AbsentBattery_OmitsBatteryComponent()
    {
        var battery = new BatteryInfo { IsPresent = false };

        var score = _sut.Calculate(battery, null, null, null, null, null, null);

        Assert.DoesNotContain(score.Components, c => c.Name == "Battery");
    }

    [Fact]
    public void Calculate_HealthyBattery_ScoresBatteryNearNinety()
    {
        var score = _sut.Calculate(HealthyBattery, null, null, null, null, null, null);

        var battery = Assert.Single(score.Components, c => c.Name == "Battery");
        Assert.Equal(90, battery.Score, precision: 1);
        // Only one component → overall equals that component.
        Assert.Equal(90, score.Overall, precision: 1);
        Assert.Equal(HealthRating.Excellent, score.Rating);
    }

    [Fact]
    public void Calculate_FailingDrive_DragsScoreDown()
    {
        var drives = new List<StorageDevice>
        {
            new() { Model = "BadSSD", MediaType = StorageMediaType.Ssd, SmartStatus = SmartStatus.Failing },
        };

        var score = _sut.Calculate(null, drives, null, null, null, null, null);

        var storage = Assert.Single(score.Components, c => c.Name == "Storage / SMART");
        Assert.Equal(10, storage.Score, precision: 1);
        Assert.Equal(HealthRating.Poor, score.Rating);
    }

    [Fact]
    public void Calculate_ChecklistAllGood_ScoresFull()
    {
        var checklist = new List<ChecklistItem>
        {
            new() { Category = "A", Title = "One", Rating = ChecklistRating.Good },
            new() { Category = "A", Title = "Two", Rating = ChecklistRating.Good },
        };

        var score = _sut.Calculate(null, null, null, null, null, null, checklist);

        var manual = Assert.Single(score.Components, c => c.Name == "Manual Checklist");
        Assert.Equal(100, manual.Score, precision: 1);
    }

    [Fact]
    public void Calculate_UncheckedChecklist_IsIgnored()
    {
        var checklist = new List<ChecklistItem>
        {
            new() { Category = "A", Title = "One", Rating = ChecklistRating.NotChecked },
        };

        var score = _sut.Calculate(null, null, null, null, null, null, checklist);

        Assert.DoesNotContain(score.Components, c => c.Name == "Manual Checklist");
    }

    [Theory]
    [InlineData(95, HealthRating.Excellent)]
    [InlineData(80, HealthRating.VeryGood)]
    [InlineData(65, HealthRating.Good)]
    [InlineData(45, HealthRating.Fair)]
    [InlineData(20, HealthRating.Poor)]
    public void ToRating_MapsBands(double score, HealthRating expected) =>
        Assert.Equal(expected, HealthScore.ToRating(score));
}
