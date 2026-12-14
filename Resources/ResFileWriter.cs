using System.Text;

namespace XUI.Resources;

/// <summary>
/// Writes Windows .res resource files (DWORD-aligned entries).
/// </summary>
public static class ResFileWriter
{
    public static byte[] WriteToArray(IReadOnlyList<ResourceEntry> entries)
    {
        using var ms = new MemoryStream();
        Write(ms, entries);
        return ms.ToArray();
    }

    public static void Write(Stream output, IReadOnlyList<ResourceEntry> entries)
    {
        using var writer = new BinaryWriter(output, new UTF8Encoding(false), leaveOpen: true);
        foreach (var entry in entries)
        {
            long entryStart = writer.BaseStream.Position;
            writer.Write(0u); // reserved
            writer.Write((uint)entry.Data.Length);
            WriteKey(writer, entry.TypeId, entry.TypeName);
            WriteKey(writer, entry.NameId, entry.NameString);
            writer.Write(0u); // data version
            writer.Write((ushort)0x1030); // memory flags: moveable/pure/discardable
            writer.Write((ushort)entry.LanguageId);
            writer.Write(0u); // version
            writer.Write(0u); // characteristics
            writer.Write(entry.Data);
            PadTo4(writer, entryStart);
        }

        writer.Flush();
    }

    private static void WriteKey(BinaryWriter writer, int? id, string? name)
    {
        if (id is { } value)
        {
            // Integer IDs carry the high bit in .res type/name fields.
            writer.Write(0x80000000u | (uint)value);
            return;
        }

        long start = writer.BaseStream.Position;
        writer.Write(Encoding.Unicode.GetBytes((name ?? "") + '\0'));
        PadTo4(writer, start);
    }

    private static void PadTo4(BinaryWriter writer, long start)
    {
        long used = writer.BaseStream.Position - start;
        int pad = (int)((4 - (used % 4)) % 4);
        for (int i = 0; i < pad; i++)
        {
            writer.Write((byte)0);
        }
    }
}
