using System.Text;

namespace XUI.Resources;

/// <summary>
/// Reads Windows .res resource files written by <see cref="ResFileWriter"/> (and compatible writers).
/// </summary>
public static class ResFileReader
{
    public static List<ResourceEntry> Read(byte[] bytes) => Read(new MemoryStream(bytes));

    public static List<ResourceEntry> Read(Stream stream)
    {
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        byte[] bytes = ms.ToArray();
        var result = new List<ResourceEntry>();
        int pos = 0;

        uint U32() => BitConverter.ToUInt32(bytes, pos);
        ushort U16() => BitConverter.ToUInt16(bytes, pos);

        void Align4(int entryStart)
        {
            int used = pos - entryStart;
            pos += (4 - (used % 4)) % 4;
        }

        (int? Id, string? Name) ReadKey(int entryStart)
        {
            uint raw = U32();
            pos += 4;
            if ((raw & 0x80000000) != 0)
            {
                return ((int)(raw & 0x7FFFFFFF), null);
            }

            int start = pos - 4;
            int end = start;
            while (end + 1 < bytes.Length && !(bytes[end] == 0 && bytes[end + 1] == 0))
            {
                end += 2;
            }

            string name = Encoding.Unicode.GetString(bytes, start, Math.Max(0, end - start));
            pos = end + 2;
            Align4(entryStart);
            return (null, name);
        }

        while (pos + 16 <= bytes.Length)
        {
            int entryStart = pos;
            pos += 4; // reserved
            uint dataSize = U32();
            pos += 4;
            var (typeId, typeName) = ReadKey(entryStart);
            var (nameId, nameString) = ReadKey(entryStart);
            pos += 4; // data version
            pos += 2; // memory flags
            ushort language = U16();
            pos += 2;
            pos += 4; // version
            pos += 4; // characteristics
            if (pos + dataSize > bytes.Length)
            {
                throw new InvalidDataException("Corrupt .res file: entry data out of range.");
            }

            byte[] data = bytes.AsSpan(pos, (int)dataSize).ToArray();
            pos += (int)dataSize;
            Align4(entryStart);
            result.Add(new ResourceEntry
            {
                TypeId = typeId,
                TypeName = typeName,
                NameId = nameId,
                NameString = nameString,
                LanguageId = language,
                Data = data,
            });
        }

        return result;
    }
}
