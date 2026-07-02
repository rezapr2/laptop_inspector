namespace LaptopInspector.App.ViewModels;

/// <summary>Lightweight view model for a single dashboard metric card.</summary>
public sealed class MetricCard
{
    public required string Title { get; init; }
    public required string Value { get; init; }
    public string Glyph { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
}
