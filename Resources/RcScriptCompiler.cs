using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Resources;

/// <summary>
/// Compiles the .rc subset produced by <see cref="RcScriptWriter"/> back into
/// resource entries: STRINGTABLE blocks, inlined/filereferenced manifests,
/// and `name TYPE "file"` references (resolved relative to the script folder).
/// </summary>
public static partial class RcScriptCompiler
{
    [GeneratedRegex(@"^\s*STRINGTABLE\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex StringTableStart();

    [GeneratedRegex(@"^\s*(\d+)\s+""((?:\\.|[^""\\])*)""", RegexOptions.Multiline)]
    private static partial Regex StringLine();

    [GeneratedRegex(@"^\s*(?<name>\d+|""[^""]*"")\s+(?<type>\d+|[A-Za-z_][\w]*)\s+""(?<path>[^""]*)""\s*$", RegexOptions.Multiline)]
    private static partial Regex FileEntryLine();

    [GeneratedRegex(@"^\s*(?<name>\d+|""[^""]*""|[A-Za-z_][\w]*)\s+DIALOG(?:EX)?\s+(?<x>-?\d+)\s*,\s*(?<y>-?\d+)\s*,\s*(?<cx>-?\d+)\s*,\s*(?<cy>-?\d+)", RegexOptions.Multiline)]
    private static partial Regex DialogHeader();

    [GeneratedRegex(@"CAPTION\s+""(?<caption>(?:\\.|[^""\\])*)""", RegexOptions.IgnoreCase)]
    private static partial Regex CaptionLine();

    [GeneratedRegex(@"^\s*CONTROL\s+""(?<caption>(?:\\.|[^""\\])*)""\s*,\s*(?<id>-?\d+|[A-Za-z_][\w]*)\s*,\s*""(?<cls>[^""]*)""\s*,\s*(?<style>0x[0-9A-Fa-f]+|\d+)\s*,\s*(?<x>-?\d+)\s*,\s*(?<y>-?\d+)\s*,\s*(?<cx>-?\d+)\s*,\s*(?<cy>-?\d+)", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex ControlLine();

    [GeneratedRegex(@"^\s*(?<kind>PUSHBUTTON|EDITTEXT|LTEXT|GROUPBOX)\s+(?:(?<caption>""(?:\\.|[^""\\])*"")\s*,\s*)?(?<id>-?\d+|[A-Za-z_][\w]*)\s*,\s*(?<x>-?\d+)\s*,\s*(?<y>-?\d+)\s*,\s*(?<cx>-?\d+)\s*,\s*(?<cy>-?\d+)", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex ShorthandControlLine();

    public static List<ResourceEntry> Compile(string rcText, string baseDir)
    {
        var entries = new List<ResourceEntry>();
        string text = rcText.Replace("\r\n", "\n");

        // STRINGTABLE blocks.
        foreach (Match table in StringTableStart().Matches(text))
        {
            int begin = text.IndexOf("BEGIN", table.Index, StringComparison.OrdinalIgnoreCase);
            int end = text.IndexOf("\nEND", begin, StringComparison.OrdinalIgnoreCase);
            if (begin < 0 || end < 0)
            {
                continue;
            }

            string body = text[begin..end];
            var strings = new List<(int Id, string Text)>();
            foreach (Match line in StringLine().Matches(body))
            {
                if (int.TryParse(line.Groups[1].Value, out int id))
                {
                    strings.Add((id, UnescapeRc(line.Groups[2].Value)));
                }
            }

            if (strings.Count > 0)
            {
                entries.AddRange(StringTableCodec.BuildResources(strings));
            }
        }

        // Dialog templates (DIALOG/DIALOGEX blocks).
        var symbolicIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int ResolveId(string token)
        {
            if (int.TryParse(token, out int numeric))
            {
                return numeric;
            }

            if (!symbolicIds.TryGetValue(token, out int assigned))
            {
                assigned = 1000 + symbolicIds.Count;
                symbolicIds[token] = assigned;
            }

            return assigned;
        }

        foreach (Match header in DialogHeader().Matches(text))
        {
            int begin = text.IndexOf("BEGIN", header.Index, StringComparison.OrdinalIgnoreCase);
            int end = text.IndexOf("\nEND", begin, StringComparison.OrdinalIgnoreCase);
            if (begin < 0 || end < 0)
            {
                continue;
            }

            string block = text[begin..end];
            string nameToken = header.Groups["name"].Value.Trim();
            short cx = short.Parse(header.Groups["cx"].Value);
            short cy = short.Parse(header.Groups["cy"].Value);
            string caption = CaptionLine().Match(text[header.Index..begin]) is { Success: true } capMatch
                ? UnescapeRc(capMatch.Groups["caption"].Value)
                : "";

            var items = new List<DialogItemSpec>();
            foreach (Match control in ControlLine().Matches(block))
            {
                items.Add(new DialogItemSpec(
                    control.Groups["cls"].Value,
                    ResolveId(control.Groups["id"].Value),
                    UnescapeRc(control.Groups["caption"].Value),
                    short.Parse(control.Groups["x"].Value),
                    short.Parse(control.Groups["y"].Value),
                    short.Parse(control.Groups["cx"].Value),
                    short.Parse(control.Groups["cy"].Value),
                    ParseStyle(control.Groups["style"].Value)));
            }

            foreach (Match shorthand in ShorthandControlLine().Matches(block))
            {
                var (cls, style) = shorthand.Groups["kind"].Value.ToUpperInvariant() switch
                {
                    "PUSHBUTTON" => ("Button", 0x50010000u),
                    "EDITTEXT" => ("Edit", 0x50810000u),
                    "LTEXT" => ("Static", 0x50000000u),
                    "GROUPBOX" => ("Button", 0x50000007u),
                    _ => ("Static", 0x50000000u),
                };
                string captionText = shorthand.Groups["caption"].Success
                    ? UnescapeRc(shorthand.Groups["caption"].Value.Trim('"'))
                    : "";
                items.Add(new DialogItemSpec(
                    cls,
                    ResolveId(shorthand.Groups["id"].Value),
                    captionText,
                    short.Parse(shorthand.Groups["x"].Value),
                    short.Parse(shorthand.Groups["y"].Value),
                    short.Parse(shorthand.Groups["cx"].Value),
                    short.Parse(shorthand.Groups["cy"].Value),
                    style));
            }

            string specName = nameToken.Trim('"');
            bool numericName = int.TryParse(specName, out int dialogId);
            var spec = new DialogSpec(specName, caption, cx, cy, items);
            entries.Add(new ResourceEntry
            {
                TypeId = ResourceTypeIds.Dialog,
                NameId = numericName ? dialogId : null,
                NameString = numericName ? null : specName,
                LanguageId = 1033,
                Data = DialogTemplateWriter.Build(spec),
            });
        }

        // File-backed entries and inlined manifests (name type "path" form).
        int pos = 0;
        int nextIconId = 100;
        var lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            var m = FileEntryLine().Match(line);
            if (!m.Success)
            {
                continue;
            }

            string nameToken = m.Groups["name"].Value;
            string typeToken = m.Groups["type"].Value;
            string pathToken = m.Groups["path"].Value;

            int? typeId = int.TryParse(typeToken, out int numericType)
                ? numericType
                : ResourceTypeIds.IdForName(typeToken);
            string? typeName = typeId == null ? typeToken : null;
            int? nameId = int.TryParse(nameToken, out int numericName) ? numericName : null;
            string? nameString = nameId == null ? nameToken.Trim('"') : null;

            if (typeId == ResourceTypeIds.Manifest && pathToken.Length == 0)
            {
                // Inlined manifest: following BEGIN ... quoted lines ... END.
                var manifestLines = new List<string>();
                int j = i + 1;
                if (j < lines.Length && lines[j].Trim().Equals("BEGIN", StringComparison.OrdinalIgnoreCase))
                {
                    j++;
                    while (j < lines.Length && !lines[j].Trim().Equals("END", StringComparison.OrdinalIgnoreCase))
                    {
                        string content = lines[j].Trim();
                        if (content.StartsWith('"') && content.EndsWith('"') && content.Length >= 2)
                        {
                            content = content[1..^1];
                        }

                        manifestLines.Add(UnescapeRc(content));
                        j++;
                    }

                    i = j;
                }

                entries.Add(new ResourceEntry
                {
                    TypeId = typeId,
                    TypeName = typeName,
                    NameId = nameId,
                    NameString = nameString,
                    LanguageId = 1033,
                    Data = Encoding.UTF8.GetBytes(string.Join("\n", manifestLines)),
                });
                continue;
            }

            string fullPath = Path.IsPathRooted(pathToken) ? pathToken : Path.Combine(baseDir, pathToken);
            if (!File.Exists(fullPath))
            {
                throw new InvalidDataException($"RC reference not found: {pathToken}");
            }

            _ = pos;
            byte[] fileBytes = File.ReadAllBytes(fullPath);

            // ICON references to .ico files expand to RT_ICON + RT_GROUP_ICON entries.
            if (typeId == ResourceTypeIds.Icon)
            {
                var images = IcoCodec.ParseIco(fileBytes);
                if (images.Count > 0)
                {
                    int firstId = nextIconId;
                    nextIconId += images.Count;
                    for (int k = 0; k < images.Count; k++)
                    {
                        entries.Add(new ResourceEntry
                        {
                            TypeId = ResourceTypeIds.Icon,
                            NameId = firstId + k,
                            LanguageId = 1033,
                            Data = images[k].Data,
                            SourcePath = fullPath,
                        });
                    }

                    entries.Add(new ResourceEntry
                    {
                        TypeId = ResourceTypeIds.GroupIcon,
                        NameId = nameId,
                        NameString = nameString,
                        LanguageId = 1033,
                        Data = IcoCodec.BuildGroupIcon(images, firstId),
                        SourcePath = fullPath,
                    });
                    continue;
                }
            }

            entries.Add(new ResourceEntry
            {
                TypeId = typeId,
                TypeName = typeName,
                NameId = nameId,
                NameString = nameString,
                LanguageId = 1033,
                Data = fileBytes,
                SourcePath = fullPath,
            });
        }

        return entries;
    }

    private static uint ParseStyle(string token) =>
        token.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? Convert.ToUInt32(token[2..], 16)
            : uint.Parse(token);

    private static string UnescapeRc(string text) =>
        text.Replace("\\\"", "\"").Replace("\\\\", "\\");
}
