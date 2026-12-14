using System.Reflection.PortableExecutable;
using System.Text;

namespace XUI.PE;

/// <summary>
/// PE export/import reader: sections, exports (including unnamed ordinal-only
/// entries and forwarder strings), and imports with IAT slot addresses.
/// </summary>
public static class PeFileReader
{
    public static PeFileInfo Read(string path) => Read(File.ReadAllBytes(path), path);

    /// <summary>
    /// Parses already-loaded bytes (e.g. an in-memory edited copy).
    /// </summary>
    public static PeFileInfo Read(byte[] bytes, string path)
    {
        using var ms = new MemoryStream(bytes);
        using var pe = new PEReader(ms);
        var headers = pe.PEHeaders;
        var coff = headers.CoffHeader;
        var oh = headers.PEHeader
            ?? throw new InvalidDataException("Not a PE file (no optional header).");

        bool is64 = coff.Machine == Machine.Amd64;
        string machine = coff.Machine switch
        {
            Machine.Amd64 => "x64",
            Machine.I386 => "x86",
            Machine.Arm64 => "ARM64",
            Machine.Arm => "ARM",
            _ => coff.Machine.ToString(),
        };

        ulong imageBase = oh.ImageBase;
        var info = new PeFileInfo
        {
            Path = path,
            Bytes = bytes,
            Is64Bit = is64,
            Machine = machine,
            ImageBase = imageBase,
            EntryPoint = imageBase + (ulong)oh.AddressOfEntryPoint,
        };

        foreach (var s in headers.SectionHeaders)
        {
            info.Sections.Add(new PeSectionInfo(
                s.Name.ToString(),
                imageBase + (ulong)s.VirtualAddress,
                s.VirtualSize,
                s.SizeOfRawData,
                s.PointerToRawData,
                (s.SectionCharacteristics & SectionCharacteristics.MemExecute) != 0));
        }

        int VaToOffset(ulong va)
        {
            ulong rva = va - imageBase;
            if (rva < (ulong)oh.SizeOfHeaders && va >= imageBase)
            {
                return (int)rva;
            }

            foreach (var s in info.Sections)
            {
                ulong start = s.VirtualAddress - imageBase;
                ulong span = Math.Max((ulong)s.VirtualSize, (ulong)s.RawSize);
                if (rva >= start && rva < start + span)
                {
                    return s.RawOffset + (int)(rva - start);
                }
            }

            return -1;
        }

        string ReadCString(int offset)
        {
            if (offset < 0 || offset >= bytes.Length)
            {
                return "";
            }

            int end = offset;
            while (end < bytes.Length && bytes[end] != 0 && end - offset < 1024)
            {
                end++;
            }

            return Encoding.ASCII.GetString(bytes, offset, end - offset);
        }

        int U32(int off) => off >= 0 && off + 4 <= bytes.Length ? BitConverter.ToInt32(bytes, off) : 0;
        int U16(int off) => off >= 0 && off + 2 <= bytes.Length ? BitConverter.ToUInt16(bytes, off) : 0;

        // --- imports ---
        int importDirRva = oh.ImportTableDirectory.RelativeVirtualAddress;
        if (importDirRva != 0)
        {
            int dirOff = VaToOffset(imageBase + (ulong)importDirRva);
            int entrySize = is64 ? 8 : 4;
            for (int i = 0; i < 512 && dirOff + i * 20 + 20 <= bytes.Length; i++)
            {
                int d = dirOff + i * 20;
                int oft = U32(d);
                int nameRva = U32(d + 12);
                int ft = U32(d + 16);
                if (oft == 0 && nameRva == 0 && ft == 0)
                {
                    break;
                }

                string dll = ReadCString(VaToOffset(imageBase + (ulong)nameRva));
                int thunkRva = oft != 0 ? oft : ft;
                int thunkOff = VaToOffset(imageBase + (ulong)thunkRva);
                for (int j = 0; j < 20000 && thunkOff >= 0; j++)
                {
                    int eOff = thunkOff + j * entrySize;
                    if (eOff + entrySize > bytes.Length)
                    {
                        break;
                    }

                    ulong val = is64 ? BitConverter.ToUInt64(bytes, eOff) : BitConverter.ToUInt32(bytes, eOff);
                    if (val == 0)
                    {
                        break;
                    }

                    ulong iatVa = ft != 0 ? imageBase + (ulong)ft + (ulong)(j * entrySize) : 0;
                    bool byOrdinal = is64 ? (val & 0x8000000000000000UL) != 0 : (val & 0x80000000UL) != 0;
                    if (byOrdinal)
                    {
                        info.Imports.Add(new PeImportEntry(dll, null, (int)(val & 0xFFFF), iatVa));
                    }
                    else
                    {
                        int nameOff = VaToOffset(imageBase + (val & 0x7FFFFFFFUL));
                        info.Imports.Add(new PeImportEntry(
                            dll, nameOff >= 0 ? ReadCString(nameOff + 2) : "?", null, iatVa));
                    }
                }
            }
        }

        // --- exports (named + ordinal-only + forwarders) ---
        int exportDirRva = oh.ExportTableDirectory.RelativeVirtualAddress;
        int exportDirSize = oh.ExportTableDirectory.Size;
        if (exportDirRva != 0)
        {
            int dirOff = VaToOffset(imageBase + (ulong)exportDirRva);
            if (dirOff >= 0 && dirOff + 40 <= bytes.Length)
            {
                int ordinalBase = U32(dirOff + 16);
                int numFuncs = U32(dirOff + 20);
                int numNames = U32(dirOff + 24);
                int addrFuncs = U32(dirOff + 28);
                int addrNames = U32(dirOff + 32);
                int addrOrds = U32(dirOff + 36);
                int namesOff = VaToOffset(imageBase + (ulong)addrNames);
                int ordsOff = VaToOffset(imageBase + (ulong)addrOrds);
                int funcsOff = VaToOffset(imageBase + (ulong)addrFuncs);

                var nameByOrdinal = new Dictionary<int, string>();
                for (int i = 0; i < Math.Min(numNames, 200000); i++)
                {
                    if (namesOff < 0 || ordsOff < 0)
                    {
                        break;
                    }

                    int nameRva = U32(namesOff + i * 4);
                    int ord = U16(ordsOff + i * 2);
                    if (ord < 0 || ord >= numFuncs)
                    {
                        continue;
                    }

                    nameByOrdinal[ord] = ReadCString(VaToOffset(imageBase + (ulong)nameRva));
                }

                for (int i = 0; i < Math.Min(numFuncs, 200000); i++)
                {
                    if (funcsOff < 0)
                    {
                        break;
                    }

                    uint funcRva = (uint)U32(funcsOff + i * 4);
                    if (funcRva == 0)
                    {
                        continue;
                    }

                    string? forwarder = null;
                    if (funcRva >= exportDirRva && funcRva < exportDirRva + exportDirSize)
                    {
                        forwarder = ReadCString(VaToOffset(imageBase + funcRva));
                    }

                    nameByOrdinal.TryGetValue(i, out string? name);
                    info.Exports.Add(new PeExportEntry(
                        ordinalBase + i, string.IsNullOrEmpty(name) ? null : name,
                        funcRva, imageBase + funcRva, forwarder));
                }

                info.Exports.Sort((a, b) => a.Ordinal.CompareTo(b.Ordinal));
            }
        }

        return info;
    }
}
