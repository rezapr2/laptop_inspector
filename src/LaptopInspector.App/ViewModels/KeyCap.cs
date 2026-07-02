using CommunityToolkit.Mvvm.ComponentModel;

namespace LaptopInspector.App.ViewModels;

/// <summary>A single visual key on the interactive keyboard-test layout.</summary>
public sealed partial class KeyCap : ObservableObject
{
    [ObservableProperty] private bool _isPressed;
    [ObservableProperty] private bool _wasEverPressed;

    public KeyCap(string label, string keyId, double width = 1.0)
    {
        Label = label;
        KeyId = keyId;
        Width = width;
    }

    public string Label { get; }

    /// <summary>Matches <see cref="System.Windows.Input.Key"/>.ToString() for hit-testing.</summary>
    public string KeyId { get; }

    /// <summary>Relative width in key units (1.0 = a standard key).</summary>
    public double Width { get; }

    public void Press()
    {
        IsPressed = true;
        WasEverPressed = true;
    }

    public void Release() => IsPressed = false;
}
