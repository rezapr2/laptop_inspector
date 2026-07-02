namespace LaptopInspector.App.ViewModels;

/// <summary>A single entry in the sidebar navigation rail.</summary>
public sealed class NavigationItem
{
    public required string Title { get; init; }

    /// <summary>Segoe Fluent Icons glyph.</summary>
    public required string Glyph { get; init; }

    /// <summary>View-model type resolved from DI when the item is selected.</summary>
    public required Type Target { get; init; }

    /// <summary>Optional grouping header shown above the item.</summary>
    public string? Group { get; init; }
}
