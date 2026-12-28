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
        FitToScreen();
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

    /// <summary>Shrinks the window on small screens, where its title bar would end up out of reach.</summary>
    private void FitToScreen()
    {
        if (Screens.ScreenFromWindow(this) is not { } screen || WindowState != WindowState.Normal)
            return;

        const int margin = 16;
        var area = screen.WorkingArea;
        var width = area.Width / screen.Scaling - margin;
        var height = area.Height / screen.Scaling - margin;
        if (Width <= width && Height <= height)
            return;

        MinWidth = Math.Min(MinWidth, width);
        MinHeight = Math.Min(MinHeight, height);
        Width = Math.Min(Width, width);
        Height = Math.Min(Height, height);
        Position = new PixelPoint(
            area.X + (int)((area.Width - Width * screen.Scaling) / 2),
            area.Y + (int)((area.Height - Height * screen.Scaling) / 2));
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
