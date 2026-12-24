using System.Text.Json;
using System.Text.Json.Serialization;

namespace XUI.Syntax;

public static class LanguageRegistry
{
    private static readonly List<LanguageDefinition> _langs = [.. BuiltInLanguages.All()];

    private static readonly Dictionary<string, SyntaxHighlighter> _compiled = new(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static LanguageDefinition PlainText { get; } = new LanguageDefinition
    {
        Name = "Plain Text",
        Extensions = [".txt", ".log"],
        HighlightFunctions = false,
        Operators = "",
        Formatter = "none",
        AutoClosePairs = []
    };

    public static IReadOnlyList<LanguageDefinition> Languages => _langs;

    public static IEnumerable<string> Names => new string[1] { PlainText.Name }.Concat(from l in _langs
                                                                                       select l.Name into n
                                                                                       orderby n
                                                                                       select n);

    public static void Register(LanguageDefinition def)
    {
        _ = _langs.RemoveAll(l => string.Equals(l.Name, def.Name, StringComparison.OrdinalIgnoreCase));

        _langs.Add(def);
        _ = _compiled.Remove(def.Name);
    }

    public static LanguageDefinition LoadJson(string json)
    {
        LanguageDefinition languageDefinition = JsonSerializer.Deserialize<LanguageDefinition>(
            json,
            Json) ?? throw new InvalidDataException("Empty language definition.");

        Register(languageDefinition);
        return languageDefinition;
    }

    public static string ToJson(LanguageDefinition def)
    {
        return JsonSerializer.Serialize(def, Json);
    }

    public static int LoadDirectory(string path, string pattern = "*.json")
    {
        int num = 0;
        foreach (string item in Directory.EnumerateFiles(path, pattern))
        {
            _ = LoadJson(File.ReadAllText(item));
            num++;
        }

        return num;
    }

    public static LanguageDefinition Find(string? name)
    {
        return string.IsNullOrEmpty(name)
            ? PlainText
            : (_langs.Find(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)) ?? PlainText);
    }

    public static LanguageDefinition FromFileName(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return PlainText;
        }

        string name = Path.GetFileName(path);
        string ext = Path.GetExtension(path);
        return _langs.Find(l => l.FileNames.Any(f => string.Equals(
            f,
            name,
            StringComparison.OrdinalIgnoreCase))) ?? _langs.Find(l => l.Extensions.Any(e => string.Equals(
                e,
                ext,
                StringComparison.OrdinalIgnoreCase))) ?? PlainText;
    }

    public static SyntaxHighlighter Highlighter(LanguageDefinition def)
    {
        if (!_compiled.TryGetValue(def.Name, out SyntaxHighlighter? value) || value.Language != def)
        {
            value = _compiled[def.Name] = new SyntaxHighlighter(def);
        }

        return value;
    }
}
