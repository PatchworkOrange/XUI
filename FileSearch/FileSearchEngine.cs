using System.Text;
using System.Text.RegularExpressions;

namespace XUI.FileSearch;

/// <summary>
/// Recursive file search: name pattern (contains or regex), extension/size/date
/// filters, and content grepping across ANSI/UTF-8/UTF-16LE encodings with
/// match counts and context snippets. Hits stream through <paramref name="onHit"/>
/// (invoked on a worker thread); returns the total hit count.
/// </summary>
public static class FileSearchEngine
{
    public static async Task<int> SearchAsync(
        FileSearchOptions options,
        Action<SearchHit>? onHit = null,
        IProgress<FileSearchProgress>? progress = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        Regex? regex = null;
        if (options.UseRegex && options.NamePattern.Length > 0)
        {
            try
            {
                regex = new Regex(options.NamePattern,
                    options.MatchCase ? RegexOptions.None : RegexOptions.IgnoreCase,
                    TimeSpan.FromSeconds(5));
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException($"Invalid regular expression: {ex.Message}", nameof(options), ex);
            }
        }

        try
        {
            return await Task.Run(() => SearchSync(options, regex, onHit, progress, ct), ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return -1; // cancelled — caller checks its token
        }
    }

    private static int SearchSync(
        FileSearchOptions options, Regex? regex,
        Action<SearchHit>? onHit, IProgress<FileSearchProgress>? progress, CancellationToken ct)
    {
        string root = Path.GetFullPath(options.Root);
        var extSet = options.Extensions.Length == 0
            ? null
            : new HashSet<string>(
                options.Extensions.Select(e => e.StartsWith('.') ? e : "." + e),
                StringComparer.OrdinalIgnoreCase);
        string contentQuery = options.ContentText ?? "";
        bool contentSearch = contentQuery.Length > 0;

        var candidates = new List<string>();
        if (File.Exists(root))
        {
            candidates.Add(root);
        }
        else if (Directory.Exists(root))
        {
            Collect(root, options, candidates, ct);
        }
        else
        {
            return 0;
        }

        int scanned = 0;
        int matched = 0;
        foreach (string file in candidates)
        {
            if (ct.IsCancellationRequested)
            {
                break;
            }

            if (matched >= options.MaxResults)
            {
                break;
            }

            scanned++;

            FileInfo info;
            try
            {
                info = new FileInfo(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            if (!info.Exists)
            {
                continue;
            }

            if (extSet != null && !extSet.Contains(info.Extension))
            {
                Report(progress, scanned, matched);
                continue;
            }

            if (options.MinSize >= 0 && info.Length < options.MinSize)
            {
                Report(progress, scanned, matched);
                continue;
            }

            if (options.MaxSize >= 0 && info.Length > options.MaxSize)
            {
                Report(progress, scanned, matched);
                continue;
            }

            if (options.ModifiedAfter is DateTime after && info.LastWriteTime < after)
            {
                Report(progress, scanned, matched);
                continue;
            }

            if (options.ModifiedBefore is DateTime before && info.LastWriteTime > before)
            {
                Report(progress, scanned, matched);
                continue;
            }

            if (!options.IncludeHidden && info.Attributes.HasFlag(FileAttributes.Hidden))
            {
                Report(progress, scanned, matched);
                continue;
            }

            string name = info.Name;
            bool nameMatches = NameMatches(name, options, regex);
            if (!nameMatches)
            {
                Report(progress, scanned, matched);
                continue;
            }

            int matchCount = -1;
            string snippet = "";
            if (contentSearch)
            {
                var (count, text) = SearchContent(file, contentQuery, options.MaxContentBytes);
                matchCount = count;
                snippet = text;
                if (count <= 0)
                {
                    Report(progress, scanned, matched);
                    continue;
                }
            }

            matched++;
            onHit?.Invoke(new SearchHit(file, info.Length, info.LastWriteTime, matchCount, snippet));
            Report(progress, scanned, matched);
        }

        progress?.Report(new FileSearchProgress(scanned, matched));
        return matched;
    }

    private static void Report(IProgress<FileSearchProgress>? progress, int scanned, int matched)
    {
        if (scanned % 200 == 0)
        {
            progress?.Report(new FileSearchProgress(scanned, matched));
        }
    }

    private static void Collect(string root, FileSearchOptions options, List<string> files, CancellationToken ct)
    {
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            if (ct.IsCancellationRequested)
            {
                return;
            }

            string dir = stack.Pop();
            IEnumerable<string> entries;
            try
            {
                entries = Directory.EnumerateFileSystemEntries(dir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            foreach (string entry in entries)
            {
                FileAttributes attrs;
                try
                {
                    attrs = File.GetAttributes(entry);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    continue;
                }

                if (attrs.HasFlag(FileAttributes.ReparsePoint))
                {
                    continue;
                }

                if (attrs.HasFlag(FileAttributes.Directory))
                {
                    if (!options.IncludeSubfolders)
                    {
                        continue;
                    }

                    if (!options.IncludeHidden && attrs.HasFlag(FileAttributes.Hidden))
                    {
                        continue;
                    }

                    stack.Push(entry);
                }
                else
                {
                    files.Add(entry);
                }
            }
        }
    }

    private static bool NameMatches(string name, FileSearchOptions options, Regex? regex)
    {
        if (options.NamePattern.Length == 0)
        {
            return true;
        }

        if (regex != null)
        {
            return regex.IsMatch(name);
        }

        return options.MatchCase
            ? name.Contains(options.NamePattern, StringComparison.Ordinal)
            : name.Contains(options.NamePattern, StringComparison.OrdinalIgnoreCase);
    }

    private static (int Count, string Snippet) SearchContent(string path, string query, long maxBytes)
    {
        byte[] data;
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            int toRead = (int)Math.Min(fs.Length, Math.Max(1, maxBytes));
            data = new byte[toRead];
            int read = 0;
            while (read < toRead)
            {
                int n = fs.Read(data, read, toRead - read);
                if (n <= 0)
                {
                    break;
                }

                read += n;
            }

            if (read < toRead)
            {
                data = data[..read];
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (0, "");
        }

        var encodings = new (Encoding Enc, byte[] Needle)[]
        {
            (Encoding.Latin1, Encoding.Latin1.GetBytes(query)),
            (Encoding.UTF8, Encoding.UTF8.GetBytes(query)),
            (Encoding.Unicode, Encoding.Unicode.GetBytes(query)),
        };

        int bestCount = 0;
        string bestSnippet = "";
        foreach (var (enc, needle) in encodings)
        {
            int count = 0;
            int firstAt = -1;
            int pos = 0;
            while (pos <= data.Length - needle.Length)
            {
                int hit = data.AsSpan(pos).IndexOf(needle);
                if (hit < 0)
                {
                    break;
                }

                if (firstAt < 0)
                {
                    firstAt = pos + hit;
                }

                count++;
                pos += hit + Math.Max(1, needle.Length);
            }

            if (count > bestCount)
            {
                bestCount = count;
                bestSnippet = MakeSnippet(data, enc, firstAt, query.Length);
            }
        }

        return (bestCount, bestSnippet);
    }

    private static string MakeSnippet(byte[] data, Encoding enc, int byteOffset, int queryChars)
    {
        try
        {
            string text = enc.GetString(data);
            int charsPerByte = enc.WebName == "utf-16" ? 2 : 1;
            int charOffset = Math.Max(0, byteOffset / charsPerByte);
            int start = Math.Max(0, charOffset - 40);
            int length = Math.Min(text.Length - start, queryChars + 80);
            string snippet = text.Substring(start, length).Replace('\r', ' ').Replace('\n', ' ').Trim();
            return (start > 0 ? "…" : "") + snippet + (start + length < text.Length ? "…" : "");
        }
        catch (Exception ex) when (ex is ArgumentException or DecoderFallbackException)
        {
            return "";
        }
    }
}
