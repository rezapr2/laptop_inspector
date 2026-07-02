using System.Windows.Media;

namespace LaptopInspector.App.Infrastructure;

/// <summary>Opens the borderless full-screen colour-test surface used for panel inspection.</summary>
public interface IFullscreenTestService
{
    /// <summary>Shows the colour cycler starting at the given palette index.</summary>
    void ShowColorTest(IReadOnlyList<(string Name, Color Color)> palette, int startIndex = 0);
}
