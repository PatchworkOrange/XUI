using System.Text;

namespace XUI.Resources;

/// <summary>
/// Builds a complete .rsrc section image (directory tree + data entries + blobs)
/// for a given section RVA, sorted per PE convention (named entries first,
/// then numeric IDs ascending) with DWORD-aligned directories and 8-byte
/// aligned data blobs.
/// </summary>
public static partial class ResourceSectionBuilder
{
    public static byte[] Build(IReadOnlyList<ResourceEntry> entries, uint sectionRva)
    {
        var types = GroupEntries(entries);

        // Layout planning: assign offsets for directories first.
        int rootSize = 16 + types.Count * 8;
        int offset = rootSize;
        var typeDirOffsets = new Dictionary<TypeGroup, int>();
        foreach (var typeGroup in types)
        {
            typeDirOffsets[typeGroup] = offset;
            offset += 16 + typeGroup.Names.Count * 8;
        }

        var nameDirOffsets = new Dictionary<NameGroup, int>();
        foreach (var typeGroup in types)
        {
            foreach (var nameGroup in typeGroup.Names)
            {
                nameDirOffsets[nameGroup] = offset;
                offset += 16 + nameGroup.Languages.Count * 8;
            }
        }

        int dataEntryStart = offset;
        offset += types.Sum(t => t.Names.Sum(n => n.Languages.Count)) * 16;
        offset = Align(offset, 4);

        // Name strings (for named types/names) live after the data entries.
        var stringOffsets = new Dictionary<string, int>();
        int StringOffsetFor(string name)
        {
            if (stringOffsets.TryGetValue(name, out int existing))
            {
                return existing;
            }

            int at = offset;
            stringOffsets[name] = at;
            offset += Encoding.Unicode.GetByteCount(name) + 2;
            offset = Align(offset, 4);
            return at;
        }

        foreach (var typeGroup in types)
        {
            if (typeGroup.Key is string typeName)
            {
                StringOffsetFor(typeName);
            }

            foreach (var nameGroup in typeGroup.Names)
            {
                if (nameGroup.Key is string nameString)
                {
                    StringOffsetFor(nameString);
                }
            }
        }

        // Blob offsets (8-byte aligned).
        var blobOffsets = new Dictionary<LangEntry, int>();
        foreach (var typeGroup in types)
        {
            foreach (var nameGroup in typeGroup.Names)
            {
                foreach (var lang in nameGroup.Languages)
                {
                    offset = Align(offset, 8);
                    blobOffsets[lang] = offset;
                    offset += lang.Data.Length;
                }
            }
        }

        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms, new UTF8Encoding(false), leaveOpen: true);

        void WriteDirectoryHeader(int namedCount, int idCount)
        {
            writer.Write(0u);
            writer.Write(0u);
            writer.Write((ushort)0);
            writer.Write((ushort)0);
            writer.Write((ushort)namedCount);
            writer.Write((ushort)idCount);
        }

        void WriteEntryField(object key, int targetOffset)
        {
            if (key is int id)
            {
                writer.Write((uint)id);
            }
            else
            {
                writer.Write(0x80000000u | (uint)stringOffsets[(string)key]);
            }

            writer.Write(0x80000000u | (uint)targetOffset);
        }

        void WriteDataEntryField(object key, LangEntry lang)
        {
            if (key is int id)
            {
                writer.Write((uint)id);
            }
            else
            {
                writer.Write(0x80000000u | (uint)stringOffsets[(string)key]);
            }

            writer.Write((uint)blobOffsets[lang]);
        }

        int CountNamed(IEnumerable<object> keys) => keys.Count(k => k is string);
        int CountIds(IEnumerable<object> keys) => keys.Count(k => k is int);

        // Root directory (types).
        WriteDirectoryHeader(CountNamed(types.Select(t => t.Key)), CountIds(types.Select(t => t.Key)));
        foreach (var typeGroup in types)
        {
            WriteEntryField(typeGroup.Key, typeDirOffsets[typeGroup]);
        }

        // Type directories (names).
        foreach (var typeGroup in types)
        {
            Seek(writer, typeDirOffsets[typeGroup]);
            WriteDirectoryHeader(
                CountNamed(typeGroup.Names.Select(n => n.Key)),
                CountIds(typeGroup.Names.Select(n => n.Key)));
            foreach (var nameGroup in typeGroup.Names)
            {
                WriteEntryField(nameGroup.Key, nameDirOffsets[nameGroup]);
            }
        }

        // Name directories (languages) + data entries.
        int dataEntryOffset = dataEntryStart;
        foreach (var typeGroup in types)
        {
            foreach (var nameGroup in typeGroup.Names)
            {
                Seek(writer, nameDirOffsets[nameGroup]);
                WriteDirectoryHeader(0, nameGroup.Languages.Count);
                foreach (var lang in nameGroup.Languages)
                {
                    // Data-entry reference (offset field without the subdirectory bit).
                    if (lang is { } current)
                    {
                        // language ID is the entry name field
                        writer.Write((uint)current.LanguageId);
                        writer.Write((uint)dataEntryOffset);
                        dataEntryOffset += 16;
                    }
                }
            }
        }

        // Data entries.
        Seek(writer, dataEntryStart);
        foreach (var typeGroup in types)
        {
            foreach (var nameGroup in typeGroup.Names)
            {
                foreach (var lang in nameGroup.Languages)
                {
                    writer.Write(sectionRva + (uint)blobOffsets[lang]);
                    writer.Write((uint)lang.Data.Length);
                    writer.Write((uint)lang.CodePage);
                    writer.Write(0u);
                }
            }
        }

        // Name strings.
        foreach (var (name, at) in stringOffsets)
        {
            Seek(writer, at);
            writer.Write((ushort)name.Length);
            writer.Write(Encoding.Unicode.GetBytes(name));
        }

        // Blobs.
        foreach (var typeGroup in types)
        {
            foreach (var nameGroup in typeGroup.Names)
            {
                foreach (var lang in nameGroup.Languages)
                {
                    Seek(writer, blobOffsets[lang]);
                    writer.Write(lang.Data);
                }
            }
        }

        writer.Flush();
        return ms.ToArray();
    }

    private static void Seek(BinaryWriter writer, int offset)
    {
        if (writer.BaseStream.Position != offset)
        {
            writer.BaseStream.Position = offset;
        }
    }

    private static int Align(int value, int alignment) =>
        (value + alignment - 1) / alignment * alignment;

    private static List<TypeGroup> GroupEntries(IReadOnlyList<ResourceEntry> entries)
    {
        static object KeyOf(int? id, string? name) =>
            id.HasValue ? id.Value : name != null ? name : 0;

        var typeMap = new Dictionary<object, Dictionary<object, List<LangEntry>>>();
        foreach (var entry in entries)
        {
            var typeKey = KeyOf(entry.TypeId, entry.TypeName);
            var nameKey = KeyOf(entry.NameId, entry.NameString);
            if (!typeMap.TryGetValue(typeKey, out var names))
            {
                names = new Dictionary<object, List<LangEntry>>();
                typeMap[typeKey] = names;
            }

            if (!names.TryGetValue(nameKey, out var langs))
            {
                langs = new List<LangEntry>();
                names[nameKey] = langs;
            }

            langs.Add(new LangEntry(entry.LanguageId, entry.CodePage, entry.Data));
        }

        static List<T> SortKeys<T>(IEnumerable<KeyValuePair<object, T>> items) =>
            items.OrderBy(kv => kv.Key is string ? 0 : 1)
                .ThenBy(kv => kv.Key is string s ? s : "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(kv => kv.Key is int i ? i : 0)
                .Select(kv => kv.Value)
                .ToList();

        var result = new List<TypeGroup>();
        foreach (var (typeKey, names) in typeMap.OrderBy(kv => kv.Key is string ? 0 : 1)
                     .ThenBy(kv => kv.Key is string s ? s : "", StringComparer.OrdinalIgnoreCase)
                     .ThenBy(kv => kv.Key is int i ? i : 0))
        {
            var nameGroups = SortKeys(names)
                .Select(langs => new NameGroup(
                    names.First(kv => ReferenceEquals(kv.Value, langs)).Key,
                    langs.OrderBy(l => l.LanguageId).ToList()))
                .ToList();
            result.Add(new TypeGroup(typeKey, nameGroups));
        }

        return result;
    }
}
