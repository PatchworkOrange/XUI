namespace XUI.PE;

/// <summary>
/// PE manipulation operations on in-memory copies ("Rebuilder" toolset):
/// certificate removal, directory zeroing, relocation wiping, Rich-header
/// zeroing, image-base change with relocation adjustment, and memory-dump
/// rebuilding into a file-aligned image. Operations that return byte[] clone
/// the source; checksum is refreshed where the layout stays file-shaped.
/// </summary>
public static class PeRebuilder
{
    private static int OptionalHeaderOffset(PeDeepInfo deep) => deep.Elfanew + 4 + 20;
    private static bool Is64(PeDeepInfo deep) => deep.Magic == 0x20B;

    /// <summary>
    /// File offset of data-directory entry <paramref name="index"/> (-1 if out of range).
    /// </summary>
    public static int DirectoryOffset(PeDeepInfo deep, int index)
    {
        if (index < 0 || index > 15)
        {
            return -1;
        }

        int opt = OptionalHeaderOffset(deep);
        return opt + (Is64(deep) ? 112 : 96) + index * 8;
    }

    private static ushort U16(byte[] b, long off) =>
        off >= 0 && off + 2 <= b.Length ? BitConverter.ToUInt16(b, (int)off) : (ushort)0;

    private static uint U32(byte[] b, long off) =>
        off >= 0 && off + 4 <= b.Length ? BitConverter.ToUInt32(b, (int)off) : 0;

    private static ulong U64(byte[] b, long off) =>
        off >= 0 && off + 8 <= b.Length ? BitConverter.ToUInt64(b, (int)off) : 0;

    /// <summary>
    /// Zeroes one data-directory entry and refreshes the checksum.
    /// </summary>
    public static byte[] ZeroDirectory(byte[] source, PeDeepInfo deep, int index)
    {
        byte[] copy = source.ToArray();
        int off = DirectoryOffset(deep, index);
        if (off >= 0 && off + 8 <= copy.Length)
        {
            Array.Clear(copy, off, 8);
        }

        PeChecksum.Fix(copy);
        return copy;
    }

    /// <summary>
    /// Removes the Authenticode certificate: zeroes the security directory,
    /// truncates the certificate bytes when they sit at EOF, and fixes the checksum.
    /// Note: removing a signature invalidates the file's signed status by design.
    /// </summary>
    public static byte[] RemoveCertificate(byte[] source, PeDeepInfo deep)
    {
        byte[] copy = source.ToArray();
        int off = DirectoryOffset(deep, 4);
        if (off >= 0 && off + 8 <= copy.Length)
        {
            Array.Clear(copy, off, 8);
        }

        if (deep.CertificateOffset >= 0 && deep.CertificateSize > 0
            && deep.CertificateOffset + deep.CertificateSize == source.Length
            && deep.CertificateOffset <= source.Length)
        {
            var trimmed = new byte[(int)deep.CertificateOffset];
            Array.Copy(copy, trimmed, trimmed.Length);
            copy = trimmed;
        }

        PeChecksum.Fix(copy);
        return copy;
    }

    /// <summary>
    /// Removes the base-relocation directory and sets RELOCS_STRIPPED.
    /// </summary>
    public static byte[] WipeRelocations(byte[] source, PeDeepInfo deep)
    {
        byte[] copy = ZeroDirectory(source, deep, 5);
        int coff = deep.Elfanew + 4;
        if (coff + 20 <= copy.Length)
        {
            ushort chars = U16(copy, coff + 18);
            PeChecksum.WriteU16(copy, coff + 18, (ushort)(chars | 0x0001));
        }

        PeChecksum.Fix(copy);
        return copy;
    }

    /// <summary>
    /// Zeroes the Rich header block in a working buffer (in place).
    /// </summary>
    public static void ZeroRichHeader(byte[] working, PeDeepInfo deep)
    {
        if (!deep.RichHeaderPresent || deep.RichOffset < 0)
        {
            return;
        }

        long start = Math.Min(deep.RichOffset, working.Length);
        long length = Math.Min(deep.RichLength, working.Length - start);
        if (length > 0)
        {
            Array.Clear(working, (int)start, (int)length);
        }
    }

    /// <summary>
    /// Changes ImageBase and adjusts every absolute address referenced by base
    /// relocations (DIR64/HIGHLOW) by the delta. Mutates <paramref name="target"/>
    /// in place and refreshes the checksum.
    /// </summary>
    public static PeRebaseResult ChangeImageBase(byte[] target, PeFileInfo info, PeDeepInfo deep, ulong newBase)
    {
        var warnings = new List<string>();
        ulong oldBase = info.ImageBase;
        if (newBase == oldBase)
        {
            return new PeRebaseResult(0, warnings);
        }

        ulong delta;
        unchecked
        {
            delta = newBase - oldBase;
        }

        int adjusted = 0;
        int skippedTypes = 0;
        var relocDir = deep.Directory(5);
        if (relocDir is not { Present: true })
        {
            warnings.Add("No base relocations: absolute addresses inside code/data cannot be adjusted automatically.");
        }
        else
        {
            int off = info.RvaToFileOffset(relocDir.Rva);
            long consumed = 0;
            while (off >= 0 && consumed + 8 <= relocDir.Size && off + consumed + 8 <= target.Length)
            {
                uint pageRva = U32(target, off + consumed);
                uint blockSize = U32(target, off + consumed + 4);
                if (blockSize < 8)
                {
                    break;
                }

                int count = ((int)blockSize - 8) / 2;
                for (int i = 0; i < count; i++)
                {
                    ushort entry = U16(target, off + consumed + 8 + i * 2L);
                    int type = entry >> 12;
                    uint siteRva = pageRva + (uint)(entry & 0x0FFF);
                    int siteOff = info.RvaToFileOffset(siteRva);
                    switch (type)
                    {
                        case 0: // ABSOLUTE padding
                            break;
                        case 10: // DIR64
                            if (siteOff >= 0 && siteOff + 8 <= target.Length)
                            {
                                ulong value = U64(target, siteOff);
                                unchecked
                                {
                                    value += delta;
                                }

                                PeChecksum.WriteU64(target, siteOff, value);
                                adjusted++;
                            }

                            break;
                        case 3: // HIGHLOW
                            if (siteOff >= 0 && siteOff + 4 <= target.Length)
                            {
                                uint value = U32(target, siteOff);
                                unchecked
                                {
                                    value += (uint)delta;
                                }

                                PeChecksum.WriteU32(target, siteOff, value);
                                adjusted++;
                            }

                            break;
                        default:
                            skippedTypes++;
                            break;
                    }
                }

                consumed += blockSize;
            }

            if (skippedTypes > 0)
            {
                warnings.Add($"{skippedTypes} relocations of other types (HIGH/LOW/etc.) were not adjusted.");
            }
        }

        int opt = OptionalHeaderOffset(deep);
        if (Is64(deep))
        {
            if (opt + 32 <= target.Length)
            {
                PeChecksum.WriteU64(target, opt + 24, newBase);
            }
        }
        else
        {
            if (opt + 32 <= target.Length)
            {
                PeChecksum.WriteU32(target, opt + 28, (uint)newBase);
            }
        }

        PeChecksum.Fix(target);
        return new PeRebaseResult(adjusted, warnings);
    }

    /// <summary>
    /// Rebuilds a loadable file image from a raw memory dump (sections mapped at
    /// their VAs, raw offsets meaningless): lays sections out at file-aligned raw
    /// offsets, fixes the section table and SizeOfHeaders, drops any certificate
    /// directory, and refreshes the checksum.
    /// </summary>
    public static byte[] RebuildDump(byte[] dump)
    {
        if (dump.Length < 0x40 || dump[0] != (byte)'M' || dump[1] != (byte)'Z')
        {
            throw new InvalidDataException("Not a PE memory dump (missing MZ header).");
        }

        int elfanew = (int)U32(dump, 0x3C);
        int coff = elfanew + 4;
        int opt = coff + 20;
        if (elfanew < 0 || coff + 28 > dump.Length || opt + 2 > dump.Length)
        {
            throw new InvalidDataException("Corrupt PE headers in dump.");
        }

        ushort magic = U16(dump, opt);
        bool is64 = magic == 0x20B;
        int numSections = U16(dump, coff + 2);
        ushort sizeOpt = U16(dump, coff + 16);
        uint fileAlign = U32(dump, opt + 36);
        if (fileAlign == 0 || (fileAlign & (fileAlign - 1)) != 0)
        {
            fileAlign = 0x200;
        }

        uint sizeHeaders = U32(dump, opt + 60);
        int sectionTable = opt + sizeOpt;

        static uint Align(uint value, uint alignment) =>
            alignment == 0 ? value : (value + alignment - 1) / alignment * alignment;

        uint cursor = Align(sizeHeaders, fileAlign);
        var layouts = new List<(int Index, uint Va, uint CopyLen, uint NewOff, uint NewSize)>();
        for (int i = 0; i < numSections; i++)
        {
            long s = sectionTable + i * 40L;
            if (s + 40 > dump.Length)
            {
                break;
            }

            uint vSize = U32(dump, s + 8);
            uint vAddr = U32(dump, s + 12);
            uint copyLen = vSize;
            if (vAddr >= dump.Length)
            {
                copyLen = 0;
            }
            else
            {
                copyLen = Math.Min(copyLen, (uint)(dump.Length - vAddr));
            }

            uint newSize = copyLen == 0 ? 0 : Align(copyLen, fileAlign);
            layouts.Add((i, vAddr, copyLen, cursor, newSize));
            cursor += newSize;
        }

        uint total = Math.Max(cursor, Align(sizeHeaders, fileAlign));
        if (total > 512u * 1024 * 1024)
        {
            throw new InvalidDataException("Rebuilt image would be implausibly large.");
        }

        var result = new byte[(int)total];
        Array.Copy(dump, 0, result, 0, (int)Math.Min(sizeHeaders, (uint)result.Length));

        int dirStart = opt + (is64 ? 112 : 96);
        foreach (var layout in layouts)
        {
            if (layout.CopyLen > 0)
            {
                Array.Copy(dump, (long)layout.Va, result, layout.NewOff, (long)layout.CopyLen);
            }

            long s = sectionTable + layout.Index * 40L;
            PeChecksum.WriteU32(result, (int)s + 16, layout.NewSize);
            PeChecksum.WriteU32(result, (int)s + 20, layout.NewOff);
        }

        PeChecksum.WriteU32(result, opt + 60, Align(sizeHeaders, fileAlign));
        // Certificates are file-scoped; a memory dump has none.
        if (dirStart + 4 * 8 + 8 <= result.Length)
        {
            Array.Clear(result, dirStart + 4 * 8, 8);
        }

        PeChecksum.Fix(result);
        return result;
    }
}
