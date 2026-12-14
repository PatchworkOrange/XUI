using System.Text;

namespace XUI.PE;

/// <summary>
/// Extracts printable ASCII and UTF-16LE strings from raw bytes.
/// </summary>
public static class PeStringScanner
{
    public static List<PeStringEntry> Scan(byte[] bytes, int minLength = 4, int maxResults = 100_000)
    {
        var result = new List<PeStringEntry>();
        if (bytes.Length == 0 || minLength < 2)
        {
            return result;
        }

        // ASCII runs
        var run = new StringBuilder();
        int runStart = 0;
        for (int i = 0; i <= bytes.Length; i++)
        {
            bool printable = i < bytes.Length && bytes[i] >= 32 && bytes[i] <= 126;
            if (printable)
            {
                if (run.Length == 0)
                {
                    runStart = i;
                }

                run.Append((char)bytes[i]);
            }
            else
            {
                if (run.Length >= minLength)
                {
                    result.Add(new PeStringEntry(runStart, "ASCII", run.ToString()));
                    if (result.Count >= maxResults)
                    {
                        return result;
                    }
                }

                run.Clear();
            }
        }

        // UTF-16LE runs (printable byte followed by zero), scanned at both parities
        // because wide strings are not guaranteed to be 2-byte aligned.
        for (int parity = 0; parity <= 1; parity++)
        {
            run.Clear();
            runStart = 0;
            for (int i = parity; i + 1 < bytes.Length; i += 2)
            {
                bool printable = bytes[i] >= 32 && bytes[i] <= 126 && bytes[i + 1] == 0;
                if (printable)
                {
                    if (run.Length == 0)
                    {
                        runStart = i;
                    }

                    run.Append((char)bytes[i]);
                }
                else
                {
                    if (run.Length >= minLength)
                    {
                        result.Add(new PeStringEntry(runStart, "UTF-16LE", run.ToString()));
                        if (result.Count >= maxResults)
                        {
                            return result;
                        }
                    }

                    run.Clear();
                }
            }

            if (run.Length >= minLength)
            {
                result.Add(new PeStringEntry(runStart, "UTF-16LE", run.ToString()));
                if (result.Count >= maxResults)
                {
                    return result;
                }
            }
        }

        result.Sort((a, b) => a.Offset.CompareTo(b.Offset));
        return result;
    }
}
