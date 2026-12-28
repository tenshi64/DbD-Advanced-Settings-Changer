using System.Globalization;

namespace DbdSettings.Core;

/// <summary>
/// Pending edits to one version of the game. Nothing reaches the disk until <see cref="Apply"/>, which
/// replays the edits on freshly read files so that anything the game wrote in the meantime survives.
/// </summary>
public sealed class SettingsSession
{
    private const string EngineSection = "/script/engine.engine";
    private const string RendererSection = "/script/engine.renderersettings";
    private const string AntiAliasingKey = "r.DefaultFeature.AntiAliasing";

    // Version 4 wrote these keys under the wrong headers, where the game ignored them.
    private const string LegacyEngineSection = "/script/ReadEngine.ReadEngine";
    private const string LegacyRendererSection = "/Script/Engine.GarbageCollectionSettings";

    private readonly Dictionary<string, Action<IniDocument, IniDocument>> _edits = [];
    private IniDocument _savedSettings = null!;
    private IniDocument _savedEngine = null!;
    private IniDocument _settings = null!;
    private IniDocument _engine = null!;

    public SettingsSession(GameInstall install)
    {
        Install = install;
        Reload();
    }

    public event Action? Changed;

    public GameInstall Install { get; }

    public bool IsEmpty => _savedSettings.IsEmpty;

    public IReadOnlyList<IniChange> Changes =>
        [.. IniDocument.Diff(_savedSettings, _settings), .. IniDocument.Diff(_savedEngine, _engine)];

    public string? Get(string key) => _settings.Get(key);

    public double? GetNumber(string key) =>
        double.TryParse(Get(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        && double.IsFinite(value) && Math.Abs(value) < int.MaxValue
            ? value
            : null;

    public int? GetInt(string key) => GetNumber(key) is { } value ? (int)Math.Round(value) : null;

    /// <summary>Changes a key of GameUserSettings.ini. Keys this version of the game lacks are left out.</summary>
    public void Set(string key, string value) => Edit(key, (settings, _) => settings.Replace(key, value));

    /// <summary>The frame cap in force, or null when the game's own default applies.</summary>
    public int? FrameCap
    {
        get
        {
            var mode = GetInt("FPSLimitMode") ?? 0;
            if (mode > 0)
                return mode;
            return int.TryParse(_engine.Get("MaxSmoothedFrameRate", EngineSection), out var max) && max > 0 ? max : null;
        }
    }

    /// <summary>Sets a frame cap, or returns to the game's default when null.</summary>
    public void SetFrameCap(int? fps) => Edit("FrameCap", (settings, engine) =>
    {
        settings.Replace("FrameRateLimit", Decimal(fps ?? 0));
        settings.Replace("FPSLimitMode", (fps ?? 0).ToString(CultureInfo.InvariantCulture));

        foreach (var section in (string[])[EngineSection, LegacyEngineSection])
        {
            foreach (var key in (string[])["bSmoothFrameRate", "MinSmoothedFrameRate", "MaxSmoothedFrameRate"])
                engine.Remove(key, section);
            engine.RemoveSectionIfEmpty(section);
        }

        // The game's own setting stops at 120, so higher caps need the engine's limits raised too.
        if (fps >= 120)
        {
            engine.Set(EngineSection, "bSmoothFrameRate", "False");
            engine.Set(EngineSection, "MinSmoothedFrameRate", "1");
            engine.Set(EngineSection, "MaxSmoothedFrameRate", fps.Value.ToString(CultureInfo.InvariantCulture));
        }
    });

    public void SetResolution(int width, int height, bool isNative)
    {
        // A custom resolution only takes effect in exclusive fullscreen (0); the native one runs borderless (1).
        var mode = isNative ? "1" : "0";
        Set("ResolutionSizeX", width.ToString(CultureInfo.InvariantCulture));
        Set("ResolutionSizeY", height.ToString(CultureInfo.InvariantCulture));
        Set("LastUserConfirmedResolutionSizeX", width.ToString(CultureInfo.InvariantCulture));
        Set("LastUserConfirmedResolutionSizeY", height.ToString(CultureInfo.InvariantCulture));
        Set("FullscreenMode", mode);
        Set("LastConfirmedFullscreenMode", mode);
        Set("PreferredFullscreenMode", mode);
    }

    public void ApplyPreset(GraphicsPreset preset)
    {
        foreach (var (key, value) in preset.Values)
            Set(key, value);

        Edit("EngineAntiAliasing", (_, engine) =>
        {
            foreach (var section in (string[])[RendererSection, LegacyRendererSection])
            {
                engine.Remove(AntiAliasingKey, section);
                engine.RemoveSectionIfEmpty(section);
            }
            if (preset.DisablesAntiAliasing)
                engine.Set(RendererSection, AntiAliasingKey, "0");
        });
    }

    public void Apply()
    {
        var settings = IniDocument.Load(Install.SettingsPath);
        var engine = IniDocument.Load(Install.EnginePath);
        var settingsBefore = settings.ToString();
        var engineBefore = engine.ToString();

        foreach (var edit in _edits.Values)
            edit(settings, engine);

        if (settings.ToString() != settingsBefore)
            SafeFile.Save(Install.SettingsPath, settings);
        if (engine.ToString() != engineBefore)
            SafeFile.Save(Install.EnginePath, engine);
        Reload();
    }

    /// <summary>Drops pending edits and reads the files again.</summary>
    public void Reload()
    {
        _savedSettings = IniDocument.Load(Install.SettingsPath);
        _savedEngine = IniDocument.Load(Install.EnginePath);
        _settings = _savedSettings.Clone();
        _engine = _savedEngine.Clone();
        _edits.Clear();
        Changed?.Invoke();
    }

    public static string Decimal(int value) => value.ToString(CultureInfo.InvariantCulture) + ".000000";

    private void Edit(string id, Action<IniDocument, IniDocument> edit)
    {
        // Re-adding moves the edit to the end, so the latest one wins when they are replayed.
        _edits.Remove(id);
        _edits.Add(id, edit);
        edit(_settings, _engine);
        Changed?.Invoke();
    }
}
