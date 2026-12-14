namespace XUI.PE;

/// <summary>
/// Heuristic packer/protector hints from section names, imports, entropy and
/// header oddities. Clearly labelled heuristics — corroborate before concluding.
/// </summary>
public static class PeHeuristics
{
    private static readonly (string Fragment, string Label)[] SectionHints =
    [
        (".upx", "UPX packer sections (.UPX*)"),
        (".aspack", "ASPack packer section"),
        ("aspack", "ASPack packer section"),
        (".themida", "Themida/Oreans protector section"),
        (".vmp", "VMProtect virtualization sections (.vmp*)"),
        (".enigma", "Enigma protector sections"),
        (".mpress", "MPRESS packer sections"),
        (".petite", "Petite packer section"),
        (".fsg", "FSG packer section"),
        (".nspack", "NSPack packer section"),
        (".pec", "PECompact packer sections"),
        (".yoda", "Yoda protector section"),
        (".armadillo", "Armadillo protector section"),
        (".safengine", "Safengine protector section"),
        ("kkrunchy", "Kkrunchy packer section"),
    ];

    public static List<string> Analyze(PeFileInfo info, PeDeepInfo deep)
    {
        var hints = new List<string>();

        foreach (var section in deep.SectionDetails)
        {
            string lower = section.Name.ToLowerInvariant();
            foreach (var (fragment, label) in SectionHints)
            {
                if (lower.Contains(fragment, StringComparison.Ordinal))
                {
                    if (!hints.Contains(label))
                    {
                        hints.Add(label);
                    }

                    break;
                }
            }

            if (section.IsExecutable && section.RawSize >= 1024 && section.Entropy >= 7.0)
            {
                hints.Add($"Executable section {section.Name} entropy {section.Entropy:0.00} — packed/encrypted code likely");
            }

            if (section.VirtualSize == 0 && section.RawSize > 0)
            {
                hints.Add($"Section {section.Name}: zero virtual size with raw data (possible manual mapping/packing)");
            }
        }

        // Entry point deep in the section table.
        ulong epRva = info.EntryPoint - info.ImageBase;
        int epSection = -1;
        for (int i = 0; i < deep.SectionDetails.Count; i++)
        {
            var s = deep.SectionDetails[i];
            ulong span = Math.Max((ulong)s.VirtualSize, (ulong)s.RawSize);
            if (epRva >= s.VirtualAddress && epRva < s.VirtualAddress + span)
            {
                epSection = i;
                break;
            }
        }

        if (epSection > 0)
        {
            hints.Add($"Entry point is in section '{deep.SectionDetails[epSection].Name}' (index {epSection}) — unusual for linkers");
        }

        // Minimal import table with dynamic resolution.
        var dlls = info.Imports.Select(i => i.Dll.ToLowerInvariant()).Distinct().ToList();
        var funcs = new HashSet<string>(info.Imports.Select(i => (i.Name ?? "").ToLowerInvariant()));
        bool dynamicResolve = funcs.Contains("getprocaddress")
            && (funcs.Contains("loadlibrarya") || funcs.Contains("loadlibraryw") || funcs.Contains("loadlibraryexw"));
        if (info.Imports.Count > 0 && info.Imports.Count <= 10 && dynamicResolve)
        {
            hints.Add($"Minimal import table ({info.Imports.Count} functions, {dlls.Count} DLLs) with LoadLibrary/GetProcAddress — packed/protected likely");
        }

        if (deep.TlsCallbacks.Count > 0)
        {
            hints.Add($"TLS callbacks present ({deep.TlsCallbacks.Count}) — code runs before the entry point");
        }

        if (deep.OverlaySize > 0)
        {
            hints.Add($"Overlay of {deep.OverlaySize:N0} bytes after the last section");
        }

        if (deep.CertificateSize > 0)
        {
            hints.Add("Authenticode certificate table present (signed)");
        }

        if (deep.DebugEntries.Count == 0)
        {
            hints.Add("No debug directory (symbols stripped)");
        }

        if (!deep.RichHeaderPresent)
        {
            hints.Add("No Rich header (non-MSVC linker, or header cleaned)");
        }

        if (deep.IsManaged)
        {
            hints.Add(".NET assembly (COM descriptor present)");
        }

        var stamp = deep.CoffTimestampUtc;
        // Deterministic builds use fixed historical timestamps (e.g. Windows' 1989),
        // so only impossibly old or future timestamps are flagged.
        if (stamp != null && (stamp.Value.Year < 1970 || stamp.Value > DateTimeOffset.UtcNow.AddYears(1)))
        {
            hints.Add($"Unusual COFF timestamp: {stamp.Value:yyyy-MM-dd} UTC");
        }

        return hints;
    }
}
