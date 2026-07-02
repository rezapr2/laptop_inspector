namespace LaptopInspector.Core.Models;

/// <summary>Rating used by the manual, human-driven inspection checklist.</summary>
public enum ChecklistRating
{
    NotChecked = 0,
    Good,
    Acceptable,
    Poor,
}

/// <summary>A single manual inspection point (cosmetics, hinges, ports, ...).</summary>
public sealed class ChecklistItem
{
    public required string Category { get; init; }
    public required string Title { get; init; }
    public string? Notes { get; set; }
    public ChecklistRating Rating { get; set; } = ChecklistRating.NotChecked;

    /// <summary>Relative weight applied to the manual portion of the health score.</summary>
    public double Weight { get; init; } = 1.0;
}
