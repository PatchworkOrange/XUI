using System.Text;

namespace XUI.Resources;

/// <summary>
/// Parses MENURESOURCE binaries: reserved WORD, version WORD, help ID (DWORD),
/// then MENUITEMTEMPLATE records (flags, id, null-terminated UTF-16 text,
/// optional help ID for version 1) until an MF_END item. Popup nesting is
/// reported via flags only (flat list).
/// </summary>
public static class MenuTemplateParser
{
    public static MenuTemplateInfo Parse(byte[] data)
    {
        var info = new MenuTemplateInfo();
        if (data.Length < 4)
        {
            return info;
        }

        ushort U16(int off) => off + 2 <= data.Length ? BitConverter.ToUInt16(data, off) : (ushort)0;

        info.Version = U16(2);
        int pos = 8; // reserved + version + helpId
        while (pos + 4 <= data.Length)
        {
            ushort flags = U16(pos);
            ushort id = U16(pos + 2);
            pos += 4;
            var sb = new StringBuilder();
            while (pos + 2 <= data.Length)
            {
                ushort ch = U16(pos);
                pos += 2;
                if (ch == 0)
                {
                    break;
                }

                sb.Append((char)ch);
            }

            if (info.Version == 1)
            {
                pos += 4; // per-item help ID
            }

            var item = new MenuItemInfo(flags, id, sb.ToString());
            info.Items.Add(item);
            if (item.IsEnd)
            {
                break;
            }
        }

        return info;
    }
}
