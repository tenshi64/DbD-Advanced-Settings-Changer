using System.Diagnostics;
using System.Reflection;
using DbdSettings.Core;

namespace DbdSettings.App.Services;

/// <summary>Everything the app takes from the machine it runs on, so previews and tests can replace it.</summary>
public sealed class AppHost
{
    public required string LocalAppData { get; init; }
    public Version Version { get; init; } = Assembly.GetExecutingAssembly().GetName().Version is { } v ? new Version(v.Major, v.Minor, v.Build) : new Version(0, 0, 0);
    public string RepositoryUrl { get; init; } = Metadata("RepositoryUrl");
    public DateTime Today { get; init; } = DateTime.Today;
    public Func<bool> IsGameRunning { get; init; } = GameInstall.IsGameRunning;
    public Func<Task<Release?>>? FindUpdate { get; init; }
    public Action<string> OpenUrl { get; init; } = url => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    public string AppData => Path.Combine(LocalAppData, "DbD Settings Changer");

    public static AppHost ForThisMachine()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var host = new AppHost { LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) };
        return new AppHost
        {
            LocalAppData = host.LocalAppData,
            FindUpdate = () => UpdateChecker.FindNewerAsync(http, host.RepositoryUrl, host.Version),
        };
    }

    private static string Metadata(string key) =>
        Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == key).Value!;
}
