using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.ViewModels;

/// <summary>Lists every physical drive with SMART health and reliability data.</summary>
public sealed partial class StorageViewModel : ViewModelBase
{
    private readonly IStorageService _storage;

    public StorageViewModel(IStorageService storage) => _storage = storage;

    public override string Title => "Storage";
    public override string Glyph => "";

    public ObservableCollection<StorageDevice> Drives { get; } = new();

    protected override async Task LoadAsync() => await ReloadAsync().ConfigureAwait(true);

    [RelayCommand]
    private async Task ReloadAsync()
    {
        IsBusy = true;
        try
        {
            var drives = await _storage.GetStorageDevicesAsync().ConfigureAwait(true);
            Drives.Clear();
            foreach (var d in drives)
            {
                Drives.Add(d);
            }

            StatusMessage = $"{Drives.Count} drive(s) detected.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
