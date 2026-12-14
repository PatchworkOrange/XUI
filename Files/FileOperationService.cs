using System.Runtime.InteropServices;

namespace XUI.Files;

/// <summary>
/// Copy/move with collision policies and undo records, plus shell recycle-bin
/// deletion. Copy/move expand sources to individual files so undo can pair
/// each created destination back to its original source path.
/// </summary>
public static partial class FileOperationService
{
    public static FileOperationRecord Copy(
        IReadOnlyList<string> sources,
        string destinationFolder,
        CollisionPolicy policy = CollisionPolicy.UniqueName,
        Action<string>? progress = null)
    {
        var engine = new Engine(destinationFolder, policy, progress);
        foreach (string source in sources)
        {
            engine.CopyRoot(source);
        }

        return new FileOperationRecord(
            FileOperationKind.Copy, engine.SourceFiles, engine.DestFiles,
            destinationFolder, engine.CreatedDirs);
    }

    /// <summary>
    /// Recursive copy followed by source deletion (works across volumes).
    /// </summary>
    public static FileOperationRecord Move(
        IReadOnlyList<string> sources,
        string destinationFolder,
        CollisionPolicy policy = CollisionPolicy.UniqueName,
        Action<string>? progress = null)
    {
        var engine = new Engine(destinationFolder, policy, progress);
        foreach (string source in sources)
        {
            engine.CopyRoot(source);
        }

        foreach (string source in sources)
        {
            DeleteTree(source);
        }

        return new FileOperationRecord(
            FileOperationKind.Move, engine.SourceFiles, engine.DestFiles,
            destinationFolder, engine.CreatedDirs);
    }

    /// <summary>
    /// Undoes a copy (deletes created files/dirs) or move (moves files back).
    /// </summary>
    public static bool Undo(FileOperationRecord record)
    {
        switch (record.Kind)
        {
            case FileOperationKind.Copy:
                for (int i = record.Destinations.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        if (File.Exists(record.Destinations[i]))
                        {
                            File.Delete(record.Destinations[i]);
                        }
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                    }
                }

                PruneCreatedDirs(record);
                return true;
            case FileOperationKind.Move:
                for (int i = 0; i < record.Destinations.Count; i++)
                {
                    string dest = record.Destinations[i];
                    string src = record.Sources[i];
                    try
                    {
                        if (!File.Exists(dest))
                        {
                            continue;
                        }

                        string? parent = Path.GetDirectoryName(src);
                        if (parent != null)
                        {
                            Directory.CreateDirectory(parent);
                        }

                        File.Move(dest, src, overwrite: true);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                    }
                }

                PruneCreatedDirs(record);
                return true;
            default:
                return false; // Recycle-bin deletes are undone from the bin itself.
        }
    }

    private static void PruneCreatedDirs(FileOperationRecord record)
    {
        if (record.CreatedDirectories == null)
        {
            return;
        }

        foreach (string dir in record.CreatedDirectories.Reverse())
        {
            try
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, recursive: false);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// Sends files/folders to the Recycle Bin via the shell (FOF_ALLOWUNDO).
    /// </summary>
    public static bool DeleteToRecycleBin(IReadOnlyList<string> sources, out FileOperationRecord record)
    {
        record = new FileOperationRecord(FileOperationKind.Delete, sources.ToList(), [], "");
        if (sources.Count == 0)
        {
            return false;
        }

        const int FO_DELETE = 3;
        const ushort FOF_ALLOWUNDO = 0x40;
        const ushort FOF_NOCONFIRMATION = 0x10;
        var op = new SHFILEOPSTRUCT
        {
            wFunc = FO_DELETE,
            pFrom = string.Join("\0", sources) + "\0\0",
            fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION,
        };
        return SHFileOperation(ref op) == 0 && !op.fAnyOperationsAborted;
    }

    private static void DeleteTree(string path)
    {
        if (Directory.Exists(path))
        {
            foreach (string child in Directory.EnumerateFileSystemEntries(path))
            {
                DeleteTree(child);
            }

            Directory.Delete(path, recursive: false);
        }
        else if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static string UniquePath(string path, bool isDir)
    {
        string dir = Path.GetDirectoryName(path) ?? ".";
        string name = Path.GetFileName(path);
        string stem = isDir ? name : Path.GetFileNameWithoutExtension(name);
        string ext = isDir ? "" : Path.GetExtension(name);
        for (int n = 2; n < 10000; n++)
        {
            string candidate = Path.Combine(dir, $"{stem} ({n}){ext}");
            if (!File.Exists(candidate) && !Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return path;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);
}
