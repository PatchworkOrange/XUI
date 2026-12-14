using System.Text;

namespace XUI.Files;

/// <summary>
/// An RFC-4180 CSV/TSV reader and writer: handles quoted fields, embedded delimiters, quotes and newlines, and a
/// configurable delimiter (comma or tab). Pure and unit-testable.
/// </summary>
public static class XCsv
{
    /// <summary>
    /// Parse CSV text into rows of fields.
    /// </summary>
    public static List<string[]> Parse(string text, char delimiter = ',')
    {
        var rows = new List<string[]>();
        if (string.IsNullOrEmpty(text))
        {
            return rows;
        }

        var field = new StringBuilder();
        var row = new List<string>();
        bool inQuotes = false;
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i += 2;
                        continue;
                    }

                    inQuotes = false;
                    i++;
                    continue;
                }

                field.Append(c);
                i++;
                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
                i++;
                continue;
            }

            if (c == delimiter)
            {
                row.Add(field.ToString());
                field.Clear();
                i++;
                continue;
            }

            if (c == '\r')
            {
                i++;
                continue;
            }

            if (c == '\n')
            {
                row.Add(field.ToString());
                field.Clear();
                rows.Add(row.ToArray());
                row.Clear();
                i++;
                continue;
            }

            field.Append(c);
            i++;
        }

        // last field/row (if any content pending)
        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row.ToArray());
        }

        return rows;
    }

    /// <summary>
    /// Read and parse a CSV/TSV file (delimiter inferred from extension if not given).
    /// </summary>
    public static List<string[]> ParseFile(string path, char? delimiter = null)
    {
        char d = delimiter ?? (Path.GetExtension(path).Equals(".tsv", StringComparison.OrdinalIgnoreCase) ? '\t' : ',');
        return Parse(File.ReadAllText(path), d);
    }

    /// <summary>
    /// Serialize rows to CSV text, quoting fields only when needed.
    /// </summary>
    public static string Write(IEnumerable<IEnumerable<string>> rows, char delimiter = ',', string newLine = "\r\n")
    {
        var sb = new StringBuilder();
        foreach (var row in rows)
        {
            bool first = true;
            foreach (var f in row)
            {
                if (!first)
                {
                    sb.Append(delimiter);
                }

                sb.Append(Escape(f ?? "", delimiter));
                first = false;
            }

            sb.Append(newLine);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Quote a single field if it contains the delimiter, quotes or newlines.
    /// </summary>
    public static string Escape(string field, char delimiter = ',')
    {
        bool needs = field.Contains(delimiter) || field.Contains('"') || field.Contains('\n') || field.Contains('\r');
        if (!needs)
        {
            return field;
        }

        return "\"" + field.Replace("\"", "\"\"") + "\"";
    }
}
