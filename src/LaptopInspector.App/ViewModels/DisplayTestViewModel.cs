using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.App.Infrastructure;

namespace LaptopInspector.App.ViewModels;

/// <summary>Full-screen solid-colour tests for dead/stuck pixels and backlight bleed.</summary>
public sealed partial class DisplayTestViewModel : ViewModelBase
{
    private readonly IFullscreenTestService _fullscreen;

    public DisplayTestViewModel(IFullscreenTestService fullscreen)
    {
        _fullscreen = fullscreen;
        Swatches = new ObservableCollection<ColorSwatch>(BuildSwatches());
    }

    public override string Title => "Display Test";
    public override string Glyph => "";

    public ObservableCollection<ColorSwatch> Swatches { get; }

    [RelayCommand]
    private void Start(ColorSwatch? swatch)
    {
        var palette = Swatches.Select(s => (s.Name, s.Color)).ToList();
        var start = swatch is null ? 0 : Swatches.IndexOf(swatch);
        _fullscreen.ShowColorTest(palette, Math.Max(0, start));
    }

    private static IEnumerable<ColorSwatch> BuildSwatches() =>
    [
        new("White", Colors.White),
        new("Black", Colors.Black),
        new("Red", Colors.Red),
        new("Green", Colors.Lime),
        new("Blue", Colors.Blue),
        new("Gray", Color.FromRgb(128, 128, 128)),
    ];
}

/// <summary>A named test colour shown as a launch tile.</summary>
public sealed record ColorSwatch(string Name, Color Color);
