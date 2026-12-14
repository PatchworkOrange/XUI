using System.Security.Cryptography;

namespace XUI.Forensics;

/// <summary>
/// Evidence inventory: recursive read-only file enumeration (reparse points skipped)
/// and one-pass multi-hash computation (MD5 + SHA-1 + SHA-256).
/// </summary>
public static class EvidenceScanner
{
    /// <summary>
    /// Enumerates all files under <paramref name="root"/> (or the single file itself).
    /// </summary>
    public static async Task<List<EvidenceItem>> ScanAsync(
        string root,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        try
        {
            return await Task.Run(() => ScanSync(root, progress, ct), ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return [];
        }
    }

    private static List<EvidenceItem> ScanSync(string root, IProgress<int>? progress, CancellationToken ct)
    {
        var results = new List<EvidenceItem>();
        if (File.Exists(root))
        {
            AddFile(results, root);
            progress?.Report(results.Count);
            return results;
        }

        if (!Directory.Exists(root))
        {
            return results;
        }

        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            if (ct.IsCancellationRequested)
            {
                break;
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
                    stack.Push(entry);
                }
                else
                {
                    AddFile(results, entry);
                    if (results.Count % 100 == 0)
                    {
                        progress?.Report(results.Count);
                    }
                }
            }
        }

        progress?.Report(results.Count);
        return results;
    }

    private static void AddFile(List<EvidenceItem> results, string path)
    {
        try
        {
            var info = new FileInfo(path);
            results.Add(new EvidenceItem(path, info.Length, info.CreationTime, info.LastWriteTime, info.LastAccessTime));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Skip unreadable entries.
        }
    }

    /// <summary>
    /// Computes lowercase-hex MD5, SHA-1 and SHA-256 in a single streaming pass.
    /// </summary>
    public static (string Md5, string Sha1, string Sha256) ComputeAllHashes(string path)
    {
        using var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        using var sha1 = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        using var sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920);
        var buffer = new byte[81920];
        int read;
        while ((read = fs.Read(buffer, 0, buffer.Length)) > 0)
        {
            md5.AppendData(buffer, 0, read);
            sha1.AppendData(buffer, 0, read);
            sha256.AppendData(buffer, 0, read);
        }

        return (
            Convert.ToHexString(md5.GetCurrentHash()).ToLowerInvariant(),
            Convert.ToHexString(sha1.GetCurrentHash()).ToLowerInvariant(),
            Convert.ToHexString(sha256.GetCurrentHash()).ToLowerInvariant());
    }
}
