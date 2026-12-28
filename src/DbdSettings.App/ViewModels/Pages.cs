using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DbdSettings.App.Services;
using DbdSettings.Core;

namespace DbdSettings.App.ViewModels;

public abstract class PageViewModel(Localizer texts, string id) : ObservableObject
{
    public Localizer T { get; } = texts;
    public string Title { get; } = texts["nav_" + id];
    public Geometry? Icon { get; } = Application.Current?.FindResource("Icon." + id) as Geometry;

    public virtual void Refresh() { }
}

public sealed class SettingsPage(Localizer texts, string id, IReadOnlyList<RowViewModel> rows) : PageViewModel(texts, id)
{
    public IReadOnlyList<RowViewModel> Rows { get; } = rows;

    public override void Refresh()
    {
        foreach (var row in Rows)
            row.Refresh();
    }
}

public sealed partial class PresetCard(SettingsSession session, Localizer texts, GraphicsPreset preset) : ObservableObject
{
    public string Name { get; } = texts["preset_" + preset.Id];
    public string Hint { get; } = texts[$"preset_{preset.Id}_hint"];
    public string ActiveLabel { get; } = texts["active"];
    public Geometry? Icon { get; } = Application.Current?.FindResource("Icon.preset_" + preset.Id) as Geometry;
    public bool IsActive => preset.IsActive(session);
    public void Refresh() => OnPropertyChanged(string.Empty);

    [RelayCommand]
    private void Use() => session.ApplyPreset(preset);
}

public sealed class PresetsPage(SettingsSession session, Localizer texts) : PageViewModel(texts, "presets")
{
    public IReadOnlyList<PresetCard> Cards { get; } = [.. GraphicsPreset.All.Select(p => new PresetCard(session, texts, p))];

    public override void Refresh()
    {
        foreach (var card in Cards)
            card.Refresh();
    }
}

public sealed partial class BackupItem(BackupsPage page, Backup backup) : ObservableObject
{
    public Localizer T => page.T;
    public string Date { get; } = backup.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public string Time { get; } = backup.CreatedAt.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    [RelayCommand]
    private void Restore() => page.Main.RestoreBackup(backup);

    [RelayCommand]
    private void Delete() => page.Main.DeleteBackup(backup);
}

public sealed partial class BackupsPage(MainViewModel main, GameInstall install, Localizer texts) : PageViewModel(texts, "backups")
{
    public MainViewModel Main { get; } = main;

    public IReadOnlyList<BackupItem> Items => [.. Main.Backups.List(install).Select(b => new BackupItem(this, b))];

    public bool IsEmpty => Items.Count == 0;

    [RelayCommand]
    private void Create() => Main.CreateBackup();

    public void ReloadList() => OnPropertyChanged(string.Empty);
}

public sealed partial class AboutPage(MainViewModel main, AppHost host, Localizer texts) : PageViewModel(texts, "about")
{
    public MainViewModel Main { get; } = main;

    public string Version { get; } = "v" + host.Version;

    [RelayCommand]
    private void OpenRepository() => host.OpenUrl(host.RepositoryUrl);

    [RelayCommand]
    private void OpenDiscord() => host.OpenUrl("https://discord.com/invite/EY9uaqTS7Z");

    [RelayCommand]
    private void OpenAuthor() => host.OpenUrl("https://github.com/tenshi64");

    [RelayCommand]
    private void OpenRedesigner() => host.OpenUrl("https://github.com/hexjasur");
}
