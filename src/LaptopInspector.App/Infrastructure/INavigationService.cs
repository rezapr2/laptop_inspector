using System.ComponentModel;
using LaptopInspector.App.ViewModels;

namespace LaptopInspector.App.Infrastructure;

/// <summary>
/// Owns the currently displayed view-model. The shell binds its content host to
/// <see cref="CurrentViewModel"/>; pages request navigation through here.
/// </summary>
public interface INavigationService : INotifyPropertyChanged
{
    ViewModelBase? CurrentViewModel { get; }

    /// <summary>Resolves <typeparamref name="TViewModel"/> from DI and activates it.</summary>
    Task NavigateToAsync<TViewModel>() where TViewModel : ViewModelBase;

    Task NavigateToAsync(Type viewModelType);
}
