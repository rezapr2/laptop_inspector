using CommunityToolkit.Mvvm.ComponentModel;
using LaptopInspector.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.App.Infrastructure;

/// <summary>
/// Default navigation service. Resolves view-models from the container and
/// invokes their activation hook so pages can lazily load data on first show.
/// </summary>
public sealed partial class NavigationService : ObservableObject, INavigationService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<NavigationService> _logger;

    [ObservableProperty]
    private ViewModelBase? _currentViewModel;

    public NavigationService(IServiceProvider services, ILogger<NavigationService> logger)
    {
        _services = services;
        _logger = logger;
    }

    public Task NavigateToAsync<TViewModel>() where TViewModel : ViewModelBase
        => NavigateToAsync(typeof(TViewModel));

    public async Task NavigateToAsync(Type viewModelType)
    {
        if (_services.GetService(viewModelType) is not ViewModelBase viewModel)
        {
            _logger.LogWarning("No view-model registered for {Type}.", viewModelType.Name);
            return;
        }

        if (ReferenceEquals(viewModel, CurrentViewModel))
        {
            return;
        }

        CurrentViewModel = viewModel;
        try
        {
            await viewModel.OnActivatedAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Activation of {Type} failed.", viewModelType.Name);
        }
    }
}
