using Microsoft.Win32;

namespace XUI.Forensics;

public static partial class ExecutionEvidenceCollector
{
    private sealed class Accumulator
    {
        public required string ProgramName
 { get; init; }

        public string? Path
 { get; set; }

        public DateTimeOffset? LastRun
 { get; set; }

        public int RunCount
 { get; set; }

        public HashSet<string> Sources { get; } = new(StringComparer.OrdinalIgnoreCase);

        public void Note(DateTimeOffset? when, int runs, string source, string? path)
        {
            Sources.Add(source);
            if (when != null && (LastRun == null || when > LastRun))
            {
                LastRun = when;
            }

            RunCount += runs;
            if (Path == null && path != null)
            {
                Path = path;
            }
        }
    }
}
