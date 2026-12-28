using System.Globalization;

namespace DbdSettings.Core;

public sealed record Backup(string Folder, DateTime CreatedAt);

/// <summary>Dated copies of the config files, kept apart for each store version of the game.</summary>
public sealed class BackupStore(string appDataFolder)
{
    private const string Stamp = "yyyyMMdd-HHmmss-fff";

    public IReadOnlyList<Backup> List(GameInstall install)
    {
        var folder = FolderFor(install);
        if (!Directory.Exists(folder))
            return [];

        var backups = new List<Backup>();
        foreach (var path in Directory.GetDirectories(folder))
        {
            if (DateTime.TryParseExact(Path.GetFileName(path), Stamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at)
                && File.Exists(Path.Combine(path, "GameUserSettings.ini")))
                backups.Add(new Backup(path, at));
        }
        return backups.OrderByDescending(b => b.CreatedAt).ToList();
    }

    public Backup Create(GameInstall install, DateTime now)
    {
        var target = Path.Combine(FolderFor(install), now.ToString(Stamp, CultureInfo.InvariantCulture));
        Directory.CreateDirectory(target);
        CopyContent(install.SettingsPath, Path.Combine(target, "GameUserSettings.ini"));
        if (File.Exists(install.EnginePath))
            CopyContent(install.EnginePath, Path.Combine(target, "Engine.ini"));
        return new Backup(target, now);
    }

    /// <summary>Puts a backup back, after saving the current files as a new one.</summary>
    public void Restore(GameInstall install, Backup backup, DateTime now)
    {
        Create(install, now);
        SafeFile.Write(install.SettingsPath, File.ReadAllBytes(Path.Combine(backup.Folder, "GameUserSettings.ini")));

        var engine = Path.Combine(backup.Folder, "Engine.ini");
        if (File.Exists(engine))
            SafeFile.Write(install.EnginePath, File.ReadAllBytes(engine));
        else if (File.Exists(install.EnginePath))
            SafeFile.Write(install.EnginePath, []);
    }

    public void Delete(Backup backup) => Directory.Delete(backup.Folder, recursive: true);

    /// <summary>
    /// Takes the first backup of a version. Version 4 kept one unnamed backup for all stores, so it is
    /// imported only when a single store version exists and there is no doubt which one it came from.
    /// </summary>
    public void EnsureFirstBackup(GameInstall install, bool isOnlyInstall, DateTime now)
    {
        if (List(install).Count > 0 || IniDocument.Load(install.SettingsPath).IsEmpty)
            return;

        Create(install, now);

        var legacy = Path.Combine(appDataFolder, "Data", "Configs", "Autosave");
        var legacySettings = Path.Combine(legacy, "UsSet.ini");
        var legacyEngine = Path.Combine(legacy, "UsEng.ini");
        if (!isOnlyInstall || !File.Exists(legacySettings))
            return;

        var at = File.GetLastWriteTime(legacySettings);
        var target = Path.Combine(FolderFor(install), at.ToString(Stamp, CultureInfo.InvariantCulture));
        Directory.CreateDirectory(target);
        CopyContent(legacySettings, Path.Combine(target, "GameUserSettings.ini"));
        if (File.Exists(legacyEngine))
            CopyContent(legacyEngine, Path.Combine(target, "Engine.ini"));
    }

    private string FolderFor(GameInstall install) => Path.Combine(appDataFolder, "Backups", install.Id);

    // Not File.Copy: that would carry the read-only flag along and make the backup impossible to delete.
    private static void CopyContent(string from, string to) => File.WriteAllBytes(to, File.ReadAllBytes(from));
}
