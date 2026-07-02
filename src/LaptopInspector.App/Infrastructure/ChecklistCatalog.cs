using LaptopInspector.Core.Models;

namespace LaptopInspector.App.Infrastructure;

/// <summary>Seed data for the manual cosmetic / physical inspection checklist.</summary>
public static class ChecklistCatalog
{
    public static IEnumerable<ChecklistItem> CreateDefault() =>
    [
        new() { Category = "Chassis", Title = "Physical damage / cracks", Weight = 1.4 },
        new() { Category = "Chassis", Title = "Cosmetic condition", Weight = 1.0 },
        new() { Category = "Chassis", Title = "Loose or worn hinges", Weight = 1.2 },
        new() { Category = "Screen", Title = "Screen scratches", Weight = 1.2 },
        new() { Category = "Screen", Title = "Camera quality", Weight = 0.8 },
        new() { Category = "Input", Title = "Keyboard wear", Weight = 1.0 },
        new() { Category = "Audio", Title = "Speaker quality", Weight = 0.8 },
        new() { Category = "Connectivity", Title = "Ports condition", Weight = 1.0 },
        new() { Category = "Accessories", Title = "Charger condition", Weight = 0.8 },
    ];
}
