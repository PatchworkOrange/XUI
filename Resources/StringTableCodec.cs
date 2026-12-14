using System.Text;

namespace XUI.Resources;

/// <summary>
/// RT_STRING string-table blocks: a block holds 16 strings (IDs blockIndex*16 + slot),
/// each length-prefixed (WORD character count) UTF-16LE, no terminators.
/// </summary>
public static class StringTableCodec
{
    public static List<ResourceEntry> BuildResources(
        IReadOnlyList<(int Id, string Text)> strings, int languageId = 1033)
    {
        var byBlock = new Dictionary<int, string?[]>();
        foreach (var (id, text) in strings)
        {
            int block = (id >> 4) & 0x7FFF;
            if (!byBlock.TryGetValue(block, out var slots))
            {
                slots = new string?[16];
                byBlock[block] = slots;
            }

            if (id >= 0 && id < int.MaxValue)
            {
                slots[id & 0xF] = text;
            }
        }

        var result = new List<ResourceEntry>();
        foreach (var (block, slots) in byBlock.OrderBy(kv => kv.Key))
        {
            using var ms = new MemoryStream();
            using var writer = new BinaryWriter(ms, new UTF8Encoding(false), leaveOpen: true);
            writer.Write((ushort)16);
            foreach (string? slot in slots)
            {
                string text = slot ?? "";
                writer.Write((ushort)text.Length);
                writer.Write(Encoding.Unicode.GetBytes(text));
            }

            writer.Flush();
            result.Add(new ResourceEntry
            {
                TypeId = ResourceTypeIds.String,
                NameId = block,
                LanguageId = languageId,
                Data = ms.ToArray(),
            });
        }

        return result;
    }

    /// <summary>
    /// Decodes one string-table block into its 16 slot strings.
    /// </summary>
    public static List<string> ParseBlock(byte[] data)
    {
        var result = new List<string>();
        int pos = 0;
        if (data.Length < 2)
        {
            return result;
        }

        int count = BitConverter.ToUInt16(data, 0);
        pos = 2;
        for (int i = 0; i < count; i++)
        {
            if (pos + 2 > data.Length)
            {
                result.Add("");
                continue;
            }

            int length = BitConverter.ToUInt16(data, pos);
            pos += 2;
            int byteCount = Math.Min(length * 2, Math.Max(0, data.Length - pos));
            result.Add(Encoding.Unicode.GetString(data, pos, byteCount));
            pos += byteCount;
        }

        return result;
    }
}
