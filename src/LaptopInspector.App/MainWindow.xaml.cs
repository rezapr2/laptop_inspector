using System.Windows;

namespace LaptopInspector.App;

/// <summary>Application shell window. The DataContext (MainViewModel) is injected in App.</summary>
public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();
}
