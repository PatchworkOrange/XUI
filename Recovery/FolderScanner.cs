namespace XUI.Recovery;

/// <summary>
/// Directory-tree inventory scan (existing files): the fallback when raw volume
/// access is unavailable (e.g. standard-user session).
/// </summary>
public static class FolderScanner
{
    /// <summary>
    /// Recursively enumerates files/folders under <paramref name="folder"/>.
    /// </summary>
    public static async Task<List<RecoveredFile>> ScanAsync(
        string folder,
        IProgress<(int Done, int Total)>? progress = null,
        CancellationToken ct = default)
    {
        try
        {
            return await Task.Run(() => ScanSync(folder, progress, ct), ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return [];
        }
    }

    private static List<RecoveredFile> ScanSync(
        string folder, IProgress<(int Done, int Total)>? progress, CancellationToken ct)
    {
        var results = new List<RecoveredFile>();
        var stack = new Stack<string>();
        stack.Push(folder);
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
                if (ct.IsCancellationRequested)
                {
                    break;
                }

                bool isDir = Directory.Exists(entry);
                if (isDir)
                {
                    stack.Push(entry);
                }

                string path = entry;
                long size = 0;
                DateTime modified = DateTime.MinValue;
                try
                {
                    var info = new FileInfo(path);
                    if (!isDir)
                    {
                        size = info.Length;
                    }

                    modified = info.LastWriteTime;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }

                results.Add(new RecoveredFile
                {
                    Name = Path.GetFileName(path),
                    ParentPath = Path.GetDirectoryName(path),
                    Size = size,
                    IsDirectory = isDir,
                    Deleted = false,
                    Modified = modified,
                    Source = "Folder scan",
                    OpenContent = isDir ? null : () => File.OpenRead(path),
                });
                progress?.Report((results.Count, 0));
            }
        }

        return results;
    }
}
