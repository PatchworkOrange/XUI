namespace XUI.GroupPolicy;

/// <summary>
/// Parses registry.pol (PReg) files: header "PReg" + version, then entries of the
/// form [Key;Value;Type;Size;Data] with UTF-16LE names and binary DWORD fields.
/// Malformed trailing entries stop parsing without losing prior entries.
/// </summary>
public static class RegistryPolParser
{
    public static List<PolEntry> Parse(byte[] data, string hive)
    {
        var entries = new List<PolEntry>();
        if (data.Length < 8 || data[0] != (byte)'P' || data[1] != (byte)'R' ||
            data[2] != (byte)'e' || data[3] != (byte)'g')
        {
            throw new InvalidDataException("Not a registry.pol (PReg) file.");
        }

        int pos = 8;
        while (pos + 2 <= data.Length)
        {
            try
            {
                if (ReadChar(data, ref pos) != '[')
                {
                    break;
                }

                string key = ReadUntilSemicolon(data, ref pos);
                string value = ReadUntilSemicolon(data, ref pos);
                uint type = ReadDword(data, ref pos);
                ExpectSemicolon(data, ref pos);
                uint size = ReadDword(data, ref pos);
                ExpectSemicolon(data, ref pos);
                if (size > data.Length - pos)
                {
                    break;
                }

                byte[] valueData = data.AsSpan(pos, (int)size).ToArray();
                pos += (int)size;
                if (ReadChar(data, ref pos) != ']')
                {
                    break;
                }

                entries.Add(new PolEntry(hive, key.TrimEnd('\0'), value.TrimEnd('\0'), type, valueData));
            }
            catch (Exception ex) when (ex is IndexOutOfRangeException or InvalidDataException)
            {
                break;
            }
        }

        return entries;
    }

    private static ushort ReadChar(byte[] data, ref int pos)
    {
        if (pos + 2 > data.Length)
        {
            throw new InvalidDataException("Truncated PReg entry.");
        }

        ushort v = BitConverter.ToUInt16(data, pos);
        pos += 2;
        return v;
    }

    private static string ReadUntilSemicolon(byte[] data, ref int pos)
    {
        var chars = new List<char>();
        while (true)
        {
            ushort c = ReadChar(data, ref pos);
            if (c == 0x003B)
            {
                break; // ';'
            }

            chars.Add((char)c);
        }

        return new string(chars.ToArray());
    }

    private static uint ReadDword(byte[] data, ref int pos)
    {
        if (pos + 4 > data.Length)
        {
            throw new InvalidDataException("Truncated PReg entry.");
        }

        uint v = BitConverter.ToUInt32(data, pos);
        pos += 4;
        return v;
    }

    private static void ExpectSemicolon(byte[] data, ref int pos)
    {
        if (ReadChar(data, ref pos) != 0x003B)
        {
            throw new InvalidDataException("Malformed PReg entry (expected ';').");
        }
    }
}
