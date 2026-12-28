using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DbdSettings.App.Services;
using DbdSettings.App.ViewModels;
using DbdSettings.App.Views;

namespace DbdSettings.Tests;

/// <summary>Runs the real window without a screen.</summary>
public sealed class AppTests : IClassFixture<AppTests.Ui>
{
    public sealed class Ui : IDisposable
    {
        public HeadlessUnitTestSession Session { get; } = HeadlessUnitTestSession.StartNew(typeof(Ui));

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App.App>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).WithInterFont();

        public void Dispose() => Session.Dispose();
    }

    private readonly Ui _ui;

    public AppTests(Ui ui) => _ui = ui;

    private Task Run(Action test) => _ui.Session.Dispatch(test, CancellationToken.None);

    private static MainWindow Open(string root, bool gameRuns = false, string today = "2026-07-01")
    {
        var main = new MainViewModel(new AppHost { LocalAppData = root, IsGameRunning = () => gameRuns, Today = DateTime.Parse(today, System.Globalization.CultureInfo.InvariantCulture) }) { NativeResolution = (1920, 1080) };
        main.SelectedLanguage = main.Languages.First(l => l.Code == "en");
        var window = new MainWindow { DataContext = main };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    [Fact]
    public Task Without_a_game_it_explains_itself_and_recovers_on_retry() => Run(() =>
    {
        using var game = new TempGame("SomethingElse");
        var main = (MainViewModel)Open(game.Root).DataContext!;
        Assert.True(main.HasNoInstall);
        Assert.False(main.HasDialog);
        Assert.Empty(main.Pages);

        var real = Path.Combine(game.Root, "DeadByDaylight", "Saved", "Config", "WindowsClient");
        Directory.CreateDirectory(real);
        File.WriteAllText(Path.Combine(real, "GameUserSettings.ini"), TempGame.Settings);
        main.DetectCommand.Execute(null);
        Assert.True(main.HasInstall);
        Assert.Equal(8, main.Pages.Count);
    });

    [Theory]
    [InlineData("2026-12-01", true)]
    [InlineData("2027-01-31", true)]
    [InlineData("2026-11-30", false)]
    [InlineData("2027-02-01", false)]
    public Task Snow_falls_only_around_New_Year(string today, bool snows) => Run(() =>
    {
        using var game = new TempGame();
        var winter = Open(game.Root, today: today).FindControl<WinterScene>("Winter")!;
        Assert.Equal(snows, winter.IsVisible);
        Assert.Equal(snows, winter.IsMoving);
    });

    [Fact]
    public Task Snow_can_be_turned_off_for_good() => Run(() =>
    {
        using var game = new TempGame();
        var window = Open(game.Root, today: "2026-12-31");
        var main = (MainViewModel)window.DataContext!;
        main.SelectedPage = main.Pages.OfType<AboutPage>().Single();
        Dispatcher.UIThread.RunJobs();
        window.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ToggleButton>().Single(b => b.Classes.Contains("switch")).IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(window.FindControl<WinterScene>("Winter")!.IsMoving);

        var next = (MainViewModel)Open(game.Root, today: "2026-12-31").DataContext!;
        Assert.False(next.ShowsSnow);
        next.IsSnowOn = true;
        var last = Open(game.Root, today: "2026-12-31");
        Assert.True(((MainViewModel)last.DataContext!).ShowsSnow);
        var button = last.FindControl<Avalonia.Controls.Primitives.ToggleButton>("SnowButton")!;
        var center = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), last)!.Value;
        last.MouseDown(center, MouseButton.Left);
        last.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.False(last.FindControl<WinterScene>("Winter")!.IsVisible);
    });

    [Fact]
    public Task Looking_at_out_of_range_settings_changes_nothing() => Run(() =>
    {
        using var game = new TempGame();
        File.WriteAllText(game.Install.SettingsPath, """
            sg.ResolutionQuality=950.000000
            sg.ShadowQuality=9
            ScreenRenderSize=0
            FieldOfView=300
            MainVolume=oops
            ResolutionSizeX=0
            ResolutionSizeY=99999
            FPSLimitMode=3
            bUseVSync=
            Language=xx
            """);
        var main = (MainViewModel)Open(game.Root).DataContext!;
        foreach (var page in main.Pages)
        {
            main.SelectedPage = page;
            Dispatcher.UIThread.RunJobs();
        }
        Assert.Empty(main.Changes);
    });

    [Fact]
    public Task Clicking_a_level_and_pressing_ctrl_s_saves_it() => Run(() =>
    {
        using var game = new TempGame();
        var window = Open(game.Root);
        var shadows = window.GetVisualDescendants().OfType<Button>()
            .First(b => b.DataContext is LevelOption { Name: "Awesome" }
                && b.GetVisualAncestors().OfType<Control>().Any(c => c.DataContext is LevelRow { Label: "Shadows" }));
        var center = shadows.TranslatePoint(new Point(shadows.Bounds.Width / 2, shadows.Bounds.Height / 2), window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Assert.Contains("sg.ShadowQuality=2", File.ReadAllText(game.Install.SettingsPath));

        window.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.Control);
        Assert.Contains("sg.ShadowQuality=5", File.ReadAllText(game.Install.SettingsPath));
    });

    [Fact]
    public Task Fractional_settings_keep_their_digits() => Run(() =>
    {
        using var game = new TempGame();
        File.AppendAllText(game.Install.SettingsPath, "\nGamma=3.200000\nSharpnessValue=0.850000\n");
        var main = (MainViewModel)Open(game.Root).DataContext!;
        var gamma = main.Pages.OfType<SettingsPage>().SelectMany(p => p.Rows).OfType<NumberRow>().Single(r => r.Label == "Gamma");
        Assert.Equal(3.2m, gamma.Value);
        Assert.Equal(0.85m, main.Pages.OfType<SettingsPage>().SelectMany(p => p.Rows).OfType<NumberRow>().Single(r => r.Label == "FSR sharpness").Value);
        Assert.Empty(main.Changes);

        gamma.Value = 2.5m;
        main.ApplyCommand.Execute(null);
        Assert.Contains("Gamma=2.500000", File.ReadAllText(game.Install.SettingsPath));
    });

    [Fact]
    public Task A_running_game_is_warned_about_before_saving() => Run(() =>
    {
        using var game = new TempGame();
        var main = (MainViewModel)Open(game.Root, gameRuns: true).DataContext!;
        ((PresetsPage)main.Pages[1]).Cards[2].UseCommand.Execute(null);
        main.ApplyCommand.Execute(null);
        Assert.True(main.HasDialog);
        Assert.Equal(TempGame.Settings, File.ReadAllText(game.Install.SettingsPath));

        main.ConfirmDialogCommand.Execute(null);
        Assert.Contains("sg.ShadowQuality=5", File.ReadAllText(game.Install.SettingsPath));
        Assert.False(main.HasChanges);
    });

    [Fact]
    public Task Closing_with_unsaved_changes_asks_first() => Run(() =>
    {
        using var game = new TempGame();
        var window = Open(game.Root);
        var main = (MainViewModel)window.DataContext!;
        ((PresetsPage)main.Pages[1]).Cards[2].UseCommand.Execute(null);
        window.Close();
        Assert.True(window.IsVisible);
        main.ConfirmDialogCommand.Execute(null);
        Assert.False(window.IsVisible);
    });

    [Fact]
    public Task Every_language_has_every_text_and_keeps_pending_edits() => Run(() =>
    {
        using var game = new TempGame();
        var main = (MainViewModel)Open(game.Root).DataContext!;
        ((PresetsPage)main.Pages[1]).Cards[2].UseCommand.Execute(null);
        var pending = main.Changes.Count;
        foreach (var language in main.Languages)
        {
            main.SelectedLanguage = language;
            Assert.Equal(pending, main.Changes.Count);
        }

        var folder = new Uri("avares://DbD Settings Changer/Assets/Lang/");
        HashSet<string> Keys(string code)
        {
            using var stream = Avalonia.Platform.AssetLoader.Open(new Uri(folder, code + ".json"));
            return [.. System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!.Keys];
        }
        Assert.All(main.Languages, l => Assert.Equal(Keys("en").Order(), Keys(l.Code).Order()));
    });
}
