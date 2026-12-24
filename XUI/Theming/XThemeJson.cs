using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using XUI.Syntax;

namespace XUI.Theming;

/// <summary>
/// Saves and loads themes as JSON ("#RRGGBB" / "#AARRGGBB", null for unset), syntax colors included.
/// </summary>
public static class XThemeJson
{
    private static readonly JsonSerializerOptions s_indent = new() { WriteIndented = true };

    public static string ToJson(XTheme t)
    {
        var o = new JsonObject
        {
            ["name"] = t.Name,
            ["isDark"] = t.IsDark,
            ["fontFamily"] = t.FontFamily,
            ["fontSize"] = t.FontSize,
        };
        var colors = new JsonObject();
        foreach (var s in ThemeSlots.All.Where(s => !s.IsSyntax))
        {
            colors[Camel(s.Key)] = Hex(s.Get(t));
        }

        o["colors"] = colors;
        if (t.Syntax != null)
        {
            var syn = new JsonObject();
            foreach (var k in Enum.GetValues<TokenKind>())
            {
                syn[Camel(k.ToString())] = Hex(t.Syntax[k]);
            }

            o["syntax"] = syn;
        }

        return o.ToJsonString(s_indent);
    }

    /// <summary>
    /// Reads a theme. Missing colors come from Dark or Light (by "isDark"), so a file with just a few colors works.
    /// Throws <see cref="FormatException"/> for invalid JSON or color text.
    /// </summary>
    public static XTheme FromJson(string json)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new FormatException("Not a theme file: " + ex.Message, ex);
        }

        if (root is not JsonObject o)
        {
            throw new FormatException("Not a theme file: expected a JSON object.");
        }

        bool dark = o["isDark"]?.GetValue<bool>() ?? true;
        var t = ThemeSlots.DeepClone(dark ? XThemes.Dark : XThemes.Light, o["name"]?.GetValue<string>() ?? "Custom");
        t.IsDark = dark;
        if (o["fontFamily"]?.GetValue<string>() is { Length: > 0 } ff)
        {
            t.FontFamily = ff;
        }

        if (o["fontSize"] is JsonValue fs && fs.TryGetValue<double>(out var size) && size is > 4 and < 72)
        {
            t.FontSize = (float)size;
        }

        if (o["colors"] is JsonObject colors)
        {
            foreach (var s in ThemeSlots.All.Where(s => !s.IsSyntax))
            {
                if (colors.TryGetPropertyValue(Camel(s.Key), out var v))
                {
                    s.Set(t, Parse(v, s.Key));
                }
            }
        }

        if (o["syntax"] is JsonObject syn)
        {
            var p = new SyntaxPalette();
            foreach (var k in Enum.GetValues<TokenKind>())
            {
                if (syn.TryGetPropertyValue(Camel(k.ToString()), out var v))
                {
                    p[k] = Parse(v, "syntax." + k);
                }
            }

            t.Syntax = p.IsCustomized ? p : null;
        }
        else
        {
            t.Syntax = null;
        }

        return t;
    }

    public static void Save(XTheme t, string path) => File.WriteAllText(path, ToJson(t), new UTF8Encoding(false));

    public static XTheme Load(string path) => FromJson(File.ReadAllText(path));

    private static string? Hex(Color c) => c.IsEmpty
        ? null
        : c.A == 255 ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

    private static Color Parse(JsonNode? v, string what)
    {
        if (v == null)
        {
            return Color.Empty;
        }

        var s = v.GetValue<string>().Trim().TrimStart('#');
        if (s.Length is not (6 or 8) || !int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
        {
            throw new FormatException($"Bad color for {what}: \"{v}\" (use #RRGGBB or #AARRGGBB).");
        }

        return ColorUtil.Hex(s);
    }

    private static string Camel(string s) => char.ToLowerInvariant(s[0]) + s[1..];
}
