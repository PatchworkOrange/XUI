using System.Security.Cryptography;

namespace XUI.Shredding;

/// <summary>
/// Securely overwrites a file's contents pass-by-pass (fixed patterns or random filler),
/// optionally verifying by read-back, then renames and deletes it.
/// </summary>
public static class FileShredder
{
    public static ShredResult ShredFile(
        string path, ShredOptions options,
        IProgress<ShredProgress>? progress = null,
        string fileLabel = "",
        int filesCompleted = 0, int filesTotal = 1,
        CancellationToken ct = default)
    {
        string fullPath = Path.GetFullPath(path);
        var info = new FileInfo(fullPath);
        long length = info.Length;
        if (info.IsReadOnly)
        {
            File.SetAttributes(fullPath, info.Attributes & ~FileAttributes.ReadOnly);
        }

        long written = 0;
        bool allVerified = options.Verify;
        using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var buffer = new byte[options.ChunkSize];
            for (int pass = 0; pass < options.Passes; pass++)
            {
                ct.ThrowIfCancellationRequested();
                byte? pattern = options.PatternForPass?.Invoke(pass, options.Passes);
                int seed = RandomNumberGenerator.GetInt32(int.MinValue, int.MaxValue);
                var rng = pattern == null ? new Random(seed) : null;

                stream.Position = 0;
                long doneInPass = 0;
                while (doneInPass < length)
                {
                    ct.ThrowIfCancellationRequested();
                    int chunk = (int)Math.Min(buffer.Length, length - doneInPass);
                    Fill(buffer.AsSpan(0, chunk), pattern, rng);
                    stream.Write(buffer, 0, chunk);
                    doneInPass += chunk;
                    written += chunk;
                    progress?.Report(new ShredProgress(
                        fileLabel.Length > 0 ? fileLabel : fullPath,
                        pass + 1, options.Passes, doneInPass, length, filesCompleted, filesTotal));
                }

                stream.Flush(flushToDisk: true);

                if (options.Verify)
                {
                    stream.Position = 0;
                    var verifyRng = pattern == null ? new Random(seed) : null;
                    var expected = new byte[options.ChunkSize];
                    var actual = new byte[options.ChunkSize];
                    long verified = 0;
                    while (verified < length)
                    {
                        ct.ThrowIfCancellationRequested();
                        int chunk = (int)Math.Min(expected.Length, length - verified);
                        Fill(expected.AsSpan(0, chunk), pattern, verifyRng);
                        int got = 0;
                        while (got < chunk)
                        {
                            int n = stream.Read(actual, got, chunk - got);
                            if (n <= 0)
                            {
                                break;
                            }

                            got += n;
                        }

                        if (got != chunk ||
                            !actual.AsSpan(0, chunk).SequenceEqual(expected.AsSpan(0, chunk)))
                        {
                            allVerified = false;
                            break;
                        }

                        verified += chunk;
                    }
                }
            }
        }

        if (options.DeleteAfter)
        {
            string target = fullPath;
            if (options.RenameBeforeDelete)
            {
                string renamed = Path.Combine(
                    Path.GetDirectoryName(fullPath)!,
                    "~" + Path.GetRandomFileName().Replace(".", ""));
                File.Move(fullPath, renamed);
                target = renamed;
            }

            File.Delete(target);
        }

        return new ShredResult(written, options.Passes, allVerified);
    }

    private static void Fill(Span<byte> destination, byte? pattern, Random? rng)
    {
        if (pattern.HasValue)
        {
            destination.Fill(pattern.Value);
        }
        else
        {
            rng!.NextBytes(destination);
        }
    }
}
