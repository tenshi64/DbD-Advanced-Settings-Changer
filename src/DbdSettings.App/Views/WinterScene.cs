using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace DbdSettings.App.Views;

/// <summary>Falling snow and a string of lights behind the pages. It stands still while the window is not in use, so it costs the game nothing.</summary>
public sealed class WinterScene : Control
{
    private const int FlakeCount = 90;
    private const double LightSpacing = 46;
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(33);
    private static readonly IBrush[] FlakeBrushes = [Brush("#38FFFFFF"), Brush("#66FFFFFF"), Brush("#A6FFFFFF")];
    private static readonly Color[] LightColors = [Color.Parse("#E5202B"), Color.Parse("#F2B84B"), Color.Parse("#4E9A3B"), Color.Parse("#5B8DE0")];
    private static readonly Pen Wire = new(Brush("#80586070"), 1);

    private readonly Flake[] _flakes;
    private readonly DispatcherTimer _timer;
    private Window? _window;
    private double _seconds;

    public WinterScene()
    {
        var random = new Random(24);
        _flakes = [.. Enumerable.Range(0, FlakeCount).Select(i => new Flake(
            random.NextDouble(), random.NextDouble(), Layer: i % 3, Sway: random.NextDouble() * Math.Tau))];
        _timer = new DispatcherTimer(Frame, DispatcherPriority.Background, (_, _) =>
        {
            _seconds += Frame.TotalSeconds;
            InvalidateVisual();
        });
        _timer.Stop();
        IsHitTestVisible = false;
        ClipToBounds = true;
    }

    public bool IsMoving => _timer.IsEnabled;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is not null)
            _window.PropertyChanged += OnWindowChanged;
        UpdateMotion();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
            _window.PropertyChanged -= OnWindowChanged;
        _window = null;
        UpdateMotion();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty)
            UpdateMotion();
    }

    private void OnWindowChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == WindowBase.IsActiveProperty)
            UpdateMotion();
    }

    private void UpdateMotion() => _timer.IsEnabled = IsVisible && _window is { IsActive: true };

    public override void Render(DrawingContext context)
    {
        DrawLights(context);
        foreach (var flake in _flakes)
        {
            var radius = 1.1 + flake.Layer * 0.7;
            var height = Bounds.Height + 2 * radius;
            // Nearer flakes are bigger, brighter and faster.
            var y = (flake.Y * height + _seconds * (16 + flake.Layer * 13)) % height - radius;
            var x = flake.X * Bounds.Width + Math.Sin(_seconds * 0.6 + flake.Sway) * (8 + flake.Layer * 5);
            context.DrawEllipse(FlakeBrushes[flake.Layer], null, new Point(x, y), radius, radius);
        }
    }

    private void DrawLights(DrawingContext context)
    {
        var previous = new Point(0, 0);
        for (var i = 1; previous.X < Bounds.Width; i++)
        {
            var next = new Point(i * LightSpacing, 0);
            var middle = new Point(next.X - LightSpacing / 2, 7);
            context.DrawLine(Wire, previous, middle);
            context.DrawLine(Wire, middle, next);
            var glow = 0.65 + 0.35 * Math.Sin(_seconds * 1.6 + i * 1.9);
            var color = LightColors[i % LightColors.Length];
            var bulb = middle + new Point(0, 3);
            context.DrawEllipse(new SolidColorBrush(color, glow * 0.25), null, bulb, 8, 8);
            context.DrawEllipse(new SolidColorBrush(color, glow), null, bulb, 3, 3.6);
            previous = next;
        }
    }

    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color)).ToImmutable();

    private readonly record struct Flake(double X, double Y, int Layer, double Sway);
}
