using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Platform;

namespace DbdSettings.App.Services;

public sealed record Language(string Code, string Name);

/// <summary>The texts of one language. Add a language by dropping a JSON file into Assets/Lang.</summary>
public sealed class Localizer
{
    private static readonly Uri Folder = new("avares://DbD Settings Changer/Assets/Lang/");
    private static readonly Dictionary<string, string> English = Load("en");
    private readonly Dictionary<string, string> _texts;

    public Localizer(string code)
    {
        Code = code;
        _texts = code == "en" ? English : Load(code);
    }

    public static IReadOnlyList<Language> Languages { get; } = AssetLoader.GetAssets(Folder, null)
        .Select(uri => Path.GetFileNameWithoutExtension(uri.AbsolutePath))
        .Select(code => new Language(code, Load(code)["language_name"]))
        .OrderBy(l => l.Name, StringComparer.InvariantCulture)
        .ToList();

    public string Code { get; }

    public string this[string key] => _texts.GetValueOrDefault(key) ?? English[key];

    /// <summary>The short explanation of a setting, for those that have one.</summary>
    public string? Hint(string key) => _texts.GetValueOrDefault(key + "_hint") ?? English.GetValueOrDefault(key + "_hint");

    public static bool Exists(string? code) => Languages.Any(l => l.Code == code);

    private static Dictionary<string, string> Load(string code)
    {
        using var stream = AssetLoader.Open(new Uri(Folder, code + ".json"));
        return JsonSerializer.Deserialize(stream, LanguageJson.Default.DictionaryStringString)!;
    }
}

/// <summary>Generated JSON reading, because the trimmed exe has no reflection-based one.</summary>
[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class LanguageJson : JsonSerializerContext;

/// <summary>Remembers the chosen language between runs.</summary>
public sealed class LanguageStore(string appData)
{
    private static readonly Dictionary<string, string> Version4Codes = new() { ["jp"] = "ja", ["ch"] = "zh", ["tu"] = "tr", ["esp"] = "es" };
    private readonly string _path = Path.Combine(appData, "Data", "Configs", "Language", "lang.ini");

    public string Read()
    {
        var code = "";
        try
        {
            if (File.Exists(_path))
                code = File.ReadAllText(_path).Trim();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Fall through to the system language.
        }

        code = Version4Codes.GetValueOrDefault(code, code);
        if (Localizer.Exists(code))
            return code;
        var system = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return Localizer.Exists(system) ? system : "en";
    }

    public void Write(string code)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, code);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The language still applies to this run.
        }
    }
}
