using System.Text;

namespace XUI.Resources;

/// <summary>
/// Extracts resources from a PE file by walking the .rsrc directory tree
/// (type → name → language → data entry). Tolerant of malformed files:
/// unmapped RVAs are skipped.
/// </summary>
public static partial class PeResourceExtractor
{
    public static List<ResourceEntry> Extract(byte[] peBytes, string? sourcePath = null) =>
        Extract(new MemoryStream(peBytes), sourcePath);

    public static List<ResourceEntry> Extract(Stream stream, string? sourcePath = null)
    {
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        byte[] b = ms.ToArray();
        var result = new List<ResourceEntry>();
        if (b.Length < 0x40 || b[0] != (byte)'M' || b[1] != (byte)'Z')
        {
            return result;
        }

        uint U32(long off) => off >= 0 && off + 4 <= b.Length ? BitConverter.ToUInt32(b, (int)off) : 0;
        ushort U16(long off) => off >= 0 && off + 2 <= b.Length ? BitConverter.ToUInt16(b, (int)off) : (ushort)0;

        int elfanew = (int)U32(0x3C);
        int coff = elfanew + 4;
        int opt = coff + 20;
        if (elfanew < 0 || opt + 2 > b.Length)
        {
            return result;
        }

        ushort magic = U16(opt);
        bool is64 = magic == 0x20B;
        int numSections = U16(coff + 2);
        ushort sizeOpt = U16(coff + 16);
        int dirStart = opt + (is64 ? 112 : 96);
        uint resourceRva = U32(dirStart + 2 * 8);
        uint resourceSize = U32(dirStart + 2 * 8 + 4);
        if (resourceRva == 0)
        {
            return result;
        }

        var sections = new List<Section>();
        int sectionTable = opt + sizeOpt;
        for (int i = 0; i < numSections; i++)
        {
            long s = sectionTable + i * 40L;
            if (s + 40 > b.Length)
            {
                break;
            }

            sections.Add(new Section(U32(s + 12), U32(s + 8), U32(s + 16), U32(s + 20)));
        }

        int RvaToOffset(uint rva)
        {
            foreach (var s in sections)
            {
                uint span = Math.Max(s.VirtualSize, s.RawSize);
                if (rva >= s.VirtualAddress && rva < s.VirtualAddress + span)
                {
                    return (int)(s.RawOffset + (rva - s.VirtualAddress));
                }
            }

            return rva < b.Length ? (int)rva : -1;
        }

        int resourceOffset = RvaToOffset(resourceRva);
        if (resourceOffset < 0)
        {
            return result;
        }

        string ReadUnicodeString(int relativeOffset)
        {
            long off = (long)resourceOffset + relativeOffset;
            if (off < 0 || off + 2 > b.Length)
            {
                return "";
            }

            ushort length = U16(off);
            int start = (int)off + 2;
            int available = Math.Min(length * 2, b.Length - start);
            return available <= 0 ? "" : Encoding.Unicode.GetString(b, start, available);
        }

        void Walk(long dirOffset, int level, int? typeId, string? typeName, int? nameId, string? nameString)
        {
            if (level > 3 || dirOffset < 0 || dirOffset + 16 > b.Length || result.Count >= 10000)
            {
                return;
            }

            int named = U16(dirOffset + 12);
            int idCount = U16(dirOffset + 14);
            int total = named + idCount;
            for (int i = 0; i < total; i++)
            {
                long entry = dirOffset + 16 + i * 8L;
                if (entry + 8 > b.Length)
                {
                    break;
                }

                uint nameField = U32(entry);
                uint dataField = U32(entry + 4);
                bool hasString = (nameField & 0x80000000) != 0;
                int? childId = hasString ? null : (int)(nameField & 0x7FFFFFFF);
                string? childName = hasString ? ReadUnicodeString((int)(nameField & 0x7FFFFFFF)) : null;

                if ((dataField & 0x80000000) != 0)
                {
                    long subDir = (long)resourceOffset + (dataField & 0x7FFFFFFF);
                    if (level == 0)
                    {
                        Walk(subDir, level + 1, childId, childName, null, null);
                    }
                    else if (level == 1)
                    {
                        Walk(subDir, level + 1, typeId, typeName, childId, childName);
                    }
                    else
                    {
                        Walk(subDir, level + 1, typeId, typeName, nameId, nameString);
                    }
                }
                else
                {
                    long dataEntry = (long)resourceOffset + dataField;
                    if (dataEntry + 16 > b.Length)
                    {
                        continue;
                    }

                    uint dataRva = U32(dataEntry);
                    uint size = U32(dataEntry + 4);
                    uint codePage = U32(dataEntry + 8);
                    int dataOffset = RvaToOffset(dataRva);
                    if (dataOffset < 0 || dataOffset + size > b.Length)
                    {
                        continue;
                    }

                    int language = level == 2 && childId != null ? childId.Value : 0;
                    result.Add(new ResourceEntry
                    {
                        TypeId = typeId,
                        TypeName = typeName,
                        NameId = nameId,
                        NameString = nameString,
                        LanguageId = language,
                        CodePage = (int)codePage,
                        Data = b.AsSpan(dataOffset, (int)size).ToArray(),
                        SourcePath = sourcePath,
                    });
                }
            }
        }

        Walk(resourceOffset, 0, null, null, null, null);
        return result;
    }
}
