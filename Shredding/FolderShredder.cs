namespace XUI.Shredding;

/// <summary>
/// Folder-level shredding (every file overwritten, then directories removed bottom-up)
/// and free-space wiping (chunk files filled, overwritten, and deleted).
/// </summary>
public static class FolderShredder
{
    public static ShredTotals ShredFolder(
        string folder, ShredOptions options,
        IProgress<ShredProgress>? progress = null,
        CancellationToken ct = default)
    {
        string root = Path.GetFullPath(folder);
        var files = new List<string>();
        var dirs = new List<string>();
        Collect(root, files, dirs);

        long bytes = 0;
        int done = 0;
        foreach (string file in files)
        {
            ct.ThrowIfCancellationRequested();
            var result = FileShredder.ShredFile(
                file, options, progress, fileLabel: file,
                filesCompleted: done, filesTotal: files.Count, ct);
            bytes += result.BytesWritten;
            done++;
        }

        int removed = 0;
        foreach (string dir in dirs.OrderByDescending(d => d.Length))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, recursive: false);
                    removed++;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Non-empty (locked file) or already gone — leave it and continue.
            }
        }

        return new ShredTotals(files.Count, bytes, removed);
    }

    private static void Collect(string root, List<string> files, List<string> dirs)
    {
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            string dir = stack.Pop();
            dirs.Add(dir);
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
                    continue; // never follow links
                }

                if (attrs.HasFlag(FileAttributes.Directory))
                {
                    stack.Push(entry);
                }
                else
                {
                    files.Add(entry);
                }
            }
        }
    }

    /// <summary>
    /// Wipes free space in <paramref name="directory"/>: fills the volume with chunk
    /// files, overwrites them with the configured passes, then deletes them.
    /// </summary>
    public static ShredTotals WipeFreeSpace(
        string directory, ShredOptions options,
        IProgress<ShredProgress>? progress = null,
        CancellationToken ct = default)
    {
        string dir = Path.GetFullPath(directory);
        var chunks = new List<string>();
        long chunkSize = 64L * 1024 * 1024;
        try
        {
            int index = 0;
            while (!ct.IsCancellationRequested)
            {
                var drive = new DriveInfo(Path.GetPathRoot(dir) ?? dir);
                if (drive.AvailableFreeSpace <= chunkSize + (chunkSize / 4))
                {
                    break;
                }

                string chunkPath = Path.Combine(dir, $"~shred{index}.tmp");
                using (var fs = new FileStream(chunkPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    var buffer = new byte[options.ChunkSize];
                    long written = 0;
                    while (written < chunkSize)
                    {
                        ct.ThrowIfCancellationRequested();
                        int n = (int)Math.Min(buffer.Length, chunkSize - written);
                        fs.Write(buffer, 0, n);
                        written += n;
                    }

                    fs.Flush(flushToDisk: true);
                }

                chunks.Add(chunkPath);
                index++;
                progress?.Report(new ShredProgress(chunkPath, 0, options.Passes, 0, chunkSize, chunks.Count, 0));
            }
        }
        catch (IOException)
        {
            // Disk full is the expected termination condition.
        }

        long bytes = 0;
        int done = 0;
        foreach (string chunk in chunks)
        {
            ct.ThrowIfCancellationRequested();
            var result = FileShredder.ShredFile(
                chunk, options, progress, fileLabel: chunk,
                filesCompleted: done, filesTotal: chunks.Count, ct);
            bytes += result.BytesWritten;
            done++;
        }

        return new ShredTotals(chunks.Count, bytes, 0);
    }
}
