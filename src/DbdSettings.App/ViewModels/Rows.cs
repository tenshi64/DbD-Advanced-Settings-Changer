using System.Globalization;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DbdSettings.App.Services;
using DbdSettings.Core;

namespace DbdSettings.App.ViewModels;

/// <summary>One setting on a page. It holds no state of its own: values always come from the session.</summary>
public abstract class RowViewModel(SettingsSession session, string label) : ObservableObject
{
    protected SettingsSession Session { get; } = session;

    public string Label { get; } = label;

    /// <summary>What the setting does, when its name does not say enough.</summary>
    public string? Hint { get; init; }

    public abstract bool IsAvailable { get; }

    /// <summary>Re-reads every value after the session changed.</summary>
    public virtual void Refresh() => OnPropertyChanged(string.Empty);
}

public sealed partial class LevelOption(LevelRow row, string name, int? level, IBrush brush) : ObservableObject
{
    public string Name { get; } = name;
    public IBrush Brush { get; } = brush;
    public bool IsSelected => row.IsSelected(level);
    public void Refresh() => OnPropertyChanged(string.Empty);

    [RelayCommand]
    private void Select() => row.Select(level);
}

/// <summary>A quality from 0 to 5, coloured like the item rarities of the game.</summary>
public sealed class LevelRow : RowViewModel
{
    private const string AntiAliasingMode = "AntiAliasingMode";
    private static readonly IBrush[] Rarities =
        [.. new[] { "#8F6B4A", "#4E9A3B", "#3E74C9", "#8E44C0", "#D8307F", "#E5202B" }.Select(c => new SolidColorBrush(Color.Parse(c)))];

    private readonly string _key;
    private readonly bool _canDisable;

    public LevelRow(SettingsSession session, Localizer texts, string label, string key, bool canDisable = false)
        : base(session, label)
    {
        _key = key;
        _canDisable = canDisable && session.Get(AntiAliasingMode) is not null;
        Options = [.. Enumerable.Range(0, 6).Select(i => new LevelOption(this, texts[$"level_{i}"], i, Rarities[i]))];
        if (_canDisable)
            Options = [new LevelOption(this, texts["disable"], null, new SolidColorBrush(Color.Parse("#55505A"))), .. Options];
    }

    public IReadOnlyList<LevelOption> Options { get; }

    public override bool IsAvailable => Session.Get(_key) is not null;

    private bool IsDisabled => _canDisable && Session.GetInt(AntiAliasingMode) == 0;

    public bool IsSelected(int? level) => level is null ? IsDisabled : !IsDisabled && Session.GetInt(_key) == level;

    public void Select(int? level)
    {
        Session.Set(_key, (level ?? 0).ToString(CultureInfo.InvariantCulture));
        if (_canDisable)
            Session.Set(AntiAliasingMode, level is null ? "0" : "2");
    }

    public override void Refresh()
    {
        base.Refresh();
        foreach (var option in Options)
            option.Refresh();
    }
}

/// <summary>A number with a slider for the usual range and a box that accepts the full one.</summary>
public sealed class NumberRow(
    SettingsSession session, string label, string key, int min, int max, int sliderMax, string unit,
    bool isDecimal = false, int decimals = 0)
    : RowViewModel(session, label)
{
    public int Min { get; } = min;
    public int Max { get; } = max;
    public int SliderMax { get; } = sliderMax;
    public string Unit { get; } = unit;
    public decimal Step => new(1, 0, 0, false, (byte)decimals);
    public string Format => decimals == 0 ? "0" : "0." + new string('0', decimals);

    public override bool IsAvailable => Session.Get(key) is not null;

    public decimal? Value
    {
        get => Session.GetNumber(key) is { } value ? Math.Clamp(Math.Round((decimal)value, decimals), Min, Max) : Min;
        set
        {
            if (value is not { } number || !IsAvailable || number == Value)
                return;
            var rounded = Math.Round(number, decimals);
            // Unreal writes its fractional settings with six digits after the point.
            Session.Set(key, rounded.ToString(isDecimal ? "F6" : "F0", CultureInfo.InvariantCulture));
        }
    }

    public double SliderValue
    {
        get => Math.Min((double)Value!, SliderMax);
        set
        {
            // The slider reports back the clamped value of an out-of-range setting: that is not an edit.
            var rounded = Math.Round(value, decimals);
            if (rounded != SliderValue)
                Value = (decimal)rounded;
        }
    }
}

public sealed class ToggleRow(SettingsSession session, string label, string key) : RowViewModel(session, label)
{
    public override bool IsAvailable => Session.Get(key) is not null;

    public bool IsOn
    {
        get => string.Equals(Session.Get(key), "True", StringComparison.OrdinalIgnoreCase);
        set
        {
            if (value != IsOn)
                Session.Set(key, value ? "True" : "False");
        }
    }
}

public sealed class GameLanguageRow(SettingsSession session, string label) : RowViewModel(session, label)
{
    private const string Key = "Language";

    public IReadOnlyList<Language> Languages { get; } =
    [
        new("de", "Deutsch"), new("en", "English"), new("es", "Español"), new("es-MX", "Español (México)"),
        new("fr", "Français"), new("it", "Italiano"), new("pl", "Polski"), new("pt-BR", "Português (Brasil)"),
        new("tr", "Türkçe"), new("ru", "Русский"), new("th", "ไทย"), new("zh-Hans", "中文 (简体)"),
        new("zh-Hant", "中文 (繁體)"), new("ja", "日本語"), new("ko", "한국어"),
    ];

    public override bool IsAvailable => Session.Get(Key) is not null;

    public Language? Selected
    {
        get => Languages.FirstOrDefault(l => string.Equals(l.Code, Session.Get(Key), StringComparison.OrdinalIgnoreCase));
        set
        {
            if (value is not null && value != Selected)
                Session.Set(Key, value.Code);
        }
    }
}

public sealed partial class ResolutionRow(SettingsSession session, Localizer texts, Func<(int Width, int Height)?> native)
    : RowViewModel(session, texts["resolution"])
{
    public const decimal MinSize = 100;
    public const decimal MaxWidth = 15360;
    public const decimal MaxHeight = 8640;

    public string WidthLabel { get; } = texts["width"];
    public string HeightLabel { get; } = texts["height"];
    public string NativeLabel { get; } = texts["native"];

    public override bool IsAvailable => Session.Get("ResolutionSizeX") is not null && Session.Get("ResolutionSizeY") is not null;

    public decimal? Width
    {
        get => Math.Clamp(Session.GetInt("ResolutionSizeX") ?? MinSize, MinSize, MaxWidth);
        set => Change(value, Height, value != Width);
    }

    public decimal? Height
    {
        get => Math.Clamp(Session.GetInt("ResolutionSizeY") ?? MinSize, MinSize, MaxHeight);
        set => Change(Width, value, value != Height);
    }

    [RelayCommand]
    private void UseNative()
    {
        if (native() is { } screen)
            Session.SetResolution(screen.Width, screen.Height, isNative: true);
    }

    private void Change(decimal? width, decimal? height, bool changed)
    {
        if (changed && IsAvailable && width is { } w && height is { } h)
            Session.SetResolution((int)w, (int)h, isNative: native() == ((int)w, (int)h));
    }
}

public sealed partial class FpsChip(FrameCapRow row, string name, int? fps) : ObservableObject
{
    public string Name { get; } = name;
    public bool IsSelected => row.Cap == fps;
    public void Refresh() => OnPropertyChanged(string.Empty);

    [RelayCommand]
    private void Select() => row.Choose(fps);
}

public sealed class FrameCapRow : RowViewModel
{
    private static readonly int[] Supported = [30, 59, 60, 90, 120];
    private const int Fallback = 60;
    public const decimal Min = 5;
    public const decimal Max = 999;

    public FrameCapRow(SettingsSession session, Localizer texts) : base(session, texts["fps_cap"])
    {
        Note = texts["fps_note"];
        Chips =
        [
            new FpsChip(this, texts["game_default"], null),
            .. new[] { 30, 60, 90, 120, 144, 165, 240 }.Select(fps => new FpsChip(this, fps.ToString(CultureInfo.InvariantCulture), fps)),
        ];
    }

    public string Note { get; }
    public IReadOnlyList<FpsChip> Chips { get; }

    public override bool IsAvailable => Session.Get("FPSLimitMode") is not null || Session.Get("FrameRateLimit") is not null;

    public int? Cap => Session.FrameCap;

    public bool IsUnofficial => Cap is { } cap && !Supported.Contains(cap);

    public string Display => Cap?.ToString(CultureInfo.InvariantCulture) ?? "–";

    public decimal? Value
    {
        get => Math.Clamp(Cap ?? Fallback, Min, Max);
        set
        {
            if (value is { } fps && IsAvailable && fps != Value)
                Choose((int)fps);
        }
    }

    public void Choose(int? fps)
    {
        Session.SetFrameCap(fps);
        // V-Sync would hold the game at the monitor's refresh rate whatever the cap says.
        Session.Set("bUseVSync", fps is null ? "True" : "False");
    }

    public override void Refresh()
    {
        base.Refresh();
        foreach (var chip in Chips)
            chip.Refresh();
    }
}
