using System.Text;

namespace XUI.Resources;

/// <summary>
/// Tolerant VS_VERSIONINFO walker: fixed versions, translation, and StringFileInfo strings.
/// </summary>
public static class VersionInfoParser
{
    public static VersionInfoData Parse(byte[] data)
    {
        var strings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? fileVersion = null;
        string? productVersion = null;
        int? language = null;

        ushort U16(int off) => off + 2 <= data.Length ? BitConverter.ToUInt16(data, off) : (ushort)0;
        uint U32(int off) => off + 4 <= data.Length ? BitConverter.ToUInt32(data, off) : 0;

        static int Align4(int offset) => (offset + 3) / 4 * 4;

        string ReadKey(int start, out int endPos)
        {
            var sb = new StringBuilder();
            int pos = start;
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

            endPos = pos;
            return sb.ToString();
        }

        void Walk(int offset, string path)
        {
            if (offset < 0 || offset + 6 > data.Length)
            {
                return;
            }

            ushort length = U16(offset);
            if (length == 0)
            {
                return;
            }

            int nodeEnd = Math.Min(data.Length, offset + length);
            ushort valueLength = U16(offset + 2);
            ushort type = U16(offset + 4);
            string key = ReadKey(offset + 6, out int afterKey);
            int valuePos = Align4(afterKey);
            int valueBytes = type == 1 ? valueLength * 2 : valueLength;

            // Root fixed file info.
            if (key == "VS_VERSION_INFO" && valuePos + 52 <= data.Length
                && U32(valuePos) == 0xFEEF04BD)
            {
                uint fileMs = U32(valuePos + 8);
                uint fileLs = U32(valuePos + 12);
                uint prodMs = U32(valuePos + 16);
                uint prodLs = U32(valuePos + 20);
                fileVersion = $"{fileMs >> 16}.{fileMs & 0xFFFF}.{fileLs >> 16}.{fileLs & 0xFFFF}";
                productVersion = $"{prodMs >> 16}.{prodMs & 0xFFFF}.{prodLs >> 16}.{prodLs & 0xFFFF}";
            }

            string currentPath = path.Length == 0 ? key : path + "/" + key;

            // String leaves under a StringTable (path ends with the 8-hex-digit table key).
            if (type == 1 && valueLength > 0 && IsStringTablePath(path))
            {
                int available = Math.Min(valueBytes, Math.Max(0, nodeEnd - valuePos));
                string value = available >= 2
                    ? Encoding.Unicode.GetString(data, valuePos, available).TrimEnd('\0')
                    : "";
                strings[key] = value;
            }

            if (key == "Translation" && valuePos + 4 <= data.Length)
            {
                language = U16(valuePos);
            }

            int childPos = Align4(valuePos + valueBytes);
            while (childPos + 6 <= nodeEnd)
            {
                ushort childLength = U16(childPos);
                if (childLength == 0)
                {
                    break;
                }

                Walk(childPos, currentPath);
                childPos = Align4(childPos + childLength);
            }
        }

        Walk(0, "");
        return new VersionInfoData
        {
            FileVersion = fileVersion,
            ProductVersion = productVersion,
            LanguageId = language,
            Strings = strings,
        };
    }

    private static bool IsStringTablePath(string parentPath)
    {
        // .../StringFileInfo/040904B0  -> parent key is 8 hex digits
        int slash = parentPath.LastIndexOf('/');
        string last = slash >= 0 ? parentPath[(slash + 1)..] : parentPath;
        return last.Length == 8 && last.All(c => Uri.IsHexDigit(c));
    }
}
