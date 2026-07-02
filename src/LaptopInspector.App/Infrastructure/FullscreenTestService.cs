using System.Windows;
using System.Windows.Media;
using LaptopInspector.App.Views;

namespace LaptopInspector.App.Infrastructure;

/// <inheritdoc cref="IFullscreenTestService" />
public sealed class FullscreenTestService : IFullscreenTestService
{
    public void ShowColorTest(IReadOnlyList<(string Name, Color Color)> palette, int startIndex = 0)
    {
        var window = new FullscreenTestWindow(palette, startIndex)
        {
            Owner = Application.Current.MainWindow,
        };
        window.ShowDialog();
    }
}
