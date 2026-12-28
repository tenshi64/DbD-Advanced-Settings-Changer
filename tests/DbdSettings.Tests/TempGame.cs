using DbdSettings.Core;

namespace DbdSettings.Tests;

/// <summary>A throwaway LocalAppData folder with the config of one or more store versions.</summary>
public sealed class TempGame : IDisposable
{
    public const string Settings = """
        [ScalabilityGroups]
        sg.ResolutionQuality=100.000000
        sg.ShadowQuality=2
        sg.AntiAliasingQuality=3

        [/Script/DeadByDaylight.DBDGameUserSettings]
        ScreenRenderSize=100
        FPSLimitMode=60
        FrameRateLimit=0.000000
        ResolutionSizeX=1920
        ResolutionSizeY=1080
        LastUserConfirmedResolutionSizeX=1920
        LastUserConfirmedResolutionSizeY=1080
        FullscreenMode=1
        Language=en
        AudioLanguage=pl
        bUseVSync=True
        """;

    public TempGame(params string[] clients)
    {
        foreach (var client in clients.Length > 0 ? clients : ["WindowsClient"])
        {
            var folder = Path.Combine(Root, "DeadByDaylight", "Saved", "Config", client);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "GameUserSettings.ini"), Settings);
            File.WriteAllText(Path.Combine(folder, "Engine.ini"), "[Core.System]\nPaths=../../../Engine/Content\n");
        }
    }

    public string Root { get; } = Directory.CreateTempSubdirectory("dbd-tests").FullName;

    public string AppData => Path.Combine(Root, "DbD Settings Changer");

    public IReadOnlyList<GameInstall> Installs => GameInstall.Detect(Root);

    public GameInstall Install => Installs[0];

    public void Dispose()
    {
        foreach (var file in Directory.GetFiles(Root, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(Root, recursive: true);
    }
}
