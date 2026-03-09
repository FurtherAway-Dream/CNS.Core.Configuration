using Autofac;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CNS.Core.Configuration.Demo.Services;
using CNS.Core.Configuration.Demo.ViewModels;
using CNS.Core.Configuration.Demo.Views;

namespace CNS.Core.Configuration.Demo;

/// <summary>
/// Avalonia 应用程序 — Composition Root
/// </summary>
public class App : Application
{
    private AppBootstrapper? _bootstrapper;

    /// <inheritdoc />
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        _bootstrapper = new AppBootstrapper();
        var container = _bootstrapper.BuildContainer();

        // Composition Root — 唯一允许直接访问 IContainer 的位置
        _bootstrapper.InitializeAsync().GetAwaiter().GetResult();

        DataTemplates.Add(new ViewLocator());

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainVm = container.Resolve<MainWindowViewModel>();
            desktop.MainWindow = new MainWindow { DataContext = mainVm };
            desktop.ShutdownRequested += OnShutdownRequested;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnShutdownRequested(object? sender, ShutdownRequestedEventArgs e)
    {
        _bootstrapper?.ShutdownAsync().GetAwaiter().GetResult();
    }
}
