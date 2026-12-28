namespace DbdSettings.Core;

/// <summary>Writes files so that a crash or a full disk never leaves a half-written config behind.</summary>
public static class SafeFile
{
    public static void Save(string path, IniDocument document)
    {
        byte[] bytes = [.. document.Encoding.GetPreamble(), .. document.Encoding.GetBytes(document.ToString())];
        Write(path, bytes);
    }

    public static void Write(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, bytes);

        // Players often mark the config read-only so the game cannot undo their changes: keep that flag.
        var readOnly = File.Exists(path) && File.GetAttributes(path).HasFlag(FileAttributes.ReadOnly);
        if (readOnly)
            File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
        try
        {
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
            if (readOnly)
                File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
        }
    }
}
