namespace DbdSettings.Core;

public sealed record GraphicsPreset(string Id, IReadOnlyDictionary<string, string> Values, bool DisablesAntiAliasing = false)
{
    public static IReadOnlyList<GraphicsPreset> All { get; } =
    [
        Create("low", scale: 1, view: 0, antiAliasing: 0, shadows: 0, lighting: 0, landscape: 0, post: 0, textures: 0, effects: 0, foliage: 0, shading: 0, animation: 0) with { DisablesAntiAliasing = true },
        Create("balanced", scale: 100, view: 3, antiAliasing: 0, shadows: 0, lighting: 0, landscape: 0, post: 3, textures: 2, effects: 2, foliage: 0, shading: 0, animation: 2),
        Create("epic", scale: 200, view: 5, antiAliasing: 5, shadows: 5, lighting: 5, landscape: 5, post: 5, textures: 5, effects: 5, foliage: 5, shading: 5, animation: 5),
    ];

    /// <summary>True when every value of the preset that this version of the game knows is in force.</summary>
    public bool IsActive(SettingsSession session)
    {
        var known = Values.Where(v => session.GetInt(v.Key) is not null).ToList();
        return known.Count > 0 && known.All(v => session.GetInt(v.Key) == (int)double.Parse(v.Value, System.Globalization.CultureInfo.InvariantCulture));
    }

    private static GraphicsPreset Create(
        string id, int scale, int view, int antiAliasing, int shadows, int lighting, int landscape, int post,
        int textures, int effects, int foliage, int shading, int animation) =>
        new(id, new Dictionary<string, string>
        {
            ["sg.ResolutionQuality"] = SettingsSession.Decimal(scale),
            ["ScreenRenderSize"] = scale.ToString(),
            ["sg.ViewDistanceQuality"] = view.ToString(),
            ["sg.AntiAliasingQuality"] = antiAliasing.ToString(),
            ["sg.ShadowQuality"] = shadows.ToString(),
            ["sg.GlobalIlluminationQuality"] = lighting.ToString(),
            ["sg.ReflectionQuality"] = lighting.ToString(),
            ["sg.LandscapeQuality"] = landscape.ToString(),
            ["sg.PostProcessQuality"] = post.ToString(),
            ["sg.TextureQuality"] = textures.ToString(),
            ["sg.EffectsQuality"] = effects.ToString(),
            ["sg.FoliageQuality"] = foliage.ToString(),
            ["sg.ShadingQuality"] = shading.ToString(),
            ["sg.AnimationQuality"] = animation.ToString(),
        });
}
