using System.Diagnostics;

namespace DbdSettings.Core;

/// <summary>The config folder of one store version of the game.</summary>
public sealed record GameInstall(string Id, string Name, string ConfigFolder)
{
    public string SettingsPath => Path.Combine(ConfigFolder, "GameUserSettings.ini");
    public string EnginePath => Path.Combine(ConfigFolder, "Engine.ini");

    /// <summary>Finds every version that has written its settings at least once.</summary>
    public static IReadOnlyList<GameInstall> Detect(string localAppData)
    {
        var root = Path.Combine(localAppData, "DeadByDaylight", "Saved", "Config");
        GameInstall[] known =
        [
            new("Steam", "Steam", Path.Combine(root, "WindowsClient")),
            new("Epic", "Epic Games Store", Path.Combine(root, "EGSClient")),
            new("Microsoft", "Microsoft Store", Path.Combine(root, "WinGDKClient")),
        ];
        return known.Where(i => File.Exists(i.SettingsPath)).ToList();
    }

    public static bool IsGameRunning()
    {
        var processes = Process.GetProcesses();
        try
        {
            return processes.Any(p => p.ProcessName.StartsWith("DeadByDaylight", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }
}
