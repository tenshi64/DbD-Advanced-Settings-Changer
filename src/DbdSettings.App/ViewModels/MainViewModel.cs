using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DbdSettings.App.Services;
using DbdSettings.Core;

namespace DbdSettings.App.ViewModels;

/// <summary>A question or a message shown over the window. Without a confirm label it only informs.</summary>
public sealed record DialogViewModel(string Title, string Message, string? Confirm, string Dismiss, Action? OnConfirm);

public sealed partial class MainViewModel : ObservableObject
{
    private readonly AppHost _host;
    private readonly LanguageStore _languages;
    private readonly WinterMood _winter;
    private readonly Dictionary<string, SettingsSession> _sessions = [];
    private Release? _update;

    public MainViewModel(AppHost host)
    {
        _host = host;
        _languages = new LanguageStore(host.AppData);
        _winter = new WinterMood(host.AppData);
        IsSnowOn = _winter.IsOn;
        Backups = new BackupStore(host.AppData);
        T = new Localizer(_languages.Read());
        Detect();
    }

    /// <summary>Raised once the player agreed to close the window without saving.</summary>
    public event Action? CloseConfirmed;

    public BackupStore Backups { get; }

    public string Version => "v" + _host.Version;

    public (int Width, int Height)? NativeResolution { get; set; }

    [ObservableProperty]
    public partial Localizer T { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<GameInstall> Installs { get; private set; } = [];

    [ObservableProperty]
    public partial GameInstall? SelectedInstall { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<PageViewModel> Pages { get; private set; } = [];

    [ObservableProperty]
    public partial PageViewModel? SelectedPage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDialog))]
    public partial DialogViewModel? Dialog { get; private set; }

    [ObservableProperty]
    public partial bool JustSaved { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdate))]
    public partial string? UpdateVersion { get; private set; }

    /// <summary>The player's choice. The snow itself only falls in the New Year months.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsSnow))]
    public partial bool IsSnowOn { get; set; }

    public bool IsWinter => WinterMood.IsSeason(_host.Today);
    public bool ShowsSnow => IsSnowOn && IsWinter;

    public bool HasDialog => Dialog is not null;
    public bool HasUpdate => UpdateVersion is not null;
    public bool HasInstall => Session is not null;
    public bool HasNoInstall => Session is null;
    public bool IsConfigEmpty => Session?.IsEmpty == true;
    public IReadOnlyList<IniChange> Changes => Session?.Changes ?? [];
    public bool HasChanges => Changes.Count > 0;

    public IReadOnlyList<Language> Languages => Localizer.Languages;

    public Language SelectedLanguage
    {
        get => Languages.First(l => l.Code == T.Code);
        set
        {
            if (value is null || value.Code == T.Code)
                return;
            _languages.Write(value.Code);
            T = new Localizer(value.Code);
            BuildPages();
            OnPropertyChanged();
        }
    }

    private SettingsSession? Session => SelectedInstall is { } install ? _sessions.GetValueOrDefault(install.Id) : null;

    public async Task CheckForUpdateAsync()
    {
        _update = _host.FindUpdate is { } find ? await find() : null;
        UpdateVersion = _update is null ? null : "v" + _update.Version;
    }

    /// <summary>Returns true when the window may close now, otherwise asks first.</summary>
    public bool RequestClose()
    {
        var pending = Installs
            .Select(i => (i.Name, Count: _sessions.GetValueOrDefault(i.Id)?.Changes.Count ?? 0))
            .Where(x => x.Count > 0)
            .ToList();
        if (pending.Count == 0)
            return true;
        Dialog = new DialogViewModel(
            T["changes"], string.Join("\n", pending.Select(p => $"{p.Name}: {p.Count}")), T["discard"], T["cancel"], () => CloseConfirmed?.Invoke());
        return false;
    }

    public void CreateBackup() => TouchFiles(() =>
    {
        Backups.Create(SelectedInstall!, DateTime.Now);
        ReloadBackups();
    });

    public void RestoreBackup(Backup backup) =>
        Dialog = new DialogViewModel(T["restore"], T["restore_question"], T["restore"], T["cancel"], () => WarnIfGameRuns(() =>
        {
            Backups.Restore(SelectedInstall!, backup, DateTime.Now);
            Session!.Reload();
            BuildPages();
        }));

    public void DeleteBackup(Backup backup) =>
        Dialog = new DialogViewModel(T["delete"], T["delete_question"], T["delete"], T["cancel"], () => TouchFiles(() =>
        {
            Backups.Delete(backup);
            ReloadBackups();
        }));

    [RelayCommand]
    private void Detect()
    {
        SelectedInstall = null;
        _sessions.Clear();
        Installs = GameInstall.Detect(_host.LocalAppData);
        foreach (var install in Installs)
            TouchFiles(() => Backups.EnsureFirstBackup(install, Installs.Count == 1, DateTime.Now));
        SelectedInstall = Installs.Count > 0 ? Installs[0] : null;
    }

    [RelayCommand]
    private void Apply()
    {
        if (Session is not { } session || !HasChanges || HasDialog)
            return;
        WarnIfGameRuns(() =>
        {
            session.Apply();
            _ = FlashSavedAsync();
        });
    }

    [RelayCommand]
    private void Discard() => TouchFiles(() => Session?.Reload());

    [RelayCommand]
    private void ConfirmDialog()
    {
        var action = Dialog?.OnConfirm;
        Dialog = null;
        action?.Invoke();
    }

    [RelayCommand]
    private void DismissDialog() => Dialog = null;

    [RelayCommand]
    private void OpenUpdate()
    {
        if (_update is not null)
            _host.OpenUrl(_update.Url);
    }

    partial void OnIsSnowOnChanged(bool value) => _winter.Set(value);

    partial void OnSelectedInstallChanged(GameInstall? value)
    {
        if (value is not null && !_sessions.ContainsKey(value.Id))
        {
            TouchFiles(() =>
            {
                var session = new SettingsSession(value);
                session.Changed += OnSessionChanged;
                _sessions[value.Id] = session;
            });
        }
        BuildPages();
    }

    private void OnSessionChanged()
    {
        foreach (var page in Pages)
            page.Refresh();
        NotifySession();
    }

    private void NotifySession()
    {
        OnPropertyChanged(nameof(HasInstall));
        OnPropertyChanged(nameof(HasNoInstall));
        OnPropertyChanged(nameof(IsConfigEmpty));
        OnPropertyChanged(nameof(Changes));
        OnPropertyChanged(nameof(HasChanges));
    }

    private void BuildPages()
    {
        var index = SelectedPage is null ? 0 : Math.Max(0, Pages.ToList().IndexOf(SelectedPage));
        Pages = Session is { } session && SelectedInstall is { } install ? CreatePages(session, install) : [];
        SelectedPage = Pages.ElementAtOrDefault(index);
        NotifySession();
    }

    private IReadOnlyList<PageViewModel> CreatePages(SettingsSession s, GameInstall install) =>
    [
        new SettingsPage(T, "graphics",
        [
            new NumberRow(s, T["resolution_3d"], "sg.ResolutionQuality", 1, 999, 200, "%", isDecimal: true) { Hint = T.Hint("resolution_3d") },
            Level("view_distance", "sg.ViewDistanceQuality"),
            new LevelRow(s, T, T["anti_aliasing"], "sg.AntiAliasingQuality", canDisable: true),
            Level("shadows", "sg.ShadowQuality"),
            Level("global_illumination", "sg.GlobalIlluminationQuality"),
            Level("reflections", "sg.ReflectionQuality"),
            Level("post_processing", "sg.PostProcessQuality"),
            Level("textures", "sg.TextureQuality"),
            Level("effects", "sg.EffectsQuality"),
            Level("foliage", "sg.FoliageQuality"),
            Level("landscape", "sg.LandscapeQuality"),
            Level("shading", "sg.ShadingQuality"),
            Level("animations", "sg.AnimationQuality"),
            Toggle("fsr", "EnableFSR"),
            new NumberRow(s, T["fsr_sharpness"], "SharpnessValue", 0, 100, 10, "", isDecimal: true, decimals: 2),
            new NumberRow(s, T["xess_mode"], "XeSSMode", 0, 10, 6, "") { Hint = T.Hint("xess_mode") },
        ]),
        new PresetsPage(s, T),
        new SettingsPage(T, "fps", [new FrameCapRow(s, T), Toggle("vsync", "bUseVSync")]),
        new SettingsPage(T, "audio",
        [
            new NumberRow(s, T["main_volume"], "MainVolume", 0, 200, 200, "%"),
            new NumberRow(s, T["menu_music"], "MenuMusicVolume", 0, 200, 200, "%"),
            Level("audio_quality", "AudioQualityLevel"),
            Toggle("headphones", "UseHeadphones"),
            Toggle("mute_focus_lost", "MuteOnFocusLost"),
            Toggle("copyrighted_music", "AllowCopyrightedMusic"),
        ]),
        new SettingsPage(T, "sensitivity",
        [
            new NumberRow(s, T["killer_mouse"], "KillerMouseSensitivity", 1, 1000, 200, "%"),
            new NumberRow(s, T["killer_controller"], "KillerControllerSensitivity", 1, 1000, 200, "%"),
            new NumberRow(s, T["survivor_mouse"], "SurvivorMouseSensitivity", 1, 1000, 200, "%"),
            new NumberRow(s, T["survivor_controller"], "SurvivorControllerSensitivity", 1, 1000, 200, "%"),
        ]),
        new SettingsPage(T, "game",
        [
            new ResolutionRow(s, T, () => NativeResolution),
            new NumberRow(s, T["resolution_2d"], "ScreenRenderSize", 1, 300, 200, "%"),
            new NumberRow(s, T["fov"], "FieldOfView", 1, 300, 150, "°"),
            new NumberRow(s, T["hud_scale"], "HudScaleFactor", 10, 300, 150, "%"),
            new NumberRow(s, T["menu_scale"], "MenuScaleFactor", 10, 300, 150, "%"),
            new NumberRow(s, T["skill_check_scale"], "SkillCheckScaleFactor", 10, 300, 150, "%"),
            new NumberRow(s, T["gamma"], "Gamma", 1, 5, 5, "", isDecimal: true, decimals: 1),
            new GameLanguageRow(s, T["game_language"]),
            Toggle("heart_icon", "TerrorRadiusVisualFeedback"),
            Toggle("survivor_toggle", "SurvivorToggleInteractions"),
            Toggle("killer_toggle", "KillerToggleInteractions"),
            Toggle("sprint_to_cancel", "SprintToCancel"),
            Toggle("legacy_prestige", "LegacyPrestigePortraits"),
            Toggle("haptics", "HapticsVibrationPS5"),
        ]),
        new BackupsPage(this, install, T),
        new AboutPage(this, _host, T),
    ];

    private LevelRow Level(string label, string key) => new(Session!, T, T[label], key);

    private ToggleRow Toggle(string label, string key) => new(Session!, T[label], key) { Hint = T.Hint(label) };

    private void ReloadBackups()
    {
        foreach (var page in Pages.OfType<BackupsPage>())
            page.ReloadList();
    }

    private void WarnIfGameRuns(Action action)
    {
        if (_host.IsGameRunning())
            Dialog = new DialogViewModel(T["game_running_title"], T["game_running"], T["continue_anyway"], T["cancel"], () => TouchFiles(action));
        else
            TouchFiles(action);
    }

    private void TouchFiles(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Dialog = new DialogViewModel(T["file_error"], e.Message, null, "OK", null);
        }
    }

    private async Task FlashSavedAsync()
    {
        JustSaved = true;
        await Task.Delay(TimeSpan.FromSeconds(2));
        await Dispatcher.UIThread.InvokeAsync(() => JustSaved = false);
    }
}
