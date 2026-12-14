using System.Runtime.InteropServices;

namespace XUI.Files;

public static partial class FileOperationService
{
    // ---------------------------------------------------------------- engine

    private sealed class Engine(string destinationFolder, CollisionPolicy policy, Action<string>? progress)
    {
        public List<string> SourceFiles { get; } = [];
        public List<string> DestFiles { get; } = [];
        public List<string> CreatedDirs { get; } = [];

        public void CopyRoot(string source)
        {
            if (Directory.Exists(source))
            {
                string name = Path.GetFileName(source.TrimEnd('\\', '/'));
                if (!TryResolveRoot(name, isDir: true, out string destRoot))
                {
                    return;
                }

                EnsureDir(destRoot);
                CopyTree(source, destRoot);
            }
            else if (File.Exists(source))
            {
                string name = Path.GetFileName(source);
                if (!TryResolveRoot(name, isDir: false, out string destFile))
                {
                    return;
                }

                CopyFile(source, destFile);
            }
        }

        private bool TryResolveRoot(string name, bool isDir, out string destPath)
        {
            destPath = Path.Combine(destinationFolder, name);
            bool exists = isDir ? Directory.Exists(destPath) : File.Exists(destPath);
            if (!exists)
            {
                return true;
            }

            switch (policy)
            {
                case CollisionPolicy.Skip:
                    return false;
                case CollisionPolicy.UniqueName:
                    destPath = UniquePath(destPath, isDir);
                    return true;
                default: // Overwrite
                    return true;
            }
        }

        private void CopyTree(string sourceDir, string destDir)
        {
            foreach (string dir in Directory.EnumerateDirectories(sourceDir))
            {
                string sub = Path.Combine(destDir, Path.GetFileName(dir));
                EnsureDir(sub);
                CopyTree(dir, sub);
            }

            foreach (string file in Directory.EnumerateFiles(sourceDir))
            {
                string dest = Path.Combine(destDir, Path.GetFileName(file));
                if (File.Exists(dest))
                {
                    switch (policy)
                    {
                        case CollisionPolicy.Skip:
                            continue;
                        case CollisionPolicy.UniqueName:
                            dest = UniquePath(dest, isDir: false);
                            break;
                    }
                }

                CopyFile(file, dest);
            }
        }

        private void CopyFile(string source, string dest)
        {
            File.Copy(source, dest, overwrite: true);
            SourceFiles.Add(source);
            DestFiles.Add(dest);
            progress?.Invoke(source);
        }

        private void EnsureDir(string dir)
        {
            if (Directory.Exists(dir))
            {
                return;
            }

            Directory.CreateDirectory(dir);
            CreatedDirs.Add(dir);
        }
    }
}
