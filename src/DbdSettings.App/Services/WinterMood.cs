namespace DbdSettings.App.Services;

/// <summary>Snow in the New Year months, unless the player turned it off.</summary>
public sealed class WinterMood(string appData)
{
    private readonly string _offMark = Path.Combine(appData, "Data", "Configs", "snow.off");

    public static bool IsSeason(DateTime day) => day.Month is 12 or 1;

    public bool IsOn => !File.Exists(_offMark);

    public void Set(bool on)
    {
        try
        {
            if (on)
            {
                File.Delete(_offMark);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(_offMark)!);
            File.WriteAllText(_offMark, "");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The choice still applies to this run.
        }
    }
}
