using System.Text;

namespace XUI.Files;

/// <summary>
/// A small INI reader/writer: sections, key=value pairs, and <c>;</c>/<c>#</c> comments. Keys outside any section go
/// under the empty-string section. Round-trips cleanly. Pure and unit-testable.
/// </summary>
public sealed class XIni
{
    private readonly Dictionary<string, Dictionary<string, string>> _sections = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The section names present (the empty string is the global/top section).
    /// </summary>
    public IEnumerable<string> Sections => _sections.Keys;

    /// <summary>
    /// Get a value, or <paramref name="fallback"/> if the section/key is absent.
    /// </summary>
    public string Get(string section, string key, string fallback = "")
        => _sections.TryGetValue(section, out var s) && s.TryGetValue(key, out var v) ? v : fallback;

    public int GetInt(string section, string key, int fallback = 0) => int.TryParse(Get(section, key), out var v) ? v : fallback;

    public bool GetBool(string section, string key, bool fallback = false)
    {
        string v = Get(section, key).Trim().ToLowerInvariant();
        return v is "1" or "true" or "yes" or "on" ? true : v is "0" or "false" or "no" or "off" ? false : fallback;
    }

    /// <summary>
    /// Set a value, creating the section if needed.
    /// </summary>
    public void Set(string section, string key, string value) => EnsureSection(section)[key] = value;

    /// <summary>
    /// Create the section if absent and return its dictionary.
    /// </summary>
    public void AddSection(string section) => EnsureSection(section);

    private Dictionary<string, string> EnsureSection(string section)
    {
        if (!_sections.TryGetValue(section, out var s))
        {
            s = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            _sections[section] = s;
        }

        return s;
    }

    /// <summary>
    /// All keys in a section.
    /// </summary>
    public IReadOnlyDictionary<string, string> Section(string section)
        => _sections.TryGetValue(section, out var s) ? s : new Dictionary<string, string>();

    /// <summary>
    /// Parse INI text.
    /// </summary>
    public static XIni Parse(string text)
    {
        var ini = new XIni();
        string current = "";
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == ';' || line[0] == '#')
            {
                continue;
            }

            if (line[0] == '[' && line[^1] == ']')
            {
                current = line[1..^1].Trim();
                ini.AddSection(current);
                continue;
            }

            int eq = line.IndexOf('=');
            if (eq < 0)
            {
                continue;
            }

            string key = line[..eq].Trim();
            string val = line[(eq + 1)..].Trim();
            if (val.Length >= 2 && val[0] == '"' && val[^1] == '"')
            {
                val = val[1..^1];
            }

            ini.Set(current, key, val);
        }

        return ini;
    }

    public static XIni ParseFile(string path) => Parse(File.ReadAllText(path));

    /// <summary>
    /// Serialize to INI text (global section first, then named sections).
    /// </summary>
    public override string ToString()
    {
        var sb = new StringBuilder();
        if (_sections.TryGetValue("", out var global))
        {
            foreach (var (k, v) in global)
            {
                sb.AppendLine($"{k}={v}");
            }
        }

        foreach (var (name, body) in _sections)
        {
            if (name.Length == 0)
            {
                continue;
            }

            if (sb.Length > 0)
            {
                sb.AppendLine();
            }

            sb.AppendLine($"[{name}]");
            foreach (var (k, v) in body)
            {
                sb.AppendLine($"{k}={v}");
            }
        }

        return sb.ToString();
    }

    public void Save(string path) => File.WriteAllText(path, ToString());
}
