namespace XUI.PE;

public static partial class PeDeepParser
{
    /// <summary>
    /// Mutable builder so the parse steps can share local state without a giant method.
    /// </summary>
    private sealed class PeDeepInfoBuilder
    {
        private readonly byte[] _b;
        private readonly PeFileInfo _info;
        private readonly Func<long, ushort> _u16;
        private readonly Func<long, uint> _u32;
        private readonly Func<long, ulong> _u64;
        private readonly Func<long, int, string> _cstr;
        private readonly Func<long, int, string> _fixed;
        private readonly Func<ulong, int> _rva;
        private int _elfanew;
        private int _coff;
        private int _opt;
        private bool _is64;

        public PeDeepInfoBuilder(byte[] b, PeFileInfo info,
            Func<long, ushort> u16, Func<long, uint> u32, Func<long, ulong> u64,
            Func<long, int, string> cstr, Func<long, int, string> fixedName, Func<ulong, int> rva)
        {
            _b = b;
            _info = info;
            _u16 = u16;
            _u32 = u32;
            _u64 = u64;
            _cstr = cstr;
            _fixed = fixedName;
            _rva = rva;
        }

        public PeDeepInfo Run()
        {
            _elfanew = (int)_u32(0x3C);
            _coff = _elfanew + 4;
            _opt = _coff + 20;
            ushort magic = _u16(_opt);
            _is64 = magic == 0x20B;
            ushort sizeOfOpt = _u16(_coff + 16);
            int numSections = _u16(_coff + 2);
            uint timestamp = _u32(_coff + 4);
            DateTimeOffset? stampUtc = timestamp == 0
                ? null
                : DateTimeOffset.FromUnixTimeSeconds(timestamp);

            var directories = ParseDirectories(sizeOfOpt);
            var sectionDetails = ParseSections(numSections, _opt + sizeOfOpt);
            var (overlayOffset, overlaySize, certOffset, certSize, certType) =
                ComputeOverlay(sectionDetails, directories);
            var (richPresent, richChecksum, richEntries, richOffset, richLength) = ParseRich();
            var debugEntries = ParseDebug(directories);
            var tlsCallbacks = ParseTlsCallbacks(directories);
            var (relocBlocks, relocEntries) = ParseRelocations(directories);
            var resources = ParseResources(directories);
            var delayDlls = ParseDelayImports(directories);
            var (hasLoadConfig, cookie, sehCount, guardFlags) = ParseLoadConfig(directories);

            ulong UPtr(long off) => _is64 ? _u64(off) : _u32(off);
            // From SectionAlignment (opt+32) onward, PE32 and PE32+ share offsets;
            // only the pointer-sized stack/heap fields and the tail fields diverge.
            int common = _opt + 32;

            return new PeDeepInfo
            {
                Elfanew = _elfanew,
                MachineRaw = _u16(_coff),
                NumberOfSections = numSections,
                TimeDateStamp = timestamp,
                CoffTimestampUtc = stampUtc,
                PointerToSymbolTable = _u32(_coff + 8),
                NumberOfSymbols = _u32(_coff + 12),
                SizeOfOptionalHeader = sizeOfOpt,
                CharacteristicsRaw = _u16(_coff + 18),
                Characteristics = Decode(_u16(_coff + 18), CharacteristicFlags),
                Magic = magic,
                MajorLinkerVersion = _b.Length > _opt + 2 ? _b[_opt + 2] : (byte)0,
                MinorLinkerVersion = _b.Length > _opt + 3 ? _b[_opt + 3] : (byte)0,
                SizeOfCode = _u32(_opt + 4),
                SizeOfInitializedData = _u32(_opt + 8),
                SizeOfUninitializedData = _u32(_opt + 12),
                AddressOfEntryPoint = _u32(_opt + 16),
                BaseOfCode = _u32(_opt + 20),
                BaseOfData = _is64 ? 0 : _u32(_opt + 24),
                SectionAlignment = _u32(common),
                FileAlignment = _u32(common + 4),
                MajorOperatingSystemVersion = _u16(common + 8),
                MinorOperatingSystemVersion = _u16(common + 10),
                MajorImageVersion = _u16(common + 12),
                MinorImageVersion = _u16(common + 14),
                MajorSubsystemVersion = _u16(common + 16),
                MinorSubsystemVersion = _u16(common + 18),
                Win32VersionValue = _u32(common + 20),
                SizeOfImage = _u32(common + 24),
                SizeOfHeaders = _u32(common + 28),
                CheckSum = _u32(common + 32),
                SubsystemRaw = _u16(common + 36),
                Subsystem = SubsystemName(_u16(common + 36)),
                DllCharacteristicsRaw = _u16(common + 38),
                DllCharacteristics = Decode(_u16(common + 38), DllCharacteristicFlags),
                SizeOfStackReserve = UPtr(common + 40),
                SizeOfStackCommit = UPtr(common + (_is64 ? 48 : 44)),
                SizeOfHeapReserve = UPtr(common + (_is64 ? 56 : 48)),
                SizeOfHeapCommit = UPtr(common + (_is64 ? 64 : 52)),
                LoaderFlags = _u32(common + (_is64 ? 72 : 56)),
                NumberOfRvaAndSizes = _u32(common + (_is64 ? 76 : 60)),
                Directories = directories,
                SectionDetails = sectionDetails,
                OverlayOffset = overlayOffset,
                OverlaySize = overlaySize,
                CertificateOffset = certOffset,
                CertificateSize = certSize,
                CertificateType = certType,
                RichHeaderPresent = richPresent,
                RichChecksum = richChecksum,
                RichEntries = richEntries,
                RichOffset = richOffset,
                RichLength = richLength,
                DebugEntries = debugEntries,
                TlsCallbacks = tlsCallbacks,
                RelocationBlocks = relocBlocks,
                RelocationEntries = relocEntries,
                Resources = resources,
                DelayImportDlls = delayDlls,
                HasLoadConfig = hasLoadConfig,
                LoadConfigSecurityCookie = cookie,
                LoadConfigSeHandlerCount = sehCount,
                LoadConfigGuardFlags = guardFlags,
                IsManaged = directories.FirstOrDefault(d => d.Index == 14) is { Present: true },
            };
        }

        private static List<string> Decode(ushort flags, (ushort Bit, string Name)[] table) =>
            table.Where(t => (flags & t.Bit) != 0).Select(t => t.Name).ToList();

        private static string SubsystemName(ushort value) => value switch
        {
            1 => "Native",
            2 => "Windows GUI",
            3 => "Windows CUI",
            5 => "OS/2 CUI",
            7 => "POSIX CUI",
            8 => "Native Windows",
            9 => "Windows CE GUI",
            10 => "EFI Application",
            11 => "EFI Boot Service Driver",
            12 => "EFI Runtime Driver",
            13 => "EFI ROM",
            14 => "Xbox",
            16 => "Windows Boot Application",
            _ => $"Unknown ({value})",
        };

        private PeDataDirectory? Dir(List<PeDataDirectory> dirs, int index) =>
            dirs.FirstOrDefault(d => d.Index == index);

        private List<PeDataDirectory> ParseDirectories(ushort sizeOfOpt)
        {
            var list = new List<PeDataDirectory>();
            int dirStart = _opt + (_is64 ? 112 : 96);
            int available = Math.Max(0, (sizeOfOpt - (_is64 ? 112 : 96)) / 8);
            int count = Math.Min(16, available);
            for (int i = 0; i < count; i++)
            {
                long off = dirStart + i * 8L;
                list.Add(new PeDataDirectory(i, DirectoryNames[i], _u32(off), _u32(off + 4)));
            }

            return list;
        }

        private List<PeSectionDetail> ParseSections(int count, int tableOffset)
        {
            var list = new List<PeSectionDetail>();
            for (int i = 0; i < count && i < 96; i++)
            {
                long s = tableOffset + i * 40L;
                if (s + 40 > _b.Length)
                {
                    break;
                }

                uint rawSize = _u32(s + 16);
                uint rawOffset = _u32(s + 20);
                uint chars = _u32(s + 36);
                double entropy = 0;
                if (rawSize > 0 && rawOffset < _b.Length)
                {
                    int len = (int)Math.Min(rawSize, _b.Length - (long)rawOffset);
                    entropy = PeEntropy.Compute(_b.AsSpan((int)rawOffset, len));
                }

                list.Add(new PeSectionDetail(
                    _fixed(s, 8), _u32(s + 8), _u32(s + 12), rawSize, rawOffset, chars)
                {
                    Flags = SectionFlagNames.Where(f => (chars & f.Bit) != 0).Select(f => f.Name).ToList(),
                    Entropy = entropy,
                });
            }

            return list;
        }

        private (long, long, long, long, ushort) ComputeOverlay(
            List<PeSectionDetail> sections, List<PeDataDirectory> dirs)
        {
            long sectionsEnd = 0;
            foreach (var s in sections)
            {
                sectionsEnd = Math.Max(sectionsEnd, (long)s.RawOffset + s.RawSize);
            }

            long certOffset = -1;
            long certSize = 0;
            ushort certType = 0;
            var certDir = Dir(dirs, 4);
            if (certDir is { Size: > 0 })
            {
                certOffset = certDir.Rva; // file offset for the security directory
                certSize = certDir.Size;
                if (certOffset >= 0 && certOffset + 8 <= _b.Length)
                {
                    certType = _u16(certOffset + 6);
                }
            }

            long overlayEnd = certOffset >= 0 ? certOffset : _b.Length;
            long overlayOffset = -1;
            long overlaySize = 0;
            if (sectionsEnd < overlayEnd)
            {
                overlayOffset = sectionsEnd;
                overlaySize = overlayEnd - sectionsEnd;
            }

            return (overlayOffset, overlaySize, certOffset, certSize, certType);
        }

        private (bool, uint, List<string>, long, long) ParseRich()
        {
            var entries = new List<string>();
            int searchLimit = Math.Min(_b.Length, Math.Max(0, _elfanew));
            int richIdx = -1;
            ReadOnlySpan<byte> span = _b;
            for (int i = 0; i + 4 <= searchLimit; i++)
            {
                if (span[i] == (byte)'R' && span[i + 1] == (byte)'i' && span[i + 2] == (byte)'c' && span[i + 3] == (byte)'h')
                {
                    richIdx = i;
                }
            }

            if (richIdx < 0)
            {
                return (false, 0, entries, -1, 0);
            }

            // Candidate keys: dword before "Rich" or after it. Validate via XORed "DanS".
            uint[] candidates =
            [
                richIdx >= 4 ? _u32(richIdx - 4) : 0,
                richIdx + 8 <= _b.Length ? _u32(richIdx + 4) : 0,
            ];
            const uint DanS = 0x536E6144; // "DanS" little-endian
            for (int cand = 0; cand < candidates.Length; cand++)
            {
                uint key = candidates[cand];
                if (key == 0)
                {
                    continue;
                }

                for (int o = 0; o + 4 <= richIdx; o++)
                {
                    if ((_u32(o) ^ key) != DanS)
                    {
                        continue;
                    }

                    uint checksum = _u32(o + 4) ^ key;
                    int runEnd = richIdx;
                    for (int p = o + 8; p + 8 <= runEnd; p += 8)
                    {
                        uint prodBuild = _u32(p) ^ key;
                        uint count = _u32(p + 4) ^ key;
                        ushort prodId = (ushort)(prodBuild >> 16);
                        ushort build = (ushort)(prodBuild & 0xFFFF);
                        entries.Add($"Product 0x{prodId:X4} (build {build}) × {count}");
                    }

                    long rangeEnd = cand == 1
                        ? Math.Min(_b.Length, richIdx + 8L)
                        : Math.Min(_b.Length, richIdx + 4L);
                    return (true, checksum, entries, o, rangeEnd - o);
                }
            }

            return (false, 0, entries, -1, 0);
        }

        private List<PeDebugEntry> ParseDebug(List<PeDataDirectory> dirs)
        {
            var result = new List<PeDebugEntry>();
            var dir = Dir(dirs, 6);
            if (dir is not { Present: true })
            {
                return result;
            }

            int off = _rva(dir.Rva);
            int count = (int)Math.Min(dir.Size / 28, 64);
            for (int i = 0; i < count; i++)
            {
                long d = off + i * 28L;
                if (off < 0 || d + 28 > _b.Length)
                {
                    break;
                }

                int type = _u16(d + 12);
                int size = (int)_u32(d + 16);
                int ptr = (int)_u32(d + 24);
                string? pdb = null;
                if (type == 2)
                {
                    pdb = ExtractPdbPath(ptr, size);
                }

                result.Add(new PeDebugEntry(type, DebugTypeName(type), _u32(d + 4), size,
                    _u32(d + 20), ptr, pdb));
            }

            return result;
        }

        private string? ExtractPdbPath(int ptr, int size)
        {
            if (ptr < 0 || ptr >= _b.Length)
            {
                return null;
            }

            string sig = _fixed(ptr, 4);
            if (sig == "RSDS" && ptr + 24 < _b.Length)
            {
                return _cstr(ptr + 24, Math.Min(size, 1024));
            }

            if (sig == "NB10" && ptr + 16 < _b.Length)
            {
                return _cstr(ptr + 16, Math.Min(size, 1024));
            }

            return null;
        }

        private static string DebugTypeName(int type) => type switch
        {
            0 => "Unknown",
            1 => "COFF",
            2 => "CodeView",
            3 => "FPO",
            4 => "Misc",
            5 => "Exception",
            6 => "Fixup",
            7 => "OMAP-to-SRC",
            8 => "OMAP-from-SRC",
            9 => "Borland",
            10 => "Reserved10",
            11 => "VC Feature",
            12 => "POGO/Non-deterministic",
            13 => "Repro",
            14 => "Ex DLL characteristics",
            15 => "LTCG",
            16 => "Reserved16",
            17 => "ILTCG",
            _ => $"Type {type}",
        };

        private List<ulong> ParseTlsCallbacks(List<PeDataDirectory> dirs)
        {
            var result = new List<ulong>();
            var dir = Dir(dirs, 9);
            if (dir is not { Present: true })
            {
                return result;
            }

            int off = _rva(dir.Rva);
            if (off < 0)
            {
                return result;
            }

            ulong callbacksVa = _is64 ? _u64(off + 24) : _u32(off + 12);
            if (callbacksVa == 0)
            {
                return result;
            }

            int arrOff = _rva(callbacksVa - _info.ImageBase);
            if (arrOff < 0)
            {
                return result;
            }

            int entrySize = _is64 ? 8 : 4;
            for (int i = 0; i < 128; i++)
            {
                long e = arrOff + (long)i * entrySize;
                if (e + entrySize > _b.Length)
                {
                    break;
                }

                ulong va = _is64 ? _u64(e) : _u32(e);
                if (va == 0)
                {
                    break;
                }

                result.Add(va);
            }

            return result;
        }

        private (int, int) ParseRelocations(List<PeDataDirectory> dirs)
        {
            var dir = Dir(dirs, 5);
            if (dir is not { Present: true })
            {
                return (0, 0);
            }

            int off = _rva(dir.Rva);
            if (off < 0)
            {
                return (0, 0);
            }

            int blocks = 0;
            int entries = 0;
            long consumed = 0;
            while (consumed + 8 <= dir.Size && off + consumed + 8 <= _b.Length)
            {
                uint blockSize = _u32(off + consumed + 4);
                if (blockSize < 8)
                {
                    break;
                }

                int count = ((int)blockSize - 8) / 2;
                blocks++;
                entries += count;
                consumed += blockSize;
            }

            return (blocks, entries);
        }

        private List<PeResourceSummary> ParseResources(List<PeDataDirectory> dirs)
        {
            var result = new List<PeResourceSummary>();
            var dir = Dir(dirs, 2);
            if (dir is not { Present: true })
            {
                return result;
            }

            int root = _rva(dir.Rva);
            if (root < 0)
            {
                return result;
            }

            int NamedCount(long d) => _u16(d + 12);
            int IdCount(long d) => _u16(d + 14);

            for (int i = 0; i < NamedCount(root) + IdCount(root); i++)
            {
                long e = root + 16 + i * 8L;
                if (e + 8 > _b.Length)
                {
                    break;
                }

                uint nameField = _u32(e);
                uint dataField = _u32(e + 4);
                string typeName = (nameField & 0x80000000) != 0
                    ? _cstr(root + (nameField & 0x7FFFFFFF), 256)
                    : ResourceTypeName((int)nameField);
                if ((dataField & 0x80000000) == 0)
                {
                    continue;
                }

                long level2 = root + (dataField & 0x7FFFFFFF);
                int total = 0;
                long totalSize = 0;
                for (int j = 0; j < NamedCount(level2) + IdCount(level2); j++)
                {
                    long e2 = level2 + 16 + j * 8L;
                    if (e2 + 8 > _b.Length)
                    {
                        break;
                    }

                    uint data2 = _u32(e2 + 4);
                    if ((data2 & 0x80000000) == 0)
                    {
                        total++;
                        continue;
                    }

                    long level3 = root + (data2 & 0x7FFFFFFF);
                    for (int k = 0; k < NamedCount(level3) + IdCount(level3); k++)
                    {
                        long e3 = level3 + 16 + k * 8L;
                        if (e3 + 8 > _b.Length)
                        {
                            break;
                        }

                        uint data3 = _u32(e3 + 4);
                        total++;
                        if ((data3 & 0x80000000) != 0)
                        {
                            continue;
                        }

                        long dataEntry = root + data3;
                        if (dataEntry + 16 <= _b.Length)
                        {
                            totalSize += _u32(dataEntry + 4);
                        }
                    }
                }

                result.Add(new PeResourceSummary(typeName, total, totalSize));
            }

            return result;
        }

        private static string ResourceTypeName(int id) => id switch
        {
            1 => "Cursor",
            2 => "Bitmap",
            3 => "Icon",
            4 => "Menu",
            5 => "Dialog",
            6 => "String",
            7 => "Font directory",
            8 => "Font",
            9 => "Accelerator",
            10 => "RC data",
            11 => "Message table",
            12 => "Group cursor",
            14 => "Group icon",
            16 => "Version info",
            17 => "Dialog include",
            19 => "PlugPlay",
            20 => "VXD",
            21 => "Animated cursor",
            22 => "Animated icon",
            23 => "HTML",
            24 => "Manifest",
            _ => $"Type {id}",
        };

        private List<string> ParseDelayImports(List<PeDataDirectory> dirs)
        {
            var result = new List<string>();
            var dir = Dir(dirs, 13);
            if (dir is not { Present: true })
            {
                return result;
            }

            int off = _rva(dir.Rva);
            if (off < 0)
            {
                return result;
            }

            for (int i = 0; i < 512; i++)
            {
                long d = off + i * 32L;
                if (d + 32 > _b.Length)
                {
                    break;
                }

                uint nameRva = _u32(d + 4);
                bool allZero = _u32(d) == 0 && nameRva == 0 && _u32(d + 8) == 0 && _u32(d + 12) == 0;
                if (allZero)
                {
                    break;
                }

                if (nameRva != 0)
                {
                    string name = _cstr(_rva(nameRva), 512);
                    if (name.Length > 0)
                    {
                        result.Add(name);
                    }
                }
            }

            return result;
        }

        private (bool, ulong, ulong, uint) ParseLoadConfig(List<PeDataDirectory> dirs)
        {
            var dir = Dir(dirs, 10);
            if (dir is not { Present: true })
            {
                return (false, 0, 0, 0);
            }

            int off = _rva(dir.Rva);
            if (off < 0)
            {
                return (false, 0, 0, 0);
            }

            // IMAGE_LOAD_CONFIG_DIRECTORY offsets differ 32/64.
            int cookieOff = _is64 ? 0x58 : 0x3C;
            int sehCountOff = _is64 ? 0x68 : 0x44;
            int guardFlagsOff = _is64 ? 0x88 : 0x58;
            ulong ReadPtr(int o) => _is64 ? _u64(off + o) : _u32(off + o);
            ulong cookie = dir.Size > cookieOff ? ReadPtr(cookieOff) : 0;
            ulong sehCount = dir.Size > sehCountOff ? ReadPtr(sehCountOff) : 0;
            uint guardFlags = dir.Size > guardFlagsOff + 3 ? _u32(off + guardFlagsOff) : 0;
            return (true, cookie, sehCount, guardFlags);
        }
    }
}
