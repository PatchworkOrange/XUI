using System.Text;

namespace XUI.Resources;

/// <summary>
/// Serializes a <see cref="DialogSpec"/> to DLGTEMPLATE binary bytes and to
/// .rc script text (companion to <see cref="DialogTemplateParser"/>).
/// </summary>
public static class DialogTemplateWriter
{
    /// <summary>
    /// WS_POPUP | WS_VISIBLE | WS_CAPTION | WS_SYSMENU | DS_SETFONT.
    /// </summary>
    public const uint DefaultDialogStyle = 0x90C80040;

    private static readonly Dictionary<string, ushort> ClassAtoms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Button"] = 0x0080,
        ["Edit"] = 0x0081,
        ["Static"] = 0x0082,
        ["ListBox"] = 0x0083,
        ["ScrollBar"] = 0x0084,
        ["ComboBox"] = 0x0085,
    };

    public static byte[] Build(DialogSpec dialog)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, new UTF8Encoding(false), leaveOpen: true);
        w.Write(DefaultDialogStyle);
        w.Write(0u); // exStyle
        w.Write((ushort)dialog.Items.Count);
        w.Write((short)0);
        w.Write((short)0);
        w.Write(dialog.Width);
        w.Write(dialog.Height);
        w.Write((ushort)0); // no menu
        w.Write((ushort)0); // default dialog class
        WriteUnicodeZ(w, dialog.Caption);
        w.Write((ushort)8); // point size (DS_SETFONT)
        WriteUnicodeZ(w, "MS Shell Dlg");

        foreach (var item in dialog.Items)
        {
            Pad4(w, ms);
            w.Write(item.Style);
            w.Write(0u); // exStyle
            w.Write(item.X);
            w.Write(item.Y);
            w.Write(item.Cx);
            w.Write(item.Cy);
            w.Write(unchecked((ushort)item.Id));
            if (ClassAtoms.TryGetValue(item.ClassName, out ushort atom))
            {
                w.Write((ushort)0xFFFF);
                w.Write(atom);
            }
            else
            {
                WriteUnicodeZ(w, item.ClassName);
            }

            WriteUnicodeZ(w, item.Caption);
            w.Write((ushort)0); // creation data size
        }

        w.Flush();
        return ms.ToArray();
    }

    public static string ToRcText(DialogSpec dialog)
    {
        var sb = new StringBuilder();
        string nameToken = IsRcIdentifier(dialog.Name) ? dialog.Name : $"\"{Escape(dialog.Name)}\"";
        sb.AppendLine($"{nameToken} DIALOGEX 0, 0, {dialog.Width}, {dialog.Height}");
        sb.AppendLine($"STYLE 0x{DefaultDialogStyle:X8}");
        sb.AppendLine($"CAPTION \"{Escape(dialog.Caption)}\"");
        sb.AppendLine("FONT 8, \"MS Shell Dlg\"");
        sb.AppendLine("BEGIN");
        foreach (var item in dialog.Items)
        {
            sb.AppendLine(
                $"    CONTROL \"{Escape(item.Caption)}\", {item.Id}, \"{Escape(item.ClassName)}\", " +
                $"0x{item.Style:X8}, {item.X}, {item.Y}, {item.Cx}, {item.Cy}");
        }

        sb.AppendLine("END");
        return sb.ToString();
    }

    private static void WriteUnicodeZ(BinaryWriter writer, string text)
    {
        writer.Write(Encoding.Unicode.GetBytes(text + '\0'));
    }

    private static void Pad4(BinaryWriter writer, Stream stream)
    {
        long pad = (4 - (stream.Position % 4)) % 4;
        for (long i = 0; i < pad; i++)
        {
            writer.Write((byte)0);
        }
    }

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static bool IsRcIdentifier(string name) =>
        name.Length > 0 && (char.IsLetter(name[0]) || name[0] == '_')
        && name.All(c => char.IsLetterOrDigit(c) || c == '_');
}
