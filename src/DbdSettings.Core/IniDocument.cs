using System.Text;

namespace DbdSettings.Core;

/// <summary>One key whose value differs between two documents. Null means the key is absent.</summary>
public sealed record IniChange(string Section, string Key, string? OldValue, string? NewValue);

/// <summary>
/// An editable INI file that keeps comments, ordering, line endings and encoding intact.
/// Keys and sections are matched whole and case-insensitively, as Unreal does.
/// </summary>
public sealed class IniDocument
{
    private readonly List<string> _lines;
    private readonly string _newLine;

    private IniDocument(List<string> lines, string newLine, Encoding encoding)
    {
        _lines = lines;
        _newLine = newLine;
        Encoding = encoding;
    }

    public Encoding Encoding { get; }

    public bool IsEmpty => _lines.All(string.IsNullOrWhiteSpace);

    public static IniDocument Parse(string text, Encoding? encoding = null)
    {
        var newLine = text.Contains("\r\n") || !text.Contains('\n') ? "\r\n" : "\n";
        var lines = text.Length == 0 ? [] : text.Replace("\r\n", "\n").Split('\n').ToList();
        return new IniDocument(lines, newLine, encoding ?? new UTF8Encoding(false));
    }

    /// <summary>Reads a file, or returns an empty document when it does not exist.</summary>
    public static IniDocument Load(string path)
    {
        if (!File.Exists(path))
            return Parse("");

        var bytes = File.ReadAllBytes(path);
        var encoding = DetectEncoding(bytes);
        var preamble = encoding.GetPreamble().Length;
        return Parse(encoding.GetString(bytes, preamble, bytes.Length - preamble), encoding);
    }

    public IniDocument Clone() => new([.. _lines], _newLine, Encoding);

    public override string ToString() => string.Join(_newLine, _lines);

    /// <summary>Returns the first value of a key, looking in every section unless one is given.</summary>
    public string? Get(string key, string? section = null) =>
        Entries().Where(e => Matches(e, key, section)).Select(e => e.Value).FirstOrDefault();

    /// <summary>Changes a key wherever it occurs. Returns false, changing nothing, when it is absent.</summary>
    public bool Replace(string key, string value)
    {
        var hits = Entries().Where(e => Matches(e, key, null)).ToList();
        foreach (var hit in hits)
            _lines[hit.Line] = $"{hit.Key}={value}";
        return hits.Count > 0;
    }

    /// <summary>Sets a key in a section, creating either when missing.</summary>
    public void Set(string section, string key, string value)
    {
        var hits = Entries().Where(e => Matches(e, key, section)).ToList();
        if (hits.Count > 0)
        {
            foreach (var hit in hits)
                _lines[hit.Line] = $"{hit.Key}={value}";
            return;
        }

        var header = _lines.FindIndex(l => Same(SectionName(l), section));
        if (header < 0)
        {
            while (_lines.Count > 0 && string.IsNullOrWhiteSpace(_lines[^1]))
                _lines.RemoveAt(_lines.Count - 1);
            if (_lines.Count > 0)
                _lines.Add("");
            _lines.AddRange([$"[{section}]", $"{key}={value}", ""]);
            return;
        }

        var end = header + 1;
        while (end < _lines.Count && SectionName(_lines[end]) is null)
            end++;
        while (string.IsNullOrWhiteSpace(_lines[end - 1]))
            end--;
        _lines.Insert(end, $"{key}={value}");
    }

    /// <summary>Removes a key from every section, or from one section only.</summary>
    public void Remove(string key, string? section = null)
    {
        foreach (var hit in Entries().Where(e => Matches(e, key, section)).Reverse().ToList())
            _lines.RemoveAt(hit.Line);
    }

    /// <summary>Removes the headers of a section, but only where nothing except blank lines is left in it.</summary>
    public void RemoveSectionIfEmpty(string section)
    {
        for (var i = _lines.Count - 1; i >= 0; i--)
        {
            if (!Same(SectionName(_lines[i]), section))
                continue;
            var end = i + 1;
            while (end < _lines.Count && string.IsNullOrWhiteSpace(_lines[end]))
                end++;
            if (end == _lines.Count || SectionName(_lines[end]) is not null)
                _lines.RemoveRange(i, end - i);
        }
    }

    public static IReadOnlyList<IniChange> Diff(IniDocument before, IniDocument after)
    {
        var old = before.Grouped();
        var now = after.Grouped();
        return old.Keys.Union(now.Keys, old.Comparer)
            .Select(id => (id, a: old.GetValueOrDefault(id), b: now.GetValueOrDefault(id)))
            .Where(x => x.a?.Value != x.b?.Value)
            .Select(x => new IniChange((x.b ?? x.a)!.Section, (x.b ?? x.a)!.Key, x.a?.Value, x.b?.Value))
            .ToList();
    }

    private Dictionary<string, Entry> Grouped() =>
        Entries()
            .GroupBy(e => $"{e.Section}\n{e.Key}", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.First() with { Value = string.Join(" | ", g.Select(e => e.Value)) },
                StringComparer.OrdinalIgnoreCase);

    private IEnumerable<Entry> Entries()
    {
        var section = "";
        for (var i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (SectionName(line) is { } name)
            {
                section = name;
                continue;
            }

            var equals = line.IndexOf('=');
            if (equals > 0 && !line.TrimStart().StartsWith(';'))
                yield return new Entry(i, section, line[..equals].Trim(), line[(equals + 1)..].Trim());
        }
    }

    private static string? SectionName(string line)
    {
        var trimmed = line.Trim();
        return trimmed.Length > 2 && trimmed[0] == '[' && trimmed[^1] == ']' ? trimmed[1..^1] : null;
    }

    private static bool Matches(Entry entry, string key, string? section) =>
        Same(entry.Key, key) && (section is null || Same(entry.Section, section));

    private static bool Same(string? a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    // Unreal writes UTF-16 as soon as a value holds a non-ASCII character, and plain bytes otherwise.
    private static Encoding DetectEncoding(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith((byte[])[0xFF, 0xFE])) return new UnicodeEncoding(false, true);
        if (bytes.AsSpan().StartsWith((byte[])[0xFE, 0xFF])) return new UnicodeEncoding(true, true);
        if (bytes.AsSpan().StartsWith((byte[])[0xEF, 0xBB, 0xBF])) return new UTF8Encoding(true);
        try
        {
            var strict = new UTF8Encoding(false, true);
            strict.GetCharCount(bytes);
            return new UTF8Encoding(false);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1;
        }
    }

    private sealed record Entry(int Line, string Section, string Key, string Value);
}
