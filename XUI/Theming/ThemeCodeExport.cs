using System.Globalization;
using System.Text;
using XUI.Syntax;

namespace XUI.Theming;

/// <summary>
/// Writes a theme as C# in the style of <see cref="XThemes"/> (paste it into your project).
/// </summary>
public static class ThemeCodeExport
{
    public static string ToCSharp(XTheme t, string? propertyName = null)
    {
        propertyName ??= Identifier(t.Name);
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("// using static XUI.Theming.ColorUtil;");
        sb.AppendLine($"public static XTheme {propertyName} {{ get; }} = new()");
        sb.AppendLine("{");
        sb.AppendLine($"    Name = \"{t.Name.Replace("\"", "\\\"")}\", IsDark = {(t.IsDark ? "true" : "false")}," + (t.FontFamily != "Segoe UI"
            ? $" FontFamily = \"{t.FontFamily}\","
            : "") + (t.FontSize != 9f ? $" FontSize = {t.FontSize.ToString(inv)}f," : ""));
        foreach (var group in ThemeSlots.All.Where(s => !s.IsSyntax).GroupBy(s => s.Group))
        {
            var parts = group.Select(s => (s, c: s.Get(t))).Where(x => !x.c.IsEmpty).Select(x => $"{x.s.Key} = {ColorExpr(x.c)}").ToList();
            if (parts.Count > 0)
            {
                sb.AppendLine("    " + string.Join(", ", parts) + ",");
            }
        }

        if (t.Syntax != null)
        {
            sb.AppendLine("    Syntax = new XUI.Syntax.SyntaxPalette");
            sb.AppendLine("    {");
            foreach (var chunk in Enum.GetValues<TokenKind>().Where(k => !t.Syntax[k].IsEmpty).Chunk(4))
            {
                sb.AppendLine("        " + string.Join(", ", chunk.Select(k => $"{k} = {ColorExpr(t.Syntax[k])}")) + ",");
            }

            sb.AppendLine("    },");
        }

        sb.AppendLine("};");
        return sb.ToString();
    }

    private static string ColorExpr(Color c) => c.A == 255
        ? $"Hex(\"{c.R:X2}{c.G:X2}{c.B:X2}\")"
        : $"Color.FromArgb({c.A}, {c.R}, {c.G}, {c.B})";

    private static string Identifier(string name)
    {
        var sb = new StringBuilder();
        bool up = true;
        foreach (char ch in name)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(up ? char.ToUpperInvariant(ch) : ch);
                up = false;
            }
            else
            {
                up = true;
            }
        }

        if (sb.Length == 0 || char.IsDigit(sb[0]))
        {
            sb.Insert(0, "Theme");
        }

        return sb.ToString();
    }
}
