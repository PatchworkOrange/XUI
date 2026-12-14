namespace XUI.Development;

/// <summary>
/// Locates build tools: explicitly given folders first, then PATH, then
/// well-known install locations (Visual Studio MSVC tools for ml64/link/cl,
/// Windows Kits for rc.exe, MASM32/NASM/FASM/MinGW folders).
/// </summary>
public static class ToolchainLocator
{
    private static readonly string[] WellKnownDirs =
    [
        @"C:\masm32\bin", @"D:\masm32\bin",
        @"C:\nasm", @"D:\nasm", @"C:\Program Files\NASM",
        @"C:\fasm", @"D:\fasm", @"D:\hla",
        @"C:\Program Files\mingw64\bin", @"C:\mingw64\bin", @"C:\MinGW\bin",
        @"C:\Program Files\CodeBlocks\MinGW\bin",
        @"C:\Program Files\Go\bin",
    ];

    /// <summary>
    /// Finds the first existing candidate executable, or null.
    /// </summary>
    public static string? FindExe(string[] candidates, IEnumerable<string>? extraDirs = null)
    {
        foreach (string candidate in candidates)
        {
            string? hit = FindOne(candidate, extraDirs);
            if (hit != null)
            {
                return hit;
            }
        }

        return null;
    }

    private static readonly HashSet<string> VsToolNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "ml64.exe", "ml.exe", "link.exe", "cl.exe", "lib.exe", "nmake.exe", "dumpbin.exe",
    };

    private static string? FindOne(string candidate, IEnumerable<string>? extraDirs)
    {
        if (Path.IsPathRooted(candidate))
        {
            return File.Exists(candidate) ? candidate : null;
        }

        string fileName = Path.GetFileName(candidate);

        // rc.exe: prefer the Windows Kits resource compiler over PATH copies.
        if (string.Equals(fileName, "rc.exe", StringComparison.OrdinalIgnoreCase))
        {
            string? kits = NewestKitsFile("bin", "rc.exe", "x64");
            if (kits != null)
            {
                return kits;
            }
        }

        foreach (string dir in ExtraDirs(extraDirs))
        {
            string path = Path.Combine(dir, fileName);
            if (File.Exists(path))
            {
                return path;
            }
        }

        // MSVC tools: Visual Studio's current linker/assembler must win over
        // legacy copies (e.g. MASM32's bundled link.exe cannot link x64 objects).
        if (VsToolNames.Contains(fileName))
        {
            string? vs = FindInVisualStudio(fileName);
            if (vs != null)
            {
                return vs;
            }
        }

        foreach (string dir in PathDirs())
        {
            string path = Path.Combine(dir, fileName);
            if (File.Exists(path))
            {
                return path;
            }
        }

        foreach (string dir in WellKnownDirs)
        {
            string path = Path.Combine(dir, fileName);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return FindInVisualStudio(fileName);
    }

    private static IEnumerable<string> ExtraDirs(IEnumerable<string>? extraDirs)
    {
        if (extraDirs == null)
        {
            yield break;
        }

        foreach (string dir in extraDirs)
        {
            if (!string.IsNullOrWhiteSpace(dir))
            {
                yield return dir;
            }
        }
    }

    private static IEnumerable<string> PathDirs()
    {
        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(pathEnv))
        {
            yield break;
        }

        foreach (string dir in pathEnv.Split(Path.PathSeparator))
        {
            string trimmed = dir.Trim().Trim('"');
            if (trimmed.Length > 0)
            {
                yield return trimmed;
            }
        }
    }

    private static string? FindInVisualStudio(string fileName)
    {
        string vsBase = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Microsoft Visual Studio");
        if (!Directory.Exists(vsBase))
        {
            return null;
        }

        try
        {
            // Newest edition/year first via descending sort at each level.
            foreach (string yearDir in Directory.EnumerateDirectories(vsBase).OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
            {
                foreach (string editionDir in Directory
                    .EnumerateDirectories(yearDir)
                    .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    string msvcBase = Path.Combine(editionDir, "VC", "Tools", "MSVC");
                    if (!Directory.Exists(msvcBase))
                    {
                        continue;
                    }

                    foreach (string versionDir in Directory
                        .EnumerateDirectories(msvcBase)
                        .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
                    {
                        foreach (string host in new[] { @"bin\Hostx64\x64", @"bin\Hostx86\x64", @"bin\Hostx64\x86" })
                        {
                            string candidate = Path.Combine(versionDir, host, fileName);
                            if (File.Exists(candidate))
                            {
                                return candidate;
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        return null;
    }

    private static string? NewestKitsDir(string kind)
    {
        string baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "Windows Kits", "10", kind);
        if (!Directory.Exists(baseDir))
        {
            return null;
        }

        try
        {
            return Directory.GetDirectories(baseDir)
                .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? NewestKitsFile(string kind, string file, string sub)
    {
        string baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "Windows Kits", "10", kind);
        if (!Directory.Exists(baseDir))
        {
            return null;
        }

        try
        {
            foreach (string ver in Directory.GetDirectories(baseDir).OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
            {
                string candidate = Path.Combine(ver, sub, file);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        return null;
    }

    /// <summary>
    /// Windows SDK (+ MASM32 x86) library directories for the target bitness.
    /// </summary>
    public static IReadOnlyList<string> WindowsSdkLibDirs(bool x64)
    {
        var dirs = new List<string>();
        string? lib = NewestKitsDir("Lib");
        if (lib != null)
        {
            foreach (string sub in new[] { $"um\\{(x64 ? "x64" : "x86")}", $"ucrt\\{(x64 ? "x64" : "x86")}" })
            {
                string p = Path.Combine(lib, sub);
                if (Directory.Exists(p))
                {
                    dirs.Add(p);
                }
            }
        }

        if (!x64)
        {
            foreach (string root in new[] { @"C:\masm32", @"D:\masm32" })
            {
                string p = Path.Combine(root, "lib");
                if (Directory.Exists(p) && !dirs.Contains(p))
                {
                    dirs.Add(p);
                }
            }
        }

        return dirs;
    }

    /// <summary>
    /// Windows SDK (+ MASM32) include directories.
    /// </summary>
    public static IReadOnlyList<string> WindowsSdkIncludeDirs()
    {
        var dirs = new List<string>();
        string? inc = NewestKitsDir("Include");
        if (inc != null)
        {
            foreach (string sub in new[] { "um", "ucrt", "shared" })
            {
                string p = Path.Combine(inc, sub);
                if (Directory.Exists(p))
                {
                    dirs.Add(p);
                }
            }
        }

        foreach (string root in new[] { @"C:\masm32", @"D:\masm32" })
        {
            string p = Path.Combine(root, "include");
            if (Directory.Exists(p) && !dirs.Contains(p))
            {
                dirs.Add(p);
            }
        }

        return dirs;
    }
}
