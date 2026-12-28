using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DbdSettings.App.ViewModels;

namespace DbdSettings.App.Views;

public sealed partial class MainWindow : Window
{
    private bool _closeConfirmed;

    public MainWindow()
    {
        InitializeComponent();
        MinimizeButton.Click += (_, _) => WindowState = WindowState.Minimized;
        MaximizeButton.Click += (_, _) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        CloseButton.Click += (_, _) => Close();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (DataContext is not MainViewModel main)
            return;
        if (Screens.Primary is { } screen)
            main.NativeResolution ??= (screen.Bounds.Width, screen.Bounds.Height);
        main.CloseConfirmed += () =>
        {
            _closeConfirmed = true;
            Close();
        };
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // Never hold up a Windows shutdown with a question.
        if (!_closeConfirmed && e.CloseReason != WindowCloseReason.OSShutdown && DataContext is MainViewModel main && !main.RequestClose())
            e.Cancel = true;
        base.OnClosing(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty)
            MaximizeIcon.Data = this.FindResource(WindowState == WindowState.Maximized ? "Icon.unmaximize" : "Icon.maximize") as Geometry;
    }
}
