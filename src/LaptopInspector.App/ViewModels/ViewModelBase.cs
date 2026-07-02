using CommunityToolkit.Mvvm.ComponentModel;

namespace LaptopInspector.App.ViewModels;

/// <summary>
/// Base class for all page view-models. Provides busy-state bookkeeping and an
/// activation hook so pages can lazily load their data the first time they are
/// shown rather than all at once on startup.
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _statusMessage;

    /// <summary>Title shown in the page header.</summary>
    public abstract string Title { get; }

    /// <summary>Segoe Fluent Icons glyph shown in the sidebar.</summary>
    public virtual string Glyph => "";

    private bool _activated;

    /// <summary>Called by the navigation service when the page becomes visible.</summary>
    public async Task OnActivatedAsync()
    {
        if (_activated)
        {
            return;
        }

        _activated = true;
        await LoadAsync().ConfigureAwait(true);
    }

    /// <summary>Forces a reload on the next activation (e.g. after a rescan).</summary>
    public void InvalidateActivation() => _activated = false;

    /// <summary>Override to perform the (usually async) initial data load.</summary>
    protected virtual Task LoadAsync() => Task.CompletedTask;
}
