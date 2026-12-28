using DbdSettings.Core;

namespace DbdSettings.Tests;

public sealed class SettingsSessionTests : IDisposable
{
    private readonly TempGame _game = new();
    private readonly SettingsSession _session;

    public SettingsSessionTests() => _session = new SettingsSession(_game.Install);

    public void Dispose() => _game.Dispose();

    private string Settings => File.ReadAllText(_game.Install.SettingsPath);
    private string Engine => File.ReadAllText(_game.Install.EnginePath);

    [Fact]
    public void Nothing_is_written_before_apply()
    {
        _session.Set("sg.ShadowQuality", "5");
        Assert.Equal(TempGame.Settings, Settings);
        Assert.Equal("5", Assert.Single(_session.Changes).NewValue);

        _session.Apply();
        Assert.Contains("sg.ShadowQuality=5", Settings);
        Assert.Empty(_session.Changes);
    }

    [Fact]
    public void Setting_a_value_back_leaves_no_change()
    {
        _session.Set("sg.ShadowQuality", "5");
        _session.Set("sg.ShadowQuality", "2");
        Assert.Empty(_session.Changes);
    }

    [Fact]
    public void Apply_keeps_what_the_game_wrote_meanwhile()
    {
        _session.Set("sg.ShadowQuality", "5");
        File.WriteAllText(_game.Install.SettingsPath, TempGame.Settings.Replace("Language=en", "Language=fr"));
        _session.Apply();
        Assert.Contains("Language=fr", Settings);
        Assert.Contains("sg.ShadowQuality=5", Settings);
    }

    [Fact]
    public void High_cap_goes_to_the_engine_section_the_game_reads()
    {
        _session.SetFrameCap(144);
        _session.Apply();
        Assert.Contains("FPSLimitMode=144", Settings);
        Assert.Contains("FrameRateLimit=144.000000", Settings);
        Assert.Equal("144", IniDocument.Parse(Engine).Get("MaxSmoothedFrameRate", "/Script/Engine.Engine"));
        Assert.Equal(144, _session.FrameCap);
    }

    [Fact]
    public void Resetting_the_cap_cleans_up_and_leaves_a_readable_value()
    {
        File.AppendAllText(_game.Install.EnginePath, "\n[/script/ReadEngine.ReadEngine]\nbSmoothFrameRate=False\nMaxSmoothedFrameRate=200");
        _session.Reload();
        _session.SetFrameCap(144);
        _session.SetFrameCap(null);
        _session.Apply();
        Assert.DoesNotContain("Smooth", Engine);
        Assert.DoesNotContain("ReadEngine", Engine);
        Assert.Contains("Paths=", Engine);
        Assert.Contains("FPSLimitMode=0", Settings);
        Assert.Null(_session.FrameCap);
    }

    [Fact]
    public void Empty_limit_left_by_version_4_does_not_crash()
    {
        File.WriteAllText(_game.Install.SettingsPath, TempGame.Settings.Replace("FPSLimitMode=60", "FPSLimitMode="));
        _session.Reload();
        Assert.Null(_session.FrameCap);
    }

    [Fact]
    public void Low_preset_turns_engine_anti_aliasing_off_and_others_turn_it_back_on()
    {
        _session.ApplyPreset(GraphicsPreset.All[0]);
        _session.ApplyPreset(GraphicsPreset.All[0]);
        _session.Apply();
        Assert.Single(Engine.Split('\n'), l => l.StartsWith("r.DefaultFeature.AntiAliasing=0"));
        Assert.True(GraphicsPreset.All[0].IsActive(_session));

        _session.ApplyPreset(GraphicsPreset.All[2]);
        _session.Apply();
        Assert.DoesNotContain("AntiAliasing", Engine);
        Assert.True(GraphicsPreset.All[2].IsActive(_session));
        Assert.DoesNotContain("sg.FoliageQuality", Settings);
    }

    [Fact]
    public void Custom_resolution_uses_exclusive_fullscreen()
    {
        _session.SetResolution(1440, 1080, isNative: false);
        _session.Apply();
        Assert.Contains("\nResolutionSizeX=1440", Settings);
        Assert.Contains("LastUserConfirmedResolutionSizeX=1440", Settings);
        Assert.Contains("\nFullscreenMode=0", Settings);
    }

    [Fact]
    public void Read_only_files_are_written_and_stay_read_only()
    {
        File.SetAttributes(_game.Install.SettingsPath, FileAttributes.ReadOnly);
        _session.Set("bUseVSync", "False");
        _session.Apply();
        Assert.Contains("bUseVSync=False", Settings);
        Assert.True(File.GetAttributes(_game.Install.SettingsPath).HasFlag(FileAttributes.ReadOnly));
    }

    [Fact]
    public void Missing_engine_file_is_created_only_when_needed()
    {
        File.Delete(_game.Install.EnginePath);
        _session.Reload();
        _session.Set("bUseVSync", "False");
        _session.Apply();
        Assert.False(File.Exists(_game.Install.EnginePath));
        _session.SetFrameCap(240);
        _session.Apply();
        Assert.Contains("MaxSmoothedFrameRate=240", Engine);
    }
}
