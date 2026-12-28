using DbdSettings.Core;

namespace DbdSettings.Tests;

public class BackupAndUpdateTests
{
    private static readonly DateTime Now = new(2026, 1, 2, 3, 4, 5);

    [Fact]
    public void Each_store_version_has_its_own_backups()
    {
        using var game = new TempGame("WindowsClient", "EGSClient");
        var store = new BackupStore(game.AppData);
        store.Create(game.Installs[0], Now);
        Assert.Single(store.List(game.Installs[0]));
        Assert.Empty(store.List(game.Installs[1]));
    }

    [Fact]
    public void Restore_brings_files_back_and_saves_the_current_ones_first()
    {
        using var game = new TempGame();
        var store = new BackupStore(game.AppData);
        var backup = store.Create(game.Install, Now);
        File.WriteAllText(game.Install.SettingsPath, "changed=1");

        store.Restore(game.Install, backup, Now.AddMinutes(1));

        Assert.Equal(TempGame.Settings, File.ReadAllText(game.Install.SettingsPath));
        var safety = store.List(game.Install)[0];
        Assert.Equal("changed=1", File.ReadAllText(Path.Combine(safety.Folder, "GameUserSettings.ini")));
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    public void Version_4_backup_is_imported_only_when_its_origin_is_certain(bool onlyInstall, int expected)
    {
        using var game = new TempGame();
        var legacy = Path.Combine(game.AppData, "Data", "Configs", "Autosave");
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "UsSet.ini"), "old=1");

        var store = new BackupStore(game.AppData);
        store.EnsureFirstBackup(game.Install, onlyInstall, Now);
        store.EnsureFirstBackup(game.Install, onlyInstall, Now.AddDays(1));
        Assert.Equal(expected, store.List(game.Install).Count);
    }

    [Fact]
    public void No_game_means_no_installs()
    {
        using var game = new TempGame("SomethingElse");
        Assert.Empty(game.Installs);
    }

    [Theory]
    [InlineData("v5.1.0", "https://github.com/o/r/releases/tag/v5.1.0", true)]
    [InlineData("v5.1.0", "https://evil.example/releases/", false)]
    [InlineData("v5.1.0", "https://github.com/o/r-fake/releases/tag/v5.1.0", false)]
    [InlineData("nightly", "https://github.com/o/r/releases/tag/nightly", false)]
    public void Release_links_must_belong_to_the_repository(string tag, string url, bool accepted)
    {
        var json = $$"""{"tag_name":"{{tag}}","html_url":"{{url}}"}""";
        Assert.Equal(accepted, UpdateChecker.Parse(json, "https://github.com/o/r") is not null);
    }
}
