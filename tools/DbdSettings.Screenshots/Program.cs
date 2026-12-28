// Renders the real window with a sample config and saves the pictures the README uses:
//   dotnet run --project tools/DbdSettings.Screenshots -- screenshots
using Avalonia;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using DbdSettings.App;
using DbdSettings.App.Services;
using DbdSettings.App.ViewModels;
using DbdSettings.App.Views;
using DbdSettings.Core;

var output = Directory.CreateDirectory(args.FirstOrDefault() ?? "screenshots").FullName;
// The README shows the app without its New Year snow. SCREENSHOT_DATE=2026-12-31 shows it.
var today = DateTime.Parse(Environment.GetEnvironmentVariable("SCREENSHOT_DATE") ?? "2026-07-01", System.Globalization.CultureInfo.InvariantCulture);
var home = Directory.CreateTempSubdirectory("dbd-screenshots").FullName;

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHarfBuzz()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .WithInterFont()
    .SetupWithoutStarting();

try
{
    var empty = Open(home, out var emptyMain);
    Save(empty, "no-game");
    empty.Close();

    foreach (var client in (string[])["WindowsClient", "EGSClient"])
    {
        var folder = Directory.CreateDirectory(Path.Combine(home, "DeadByDaylight", "Saved", "Config", client)).FullName;
        File.WriteAllText(Path.Combine(folder, "GameUserSettings.ini"), Sample.Settings);
        File.WriteAllText(Path.Combine(folder, "Engine.ini"), "[Core.System]\nPaths=../../../Engine/Content\n");
    }

    var window = Open(home, out var main);
    string[] pages = ["graphics", "presets", "fps", "audio", "sensitivity", "game", "backups", "about"];
    for (var i = 0; i < pages.Length; i++)
    {
        main.SelectedPage = main.Pages[i];
        if (pages[i] == "fps")
            ((FrameCapRow)((SettingsPage)main.Pages[i]).Rows[0]).Choose(144);
        Save(window, pages[i]);
        main.DiscardCommand.Execute(null);
    }

    main.SelectedPage = main.Pages[6];
    main.RestoreBackup(main.Backups.List(main.SelectedInstall!)[0]);
    Save(window, "dialog");
    main.DismissDialogCommand.Execute(null);

    // Longest texts and the smallest window, to catch clipping. Not used by the README.
    main.SelectedLanguage = main.Languages.First(l => l.Code == (args.ElementAtOrDefault(1) ?? "uz"));
    (window.Width, window.Height) = (window.MinWidth, window.MinHeight);
    main.SelectedPage = main.Pages[args.Length > 2 ? int.Parse(args[2]) : 5];
    Save(window, "translated");
}
finally
{
    Directory.Delete(home, recursive: true);
}

MainWindow Open(string localAppData, out MainViewModel main)
{
    main = new MainViewModel(new AppHost { LocalAppData = localAppData, IsGameRunning = () => false, Today = today, OpenUrl = _ => { } })
    {
        NativeResolution = (1920, 1080),
    };
    main.SelectedLanguage = main.Languages.First(l => l.Code == "en");
    var window = new MainWindow { DataContext = main };
    window.Show();
    window.SetRenderScaling(double.Parse(Environment.GetEnvironmentVariable("SCREENSHOT_SCALE") ?? "2", System.Globalization.CultureInfo.InvariantCulture));
    return window;
}

void Save(MainWindow window, string name)
{
    for (var i = 0; i < 40; i++)
    {
        // Leaves out background work: the snow timer never runs dry.
        Dispatcher.UIThread.RunJobs(DispatcherPriority.Input);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Thread.Sleep(10);
    }
    window.CaptureRenderedFrame()!.Save(Path.Combine(output, name + ".png"), PngBitmapEncoderOptions.Default);
    Console.WriteLine(name);
}

internal static class Sample
{
    public const string Settings = """
        [ScalabilityGroups]
        sg.ResolutionQuality=100.000000
        sg.ViewDistanceQuality=3
        sg.AntiAliasingQuality=2
        sg.ShadowQuality=0
        sg.PostProcessQuality=1
        sg.TextureQuality=4
        sg.EffectsQuality=2
        sg.FoliageQuality=0
        sg.ShadingQuality=5
        sg.AnimationQuality=3
        sg.GlobalIlluminationQuality=1
        sg.ReflectionQuality=2
        sg.LandscapeQuality=3

        [/Script/DeadByDaylight.DBDGameUserSettings]
        ScreenRenderSize=100
        AntiAliasingMode=2
        FPSLimitMode=60
        FrameRateLimit=60.000000
        bUseVSync=False
        ResolutionSizeX=1920
        ResolutionSizeY=1080
        LastUserConfirmedResolutionSizeX=1920
        LastUserConfirmedResolutionSizeY=1080
        FullscreenMode=1
        LastConfirmedFullscreenMode=1
        PreferredFullscreenMode=1
        MainVolume=80
        MenuMusicVolume=35
        AudioQualityLevel=3
        UseHeadphones=True
        MuteOnFocusLost=True
        AllowCopyrightedMusic=False
        KillerMouseSensitivity=45
        KillerControllerSensitivity=60
        SurvivorMouseSensitivity=50
        SurvivorControllerSensitivity=70
        FieldOfView=87
        EnableFSR=True
        SharpnessValue=3.000000
        XeSSMode=0
        HudScaleFactor=100
        MenuScaleFactor=100
        SkillCheckScaleFactor=100
        Gamma=2.200000
        Language=en
        TerrorRadiusVisualFeedback=True
        SurvivorToggleInteractions=False
        KillerToggleInteractions=False
        SprintToCancel=True
        LegacyPrestigePortraits=False
        HapticsVibrationPS5=False
        """;
}
