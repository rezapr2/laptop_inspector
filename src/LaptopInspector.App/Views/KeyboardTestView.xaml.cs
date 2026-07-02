using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LaptopInspector.App.ViewModels;

namespace LaptopInspector.App.Views;

/// <summary>
/// Captures raw keyboard events and forwards them to the view-model. Keys are
/// resolved through <see cref="KeyEventArgs.SystemKey"/> so Alt/F10 register,
/// and events are marked handled to suppress focus traversal while testing.
/// </summary>
public partial class KeyboardTestView : UserControl
{
    public KeyboardTestView()
    {
        InitializeComponent();
        Loaded += (_, _) => Keyboard.Focus(this);
    }

    private KeyboardTestViewModel? ViewModel => DataContext as KeyboardTestViewModel;

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        ViewModel?.HandleKeyDown(Resolve(e).ToString());
        e.Handled = true;
        base.OnPreviewKeyDown(e);
    }

    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        ViewModel?.HandleKeyUp(Resolve(e).ToString());
        e.Handled = true;
        base.OnPreviewKeyUp(e);
    }

    private static Key Resolve(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key;
}
