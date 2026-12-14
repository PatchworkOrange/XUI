using System.Text;

namespace XUI.Resources;

/// <summary>
/// Parses DLGTEMPLATE/DLGITEMTEMPLATE binaries (the standard and EX forms share
/// this prefix layout): style, rect, control count, menu/class/caption, then
/// DWORD-aligned control items. Tolerant of truncation.
/// </summary>
public static partial class DialogTemplateParser
{
    public static DialogTemplateInfo Parse(byte[] data)
    {
        var info = new DialogTemplateInfoBuilder();
        if (data.Length < 18)
        {
            return info.Build();
        }

        uint U32(int off) => off + 4 <= data.Length ? BitConverter.ToUInt32(data, off) : 0;
        ushort U16(int off) => off + 2 <= data.Length ? BitConverter.ToUInt16(data, off) : (ushort)0;
        short I16(int off) => (short)U16(off);

        info.Style = U32(0);
        info.ExStyle = U32(4);
        ushort count = U16(8);
        info.X = I16(10);
        info.Y = I16(12);
        info.Cx = I16(14);
        info.Cy = I16(16);

        int pos = 18;
        info.MenuName = ReadSzOrOrdinal(data, ref pos);
        info.ClassName = ReadSzOrOrdinal(data, ref pos);
        info.Caption = ReadUnicodeZ(data, ref pos) ?? "";

        const uint DsSetFont = 0x40;
        if ((info.Style & DsSetFont) != 0)
        {
            pos += 2; // pointsize
            _ = ReadUnicodeZ(data, ref pos); // typeface
        }

        for (int i = 0; i < count; i++)
        {
            pos = Align4(data, pos);
            if (pos + 18 > data.Length)
            {
                break;
            }

            uint style = U32(pos);
            short x = I16(pos + 8);
            short y = I16(pos + 10);
            short cx = I16(pos + 12);
            short cy = I16(pos + 14);
            int id = U16(pos + 16);
            pos += 18;
            string className = ReadSzOrOrdinal(data, ref pos) ?? "";
            string title = ReadSzOrOrdinal(data, ref pos) ?? "";
            if (pos + 2 <= data.Length)
            {
                ushort extra = U16(pos);
                pos += 2 + extra;
            }

            info.Items.Add(new DialogItemInfo(style, x, y, cx, cy, id, className, title));
        }

        return info.Build();
    }

    private static int Align4(byte[] data, int pos) =>
        pos + ((4 - (pos % 4)) % 4) <= data.Length ? pos + ((4 - (pos % 4)) % 4) : pos;

    private static string? ReadSzOrOrdinal(byte[] data, ref int pos)
    {
        if (pos + 2 > data.Length)
        {
            return null;
        }

        ushort first = BitConverter.ToUInt16(data, pos);
        if (first == 0x0000)
        {
            pos += 2;
            return "";
        }

        if (first == 0xFFFF)
        {
            if (pos + 4 > data.Length)
            {
                pos += 2;
                return "";
            }

            ushort ordinal = BitConverter.ToUInt16(data, pos + 2);
            pos += 4;
            return ordinal switch
            {
                0x0080 => "Button",
                0x0081 => "Edit",
                0x0082 => "Static",
                0x0083 => "ListBox",
                0x0084 => "ScrollBar",
                0x0085 => "ComboBox",
                _ => ordinal.ToString(),
            };
        }

        return ReadUnicodeZ(data, ref pos);
    }

    private static string? ReadUnicodeZ(byte[] data, ref int pos)
    {
        var sb = new StringBuilder();
        while (pos + 2 <= data.Length)
        {
            ushort ch = BitConverter.ToUInt16(data, pos);
            pos += 2;
            if (ch == 0)
            {
                break;
            }

            sb.Append((char)ch);
        }

        return sb.ToString();
    }
}
