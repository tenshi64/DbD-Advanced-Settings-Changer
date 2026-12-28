using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DbdSettings.App.Services;
using DbdSettings.App.ViewModels;
using DbdSettings.App.Views;

namespace DbdSettings.App;

public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var main = new MainViewModel(AppHost.ForThisMachine());
            desktop.MainWindow = new MainWindow { DataContext = main };
            _ = main.CheckForUpdateAsync();
        }
        base.OnFrameworkInitializationCompleted();
    }
}
