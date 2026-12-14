using System.Security.Cryptography;

namespace XUI.Files;

/// <summary>
/// Recursive folder comparison by relative path, then size, then SHA-256
/// content hash for files present on both sides. Files only (empty folders
/// are not reported).
/// </summary>
public static class FolderComparer
{
    public static List<FolderDiffEntry> Compare(
        string dirA,
        string dirB,
        bool hashCommonFiles = true,
        Action<string>? progress = null,
        CancellationToken ct = default)
    {
        var filesA = EnumerateRelative(dirA);
        var filesB = EnumerateRelative(dirB);
        var keys = filesA.Keys.Union(filesB.Keys).OrderBy(k => k, StringComparer.OrdinalIgnoreCase);

        var result = new List<FolderDiffEntry>();
        foreach (string key in keys)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Invoke(key);
            bool inA = filesA.TryGetValue(key, out string? pathA);
            bool inB = filesB.TryGetValue(key, out string? pathB);

            if (inA && !inB)
            {
                result.Add(new FolderDiffEntry(FolderDiffKind.OnlyInA, key, SizeOf(pathA!), 0, null, null));
                continue;
            }

            if (!inA && inB)
            {
                result.Add(new FolderDiffEntry(FolderDiffKind.OnlyInB, key, 0, SizeOf(pathB!), null, null));
                continue;
            }

            long sizeA = SizeOf(pathA!);
            long sizeB = SizeOf(pathB!);
            string? hashA = null;
            string? hashB = null;
            bool same;
            if (sizeA != sizeB)
            {
                same = false;
                if (hashCommonFiles)
                {
                    hashA = TryHash(pathA!);
                    hashB = TryHash(pathB!);
                }
            }
            else if (hashCommonFiles)
            {
                hashA = TryHash(pathA!);
                hashB = TryHash(pathB!);
                same = hashA != null && string.Equals(hashA, hashB, StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                same = true; // size-only comparison requested
            }

            result.Add(new FolderDiffEntry(
                same ? FolderDiffKind.Same : FolderDiffKind.Different,
                key, sizeA, sizeB, hashA, hashB));
        }

        return result;
    }

    private static Dictionary<string, string> EnumerateRelative(string root)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(root))
        {
            return map;
        }

        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(root, file).Replace('\\', '/');
            map[rel] = file;
        }

        return map;
    }

    private static long SizeOf(string path)
    {
        try
        {
            return new FileInfo(path).Length;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return -1;
        }
    }

    private static string? TryHash(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
