using System.Text;

namespace XUI.PE;

/// <summary>
/// Tolerant deep PE parser layered over <see cref="PeFileInfo"/> raw bytes.
/// Every read is bounds-checked; malformed/truncated files yield partial info.
/// </summary>
public static partial class PeDeepParser
{
    private static readonly string[] DirectoryNames =
    [
        "Export", "Import", "Resource", "Exception", "Security (certificate)",
        "Base relocation", "Debug", "Architecture", "Global pointer", "TLS",
        "Load config", "Bound import", "IAT", "Delay import", ".NET (COM descriptor)", "Reserved",
    ];

    private static readonly (ushort Bit, string Name)[] CharacteristicFlags =
    [
        (0x0001, "RELOCS_STRIPPED"), (0x0002, "EXECUTABLE_IMAGE"), (0x0004, "LINE_NUMS_STRIPPED"),
        (0x0008, "LOCAL_SYMS_STRIPPED"), (0x0020, "LARGE_ADDRESS_AWARE"), (0x0100, "32BIT_MACHINE"),
        (0x0200, "DEBUG_STRIPPED"), (0x1000, "SYSTEM"), (0x2000, "DLL"), (0x4000, "UP_SYSTEM_ONLY"),
    ];

    private static readonly (ushort Bit, string Name)[] DllCharacteristicFlags =
    [
        (0x0020, "HIGH_ENTROPY_VA"), (0x0040, "DYNAMIC_BASE"), (0x0080, "FORCE_INTEGRITY"),
        (0x0100, "NX_COMPAT"), (0x0200, "NO_ISOLATION"), (0x0400, "NO_SEH"), (0x0800, "NO_BIND"),
        (0x1000, "APPCONTAINER"), (0x2000, "WDM_DRIVER"), (0x4000, "GUARD_CF"),
        (0x8000, "TERMINAL_SERVER_AWARE"),
    ];

    private static readonly (uint Bit, string Name)[] SectionFlagNames =
    [
        (0x00000020, "CODE"), (0x00000040, "INITIALIZED_DATA"), (0x00000080, "UNINITIALIZED_DATA"),
        (0x02000000, "DISCARDABLE"), (0x04000000, "NOT_CACHED"), (0x08000000, "NOT_PAGED"),
        (0x10000000, "SHARED"), (0x20000000, "EXECUTE"), (0x40000000, "READ"), (0x80000000, "WRITE"),
    ];

    public static PeDeepInfo Parse(PeFileInfo info)
    {
        byte[] b = info.Bytes;
        ushort U16(long off) => off >= 0 && off + 2 <= b.Length ? BitConverter.ToUInt16(b, (int)off) : (ushort)0;
        uint U32(long off) => off >= 0 && off + 4 <= b.Length ? BitConverter.ToUInt32(b, (int)off) : 0;
        ulong U64(long off) => off >= 0 && off + 8 <= b.Length ? BitConverter.ToUInt64(b, (int)off) : 0;
        string CStr(long off, int max = 1024)
        {
            if (off < 0 || off >= b.Length)
            {
                return "";
            }

            int end = (int)Math.Min(b.Length, off + max);
            int i = (int)off;
            while (i < end && b[i] != 0)
            {
                i++;
            }

            return Encoding.ASCII.GetString(b, (int)off, i - (int)off);
        }

        string FixedName(long off, int len)
        {
            if (off < 0 || off >= b.Length)
            {
                return "";
            }

            int actual = (int)Math.Min(len, b.Length - off);
            return Encoding.ASCII.GetString(b, (int)off, actual).TrimEnd('\0');
        }

        int RvaToOffset(ulong rva)
        {
            foreach (var s in info.Sections)
            {
                ulong start = s.VirtualAddress - info.ImageBase;
                ulong span = Math.Max((ulong)s.VirtualSize, (ulong)s.RawSize);
                if (rva >= start && rva < start + span)
                {
                    return s.RawOffset + (int)(rva - start);
                }
            }

            // Headers map 1:1; also a tolerant fallback for unmapped RVAs inside the file.
            return rva < (ulong)b.Length ? (int)rva : -1;
        }

        var deep = new PeDeepInfoBuilder(b, info, U16, U32, U64, CStr, FixedName, RvaToOffset);
        return deep.Run();
    }
}
