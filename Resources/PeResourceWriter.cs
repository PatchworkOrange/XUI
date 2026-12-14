using XUI.PE;

namespace XUI.Resources;

/// <summary>
/// Rebuilds a PE file's resource section from a new entry list: the new .rsrc
/// blob is appended at a file-aligned offset, the section header and data
/// directory are repointed, SizeOfImage is recomputed and the checksum fixed.
/// If the file has an Authenticode certificate at EOF it is stripped first
/// (with a warning), since appending would otherwise corrupt its placement.
/// When the PE has no .rsrc section, one is added if header slack allows.
/// </summary>
public static class PeResourceWriter
{
    public static PeResourceWriteResult ReplaceResources(
        byte[] peBytes,
        IReadOnlyList<ResourceEntry> entries)
    {
        byte[] b = peBytes;
        var warnings = new List<string>();

        uint U32(long off) => off >= 0 && off + 4 <= b.Length ? BitConverter.ToUInt32(b, (int)off) : 0;
        ushort U16(long off) => off >= 0 && off + 2 <= b.Length ? BitConverter.ToUInt16(b, (int)off) : (ushort)0;

        if (b.Length < 0x40 || b[0] != (byte)'M' || b[1] != (byte)'Z')
        {
            throw new InvalidDataException("Not a PE file (missing MZ header).");
        }

        int elfanew = (int)U32(0x3C);
        int coff = elfanew + 4;
        int opt = coff + 20;
        if (elfanew < 0 || opt + 2 > b.Length)
        {
            throw new InvalidDataException("Corrupt PE headers.");
        }

        bool is64 = U16(opt) == 0x20B;
        int numSections = U16(coff + 2);
        ushort sizeOpt = U16(coff + 16);
        uint sectionAlignment = U32(opt + 32);
        if (sectionAlignment == 0)
        {
            sectionAlignment = 0x1000;
        }

        uint fileAlignment = U32(opt + 36);
        if (fileAlignment == 0 || (fileAlignment & (fileAlignment - 1)) != 0)
        {
            fileAlignment = 0x200;
        }

        int sectionTable = opt + sizeOpt;
        int dirStart = opt + (is64 ? 112 : 96);

        static uint AlignUp(uint value, uint alignment) =>
            (value + alignment - 1) / alignment * alignment;

        // Strip the certificate table if present (it must sit at EOF).
        uint certOffset = U32(dirStart + 4 * 8);
        uint certSize = U32(dirStart + 4 * 8 + 4);
        int baseLength = b.Length;
        if (certSize > 0 && certOffset > 0 && certOffset <= b.Length)
        {
            warnings.Add("Stripped the Authenticode certificate (the rebuilt PE is no longer signed).");
            baseLength = (int)certOffset;
        }

        // Locate the .rsrc section (if any).
        int rsrcIndex = -1;
        uint rsrcVa = 0;
        uint resourceRva = U32(dirStart + 2 * 8);
        string SectionName(int i)
        {
            long off = (long)sectionTable + i * 40L;
            if (off < 0 || off + 8 > b.Length)
            {
                return "";
            }

            return System.Text.Encoding.ASCII.GetString(b, (int)off, 8).TrimEnd('\0');
        }

        for (int i = 0; i < numSections; i++)
        {
            if (SectionName(i) == ".rsrc")
            {
                rsrcIndex = i;
                rsrcVa = U32((long)sectionTable + i * 40L + 12);
                break;
            }
        }

        if (rsrcIndex < 0)
        {
            if (entries.Count == 0)
            {
                return new PeResourceWriteResult(b.ToArray(), warnings);
            }

            // Need slack for one more 40-byte section header.
            long firstRaw = long.MaxValue;
            for (int i = 0; i < numSections; i++)
            {
                uint rawPtr = U32((long)sectionTable + i * 40L + 20);
                if (rawPtr > 0)
                {
                    firstRaw = Math.Min(firstRaw, rawPtr);
                }
            }

            long tableEnd = sectionTable + (numSections + 1) * 40L;
            if (firstRaw != long.MaxValue && tableEnd > firstRaw)
            {
                throw new InvalidOperationException(
                    "This PE has no .rsrc section and no room for a new section header — cannot add resources.");
            }

            uint maxVaEnd = 0;
            for (int i = 0; i < numSections; i++)
            {
                uint va = U32((long)sectionTable + i * 40L + 12);
                uint vsize = U32((long)sectionTable + i * 40L + 8);
                maxVaEnd = Math.Max(maxVaEnd, va + AlignUp(Math.Max(vsize, 1), sectionAlignment));
            }

            rsrcIndex = numSections;
            rsrcVa = AlignUp(Math.Max(maxVaEnd, sectionAlignment), sectionAlignment);
            numSections++;
        }

        byte[] result;
        if (entries.Count == 0)
        {
            result = b.AsSpan(0, baseLength).ToArray();
            // Zero the resource directory and section sizes.
            if (rsrcIndex > 0 || U32(dirStart + 2 * 8) != 0)
            {
                long secOff = (long)sectionTable + (rsrcIndex >= numSections ? numSections - 1 : rsrcIndex) * 40L;
                if (rsrcIndex < 9999 && secOff + 40 <= result.Length && U32(secOff + 12) == rsrcVa)
                {
                    PeChecksum.WriteU32(result, (int)secOff + 8, 0);
                    PeChecksum.WriteU32(result, (int)secOff + 16, 0);
                    PeChecksum.WriteU32(result, (int)secOff + 20, 0);
                }
            }

            PeChecksum.WriteU32(result, dirStart + 2 * 8, 0);
            PeChecksum.WriteU32(result, dirStart + 2 * 8 + 4, 0);
            if (certSize > 0)
            {
                PeChecksum.WriteU32(result, dirStart + 4 * 8, 0);
                PeChecksum.WriteU32(result, dirStart + 4 * 8 + 4, 0);
            }

            PeChecksum.Fix(result);
            return new PeResourceWriteResult(result, warnings);
        }

        byte[] blob = ResourceSectionBuilder.Build(entries, rsrcVa);
        uint newRawOffset = AlignUp((uint)baseLength, fileAlignment);
        uint newRawSize = AlignUp((uint)blob.Length, fileAlignment);

        result = new byte[newRawOffset + newRawSize];
        Array.Copy(b, result, baseLength);
        Array.Copy(blob, 0, result, (long)newRawOffset, blob.Length);

        // Section header: reuse existing .rsrc or append a new one.
        long headerOff = (long)sectionTable + rsrcIndex * 40L;
        if (headerOff + 40 > result.Length)
        {
            throw new InvalidOperationException("No room for the .rsrc section header.");
        }

        string desiredName = ".rsrc";
        for (int i = 0; i < 8; i++)
        {
            result[headerOff + i] = i < desiredName.Length ? (byte)desiredName[i] : (byte)0;
        }

        PeChecksum.WriteU32(result, (int)headerOff + 8, (uint)blob.Length);   // VirtualSize
        PeChecksum.WriteU32(result, (int)headerOff + 12, rsrcVa);             // VirtualAddress
        PeChecksum.WriteU32(result, (int)headerOff + 16, newRawSize);         // SizeOfRawData
        PeChecksum.WriteU32(result, (int)headerOff + 20, newRawOffset);       // PointerToRawData
        PeChecksum.WriteU32(result, (int)headerOff + 36, 0x40000040);         // INITIALIZED_DATA | READ
        PeChecksum.WriteU16(result, coff + 2, (ushort)numSections);

        // Data directory + SizeOfImage + checksum.
        PeChecksum.WriteU32(result, dirStart + 2 * 8, rsrcVa);
        PeChecksum.WriteU32(result, dirStart + 2 * 8 + 4, (uint)blob.Length);
        if (certSize > 0)
        {
            PeChecksum.WriteU32(result, dirStart + 4 * 8, 0);
            PeChecksum.WriteU32(result, dirStart + 4 * 8 + 4, 0);
        }

        uint sizeOfImage = 0;
        for (int i = 0; i < numSections; i++)
        {
            uint va = BitConverter.ToUInt32(result, (int)((long)sectionTable + i * 40L + 12));
            uint vsize = BitConverter.ToUInt32(result, (int)((long)sectionTable + i * 40L + 8));
            sizeOfImage = Math.Max(sizeOfImage, va + AlignUp(Math.Max(vsize, 1u), sectionAlignment));
        }

        PeChecksum.WriteU32(result, opt + 56, AlignUp(sizeOfImage, sectionAlignment));
        PeChecksum.Fix(result);
        return new PeResourceWriteResult(result, warnings);
    }
}
