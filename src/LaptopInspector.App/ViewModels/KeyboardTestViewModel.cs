using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LaptopInspector.App.ViewModels;

/// <summary>
/// Interactive keyboard tester. The view forwards raw key events; this VM keeps
/// per-key state and tracks which keys have been exercised so the inspector can
/// spot dead keys.
/// </summary>
public sealed partial class KeyboardTestViewModel : ViewModelBase
{
    private readonly Dictionary<string, KeyCap> _lookup;

    [ObservableProperty] private int _testedCount;
    [ObservableProperty] private string? _lastKey;

    public KeyboardTestViewModel()
    {
        Rows = new ObservableCollection<ObservableCollection<KeyCap>>(KeyboardLayout.Build());
        _lookup = Rows.SelectMany(r => r)
            .GroupBy(k => k.KeyId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
    }

    public override string Title => "Keyboard Test";
    public override string Glyph => "";

    public ObservableCollection<ObservableCollection<KeyCap>> Rows { get; }

    public int TotalKeys => _lookup.Count;

    /// <summary>Called by the view on key-down. <paramref name="keyId"/> is Key.ToString().</summary>
    public void HandleKeyDown(string keyId)
    {
        LastKey = keyId;
        if (_lookup.TryGetValue(keyId, out var cap))
        {
            var wasNew = !cap.WasEverPressed;
            cap.Press();
            if (wasNew)
            {
                TestedCount++;
            }
        }
    }

    public void HandleKeyUp(string keyId)
    {
        if (_lookup.TryGetValue(keyId, out var cap))
        {
            cap.Release();
        }
    }

    [RelayCommand]
    private void Reset()
    {
        foreach (var cap in _lookup.Values)
        {
            cap.Release();
            cap.WasEverPressed = false;
        }

        TestedCount = 0;
        LastKey = null;
    }
}
