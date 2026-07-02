using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace LaptopInspector.App.Views;

/// <summary>
/// Borderless full-screen surface that cycles through solid test colours for
/// dead/stuck-pixel, backlight-bleed and uniformity inspection.
/// </summary>
public partial class FullscreenTestWindow : Window
{
    private readonly IReadOnlyList<(string Name, Color Color)> _palette;
    private int _index;

    public FullscreenTestWindow(IReadOnlyList<(string Name, Color Color)> palette, int startIndex)
    {
        InitializeComponent();
        _palette = palette.Count > 0 ? palette : new[] { ("White", Colors.White) };
        _index = Math.Clamp(startIndex, 0, _palette.Count - 1);
        Apply();
    }

    private void Apply()
    {
        var (name, color) = _palette[_index];
        Root.Background = new SolidColorBrush(color);
        ColorLabel.Text = $"{name} ({_index + 1}/{_palette.Count})";
    }

    private void Next() { _index = (_index + 1) % _palette.Count; Apply(); }

    private void Previous() { _index = (_index - 1 + _palette.Count) % _palette.Count; Apply(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                break;
            case Key.Space or Key.Right or Key.Down or Key.Enter:
                Next();
                break;
            case Key.Left or Key.Up:
                Previous();
                break;
            case Key.H:
                Hint.Visibility = Hint.Visibility == Visibility.Visible
                    ? Visibility.Collapsed : Visibility.Visible;
                break;
        }

        base.OnKeyDown(e);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Next();
        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        Previous();
        base.OnMouseRightButtonDown(e);
    }
}
