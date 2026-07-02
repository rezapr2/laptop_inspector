using System.IO;
using System.Windows;
using System.Windows.Threading;
using LaptopInspector.App.Infrastructure;
using LaptopInspector.App.ViewModels;
using LaptopInspector.App.Views;
using LaptopInspector.Core.DependencyInjection;
using LaptopInspector.Core.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace LaptopInspector.App;

/// <summary>
/// Application composition root. Wires up the Generic Host (DI + Serilog),
/// registers Core and presentation services, loads plugin modules and shows
/// the main shell window.
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    /// <summary>Ambient service provider for the few places DI can't reach (XAML).</summary>
    public static IServiceProvider Services =>
        ((App)Current)._host?.Services
        ?? throw new InvalidOperationException("Host not initialised.");

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LaptopInspector", "logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .WriteTo.File(Path.Combine(logDir, "log-.txt"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();

        _host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices(ConfigureServices)
            .Build();

        // Surface otherwise-silent UI-thread exceptions to the log.
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        await _host.StartAsync();

        // Discover any external plugin diagnostic modules.
        var registry = _host.Services.GetRequiredService<IDiagnosticModuleRegistry>();
        registry.LoadPlugins(Path.Combine(AppContext.BaseDirectory, "Plugins"));

        var window = _host.Services.GetRequiredService<MainWindow>();
        window.DataContext = _host.Services.GetRequiredService<MainViewModel>();
        window.Show();
    }

    private static void ConfigureServices(HostBuilderContext context, IServiceCollection services)
    {
        // Core diagnostic engine, hardware services and exporters.
        services.AddLaptopInspectorCore();

        // Presentation-layer services.
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IFullscreenTestService, FullscreenTestService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IInspectionSession, InspectionSession>();
        services.AddSingleton<IReportBuilder, ReportBuilder>();

        // Shell.
        services.AddSingleton<MainWindow>();
        services.AddSingleton<MainViewModel>();

        // Pages (transient so each navigation gets a fresh, disposable instance
        // where appropriate — singletons are used for those holding live state).
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<CpuViewModel>();
        services.AddSingleton<BatteryViewModel>();
        services.AddSingleton<StorageViewModel>();
        services.AddSingleton<SensorsViewModel>();
        services.AddSingleton<DiagnosticsViewModel>();
        services.AddSingleton<DisplayTestViewModel>();
        services.AddSingleton<KeyboardTestViewModel>();
        services.AddSingleton<ChecklistViewModel>();
        services.AddSingleton<ReportViewModel>();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unhandled UI exception.");
        MessageBox.Show(
            $"An unexpected error occurred:\n\n{e.Exception.Message}",
            "Laptop Inspector", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            // Dispose the sensor service's kernel handle etc.
            await _host.StopAsync(TimeSpan.FromSeconds(2));
            _host.Dispose();
        }

        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
