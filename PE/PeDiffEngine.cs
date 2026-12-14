using System.Security.Cryptography;

namespace XUI.PE;

/// <summary>
/// Side-by-side PE comparator engine: header/section/directory differences plus
/// import/export set differences between two parsed images.
/// </summary>
public static class PeDiffEngine
{
    public static List<PeDiffRow> Compare(PeFileInfo a, PeDeepInfo da, PeFileInfo b, PeDeepInfo db)
    {
        var rows = new List<PeDiffRow>();
        void Add(string item, string va, string vb) => rows.Add(new PeDiffRow(item, va, vb));
        string Md5(byte[] bytes) => Convert.ToHexString(MD5.HashData(bytes)).ToLowerInvariant();
        string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        Add("File size", FmtSize(a.Bytes.Length), FmtSize(b.Bytes.Length));
        Add("MD5", Md5(a.Bytes), Md5(b.Bytes));
        Add("SHA-256", Sha256(a.Bytes), Sha256(b.Bytes));
        Add("Imphash", ImphashCalculator.Compute(a), ImphashCalculator.Compute(b));
        Add("Machine", $"{a.Machine} (0x{da.MachineRaw:X4})", $"{b.Machine} (0x{db.MachineRaw:X4})");
        Add("Magic", da.MagicName, db.MagicName);
        Add("Managed (.NET)", da.IsManaged.ToString(), db.IsManaged.ToString());
        Add("Time/date stamp", Stamp(da), Stamp(db));
        Add("Linker version", $"{da.MajorLinkerVersion}.{da.MinorLinkerVersion}", $"{db.MajorLinkerVersion}.{db.MinorLinkerVersion}");
        Add("Entry point RVA", $"0x{da.AddressOfEntryPoint:X}", $"0x{db.AddressOfEntryPoint:X}");
        Add("Image base", $"0x{a.ImageBase:X}", $"0x{b.ImageBase:X}");
        Add("Section alignment", $"0x{da.SectionAlignment:X}", $"0x{db.SectionAlignment:X}");
        Add("File alignment", $"0x{da.FileAlignment:X}", $"0x{db.FileAlignment:X}");
        Add("Size of image", $"0x{da.SizeOfImage:X}", $"0x{db.SizeOfImage:X}");
        Add("Size of headers", $"0x{da.SizeOfHeaders:X}", $"0x{db.SizeOfHeaders:X}");
        Add("Stored checksum", $"0x{da.CheckSum:X8}", $"0x{db.CheckSum:X8}");
        Add("Subsystem", da.Subsystem, db.Subsystem);
        Add("Characteristics", Join(da.Characteristics), Join(db.Characteristics));
        Add("DLL characteristics", Join(da.DllCharacteristics), Join(db.DllCharacteristics));
        Add("Overlay", Desc(da.OverlaySize), Desc(db.OverlaySize));
        Add("Certificate", da.CertificateSize > 0 ? $"{FmtSize(da.CertificateSize)} (signed)" : "(none)",
            db.CertificateSize > 0 ? $"{FmtSize(db.CertificateSize)} (signed)" : "(none)");
        Add("Section count", da.SectionDetails.Count.ToString(), db.SectionDetails.Count.ToString());

        int dllsA = a.Imports.Select(i => i.Dll).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        int dllsB = b.Imports.Select(i => i.Dll).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        Add("Import functions", a.Imports.Count.ToString(), b.Imports.Count.ToString());
        Add("Import DLLs", dllsA.ToString(), dllsB.ToString());
        Add("Export count", a.Exports.Count.ToString(), b.Exports.Count.ToString());

        for (int i = 0; i < 16; i++)
        {
            var dirA = da.Directory(i);
            var dirB = db.Directory(i);
            string name = dirA?.Name ?? dirB?.Name ?? $"Directory {i}";
            Add($"Directory[{i}] {name}", DescDir(dirA), DescDir(dirB));
        }

        int maxSections = Math.Max(da.SectionDetails.Count, db.SectionDetails.Count);
        for (int i = 0; i < maxSections; i++)
        {
            var sa = i < da.SectionDetails.Count ? da.SectionDetails[i] : null;
            var sb = i < db.SectionDetails.Count ? db.SectionDetails[i] : null;
            Add($"Section[{i}]", DescSection(sa), DescSection(sb));
        }

        // Import set difference (dll!function, ordinals as #n).
        var importsA = ImportKeys(a);
        var importsB = ImportKeys(b);
        var onlyA = importsA.Except(importsB).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
        var onlyB = importsB.Except(importsA).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
        Add("Import differences (A/B)", $"{onlyA.Count}/{onlyB.Count}", $"{onlyA.Count}/{onlyB.Count}");
        foreach (string key in onlyA)
        {
            Add("Import only in A", key, "");
        }

        foreach (string key in onlyB)
        {
            Add("Import only in B", "", key);
        }

        var exportsA = ExportKeys(a);
        var exportsB = ExportKeys(b);
        var expOnlyA = exportsA.Except(exportsB).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
        var expOnlyB = exportsB.Except(exportsA).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
        Add("Export differences (A/B)", $"{expOnlyA.Count}/{expOnlyB.Count}", $"{expOnlyA.Count}/{expOnlyB.Count}");
        foreach (string key in expOnlyA)
        {
            Add("Export only in A", key, "");
        }

        foreach (string key in expOnlyB)
        {
            Add("Export only in B", "", key);
        }

        return rows;
    }

    private static HashSet<string> ImportKeys(PeFileInfo info) =>
        info.Imports.Select(i => $"{i.Dll}!{i.DisplayName}").ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static HashSet<string> ExportKeys(PeFileInfo info) =>
        info.Exports.Select(e => e.Name ?? $"#{e.Ordinal}").ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string Stamp(PeDeepInfo deep) =>
        deep.CoffTimestampUtc?.ToString("yyyy-MM-dd HH:mm:ss") ?? "(none)";

    private static string Join(List<string> flags) =>
        flags.Count == 0 ? "(none)" : string.Join(", ", flags);

    private static string Desc(long size) => size > 0 ? FmtSize(size) : "(none)";

    private static string DescDir(PeDataDirectory? dir) =>
        dir is { Present: true } ? $"0x{dir.Rva:X} ({FmtSize(dir.Size)})" : "(absent)";

    private static string DescSection(PeSectionDetail? s) => s == null
        ? "(absent)"
        : $"{s.Name} VA 0x{s.VirtualAddress:X} VSize {FmtSize(s.VirtualSize)} Raw {FmtSize(s.RawSize)} @{s.RawOffset:X} Ent {s.Entropy:0.00}";

    private static string FmtSize(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (1024.0 * 1024 * 1024):0.00} GB",
        >= 1L << 20 => $"{bytes / (1024.0 * 1024):0.00} MB",
        >= 1L << 10 => $"{bytes / 1024.0:0.0} KB",
        _ => $"{bytes} B",
    };
}
