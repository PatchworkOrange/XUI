using System.Text;

namespace XUI.Forensics;

/// <summary>
/// Carves printable ASCII and UTF-16LE strings (minimum length configurable) from
/// raw bytes — the classic forensic/string-analysis view over an evidence file.
/// </summary>
public static class StringExtractor
{
    public static List<ExtractedString> Extract(ReadOnlySpan<byte> data, int minLength = 5, int maxResults = 10000)
    {
        var results = new List<ExtractedString>();
        int i = 0;
        while (i < data.Length && results.Count < maxResults)
        {
            byte b = data[i];
            bool asciiStart = b is >= 32 and <= 126 && (i + 1 >= data.Length || data[i + 1] != 0);
            if (asciiStart)
            {
                int j = i;
                while (j < data.Length && data[j] is >= 32 and <= 126)
                {
                    j++;
                }

                if (j - i >= minLength)
                {
                    results.Add(new ExtractedString(i, "ASCII", Encoding.ASCII.GetString(data.Slice(i, j - i))));
                }

                i = j;
            }
            else if (b >= 32 && b <= 126 && i + 1 < data.Length && data[i + 1] == 0)
            {
                int j = i;
                var sb = new StringBuilder();
                while (j + 1 < data.Length && data[j] is >= 32 and <= 126 && data[j + 1] == 0)
                {
                    sb.Append((char)data[j]);
                    j += 2;
                }

                if (sb.Length >= minLength)
                {
                    results.Add(new ExtractedString(i, "UTF-16LE", sb.ToString()));
                }

                i = j;
            }
            else
            {
                i++;
            }
        }

        return results;
    }

    public static List<ExtractedString> ExtractFile(string path, int minLength = 5, int maxResults = 10000)
    {
        byte[] data = File.ReadAllBytes(path);
        return Extract(data, minLength, maxResults);
    }
}
