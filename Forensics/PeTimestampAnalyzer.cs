using XUI.PE;

namespace XUI.Forensics;

/// <summary>
/// Cross-validates a PE's timestamps for forgery signals: COFF stamp vs.
/// CodeView debug stamps, future/epoch dates, and Rich-header presence.
/// Heuristic only — deterministic builds legitimately use fixed epochs.
/// </summary>
public static class PeTimestampAnalyzer
{
    public static List<TimestampVerdict> Analyze(PeDeepInfo deep)
    {
        var verdicts = new List<TimestampVerdict>();

        if (deep.CoffTimestampUtc == null)
        {
            verdicts.Add(new TimestampVerdict("Info", "Zero COFF timestamp",
                "The COFF TimeDateStamp is zero — deterministic/reproducible builds do this legitimately, but so does timestomping."));
        }
        else
        {
            var ts = deep.CoffTimestampUtc.Value;
            var now = DateTimeOffset.UtcNow;

            if (ts > now.AddDays(7))
            {
                verdicts.Add(new TimestampVerdict("Medium", "Timestamp in the future",
                    $"COFF timestamp {ts:yyyy-MM-dd} is more than a week ahead of the current date."));
            }
            else if (ts.Year < 1995)
            {
                verdicts.Add(new TimestampVerdict("Low", "Pre-modern linker timestamp",
                    $"COFF timestamp {ts:yyyy-MM-dd} predates common linkers (deterministic builds use fixed epochs such as 1989-01-28); verify provenance if unexpected."));
            }
        }

        // Cross-check CodeView debug stamps against the COFF stamp.
        if (deep.CoffTimestampUtc is { } coff)
        {
            int mismatches = 0;
            foreach (var entry in deep.DebugEntries.Where(d => d.Type == 2 && d.TimeDateStamp > 0))
            {
                var debugTime = DateTimeOffset.FromUnixTimeSeconds(entry.TimeDateStamp);
                if (Math.Abs((debugTime - coff).TotalDays) > 2)
                {
                    mismatches++;
                    if (mismatches <= 3)
                    {
                        verdicts.Add(new TimestampVerdict("Medium", "COFF/debug timestamp mismatch",
                            $"CodeView debug stamp {debugTime:yyyy-MM-dd} differs from COFF stamp {coff:yyyy-MM-dd} by more than 2 days ({entrydetail(entry)})."));
                    }
                }
            }

            if (mismatches > 3)
            {
                verdicts.Add(new TimestampVerdict(
                    "Info",
                    "…and more timestamp mismatches",
                    $"{mismatches - 3} additional CodeView entries disagree with the COFF stamp."));
            }
        }

        if (deep.RichHeaderPresent)
        {
            verdicts.Add(new TimestampVerdict("Info", "Rich header present",
                $"Microsoft linker Rich header found ({deep.RichEntries.Count} product/build entries, checksum 0x{deep.RichChecksum:X8}) — the toolchain that produced this binary left its fingerprint."));
        }
        else
        {
            verdicts.Add(new TimestampVerdict("Low", "No Rich header",
                "No Microsoft Rich header — the binary was linked with a non-MSVC linker, or the header was stripped."));
        }

        if (deep.DebugEntries.Count == 0)
        {
            verdicts.Add(new TimestampVerdict("Info", "No debug directory",
                "No DEBUG directory — symbols/PDB references were stripped (common for release/system binaries)."));
        }

        if (verdicts.Count == 0)
        {
            verdicts.Add(new TimestampVerdict("Info", "Timestamps consistent", "No anomalies detected by the cross-checks above."));
        }

        return verdicts;

        static string entrydetail(PeDebugEntry entry) =>
            entry.PdbPath != null ? $"PDB: {entry.PdbPath}" : "no PDB path recorded";
    }
}
