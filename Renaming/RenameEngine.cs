using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Renaming;

/// <summary>
/// Batch-rename engine: applies a rule pipeline to file/folder names, previews with
/// validation (invalid chars, reserved names, duplicate targets), and applies plans
/// two-phase (via temp names) so case-only and cyclic renames are safe.
/// </summary>
public static class RenameEngine
{
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    // ---------------------------------------------------------------- preview

    public static List<RenamePreviewItem> Preview(
        IReadOnlyList<RenameCandidate> candidates,
        IReadOnlyList<RenameRule> rules,
        string? targetFolder = null)
    {
        var items = new List<RenamePreviewItem>();
        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            string originalName = Path.GetFileName(candidate.Path);
            string newName = originalName;
            string? error = null;
            try
            {
                newName = ApplyRules(originalName, candidate.IsDirectory, candidate.Path, rules, i);
                error = ValidateName(newName);
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or RegexMatchTimeoutException)
            {
                error = ex.Message;
                newName = originalName;
            }

            string destDir = targetFolder ?? Path.GetDirectoryName(candidate.Path) ?? "";
            string destPath = destDir.Length > 0 ? Path.Combine(destDir, newName) : newName;
            bool exists = (File.Exists(destPath) || Directory.Exists(destPath)) &&
                !string.Equals(destPath, candidate.Path, StringComparison.OrdinalIgnoreCase);
            items.Add(new RenamePreviewItem
            {
                Candidate = candidate,
                NewName = newName,
                DestinationPath = destPath,
                Error = error,
                DestinationExists = exists,
            });
        }

        // Duplicate targets (changed items only): flag every offender.
        var dupGroups = items
            .Where(it => it.Error == null && !string.Equals(it.DestinationPath, it.Candidate.Path, StringComparison.Ordinal))
            .GroupBy(it => it.DestinationPath, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1);
        var dupSet = new HashSet<RenamePreviewItem>(dupGroups.SelectMany(g => g));
        if (dupSet.Count > 0)
        {
            var result = new List<RenamePreviewItem>(items.Count);
            foreach (var it in items)
            {
                result.Add(dupSet.Contains(it)
                    ? new RenamePreviewItem
                    {
                        Candidate = it.Candidate,
                        NewName = it.NewName,
                        DestinationPath = it.DestinationPath,
                        DestinationExists = it.DestinationExists,
                        Error = "Duplicate target name",
                    }
                    : it);
            }

            items = result;
        }

        return items;
    }

    private static string? ValidateName(string name)
    {
        if (name.Length == 0)
        {
            return "Empty name";
        }

        if (name is "." or "..")
        {
            return "Invalid name";
        }

        if (name.Any(c => Path.GetInvalidFileNameChars().Contains(c) || char.IsControl(c)))
        {
            return "Contains invalid filename characters";
        }

        if (name.EndsWith('.') || name.EndsWith(' '))
        {
            return "Name must not end with a dot or space";
        }

        string baseName = Path.GetFileNameWithoutExtension(name);
        if (ReservedNames.Contains(baseName))
        {
            return $"'{baseName}' is a reserved device name";
        }

        return null;
    }

    // ---------------------------------------------------------------- apply

    public static RenameApplyResult Apply(
        IReadOnlyList<RenamePreviewItem> plan,
        RenameAction action,
        RenameConflictMode conflict,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        var applied = new List<RenameOperation>();
        var errors = new List<string>();
        var actionable = plan.Where(p => p.IsChanged).ToList();

        // Resolve final destinations with conflict handling up front.
        var finals = new Dictionary<RenamePreviewItem, string>();
        var overwrites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in actionable)
        {
            string dest = item.DestinationPath;
            bool clash = (File.Exists(dest) || Directory.Exists(dest)) &&
                !string.Equals(dest, item.Candidate.Path, StringComparison.OrdinalIgnoreCase);
            if (!clash)
            {
                finals[item] = dest;
                continue;
            }

            switch (conflict)
            {
                case RenameConflictMode.Skip:
                    errors.Add($"Skipped (destination exists): {dest}");
                    break;
                case RenameConflictMode.Overwrite:
                    finals[item] = dest;
                    overwrites.Add(dest);
                    break;
                case RenameConflictMode.Unique:
                    finals[item] = UniquePath(dest);
                    break;
            }
        }

        int done = 0;
        if (action == RenameAction.CopyToFolder)
        {
            foreach (var item in actionable)
            {
                ct.ThrowIfCancellationRequested();
                if (!finals.TryGetValue(item, out string? dest))
                {
                    continue;
                }

                try
                {
                    if (overwrites.Contains(dest))
                    {
                        DeletePath(dest, item.Candidate.IsDirectory);
                    }

                    CopyPath(item.Candidate.Path, dest, item.Candidate.IsDirectory);
                    applied.Add(new RenameOperation(item.Candidate.Path, dest, item.Candidate.IsDirectory, action));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    errors.Add($"Copy failed for {item.Candidate.Path}: {ex.Message}");
                }

                progress?.Report(++done);
            }

            return new RenameApplyResult(applied, errors);
        }

        // Phase 1: move everything to temp names in the destination directory.
        var temps = new Dictionary<RenamePreviewItem, string>();
        foreach (var item in actionable)
        {
            ct.ThrowIfCancellationRequested();
            if (!finals.ContainsKey(item))
            {
                continue;
            }

            string destDir = Path.GetDirectoryName(finals[item]) ?? "";
            string temp = Path.Combine(destDir.Length > 0 ? destDir : ".", "~ren" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                if (item.Candidate.IsDirectory)
                {
                    Directory.Move(item.Candidate.Path, temp);
                }
                else
                {
                    File.Move(item.Candidate.Path, temp);
                }

                temps[item] = temp;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add($"Rename failed for {item.Candidate.Path}: {ex.Message}");
            }
        }

        // Phase 2: temp -> final.
        foreach (var (item, temp) in temps)
        {
            ct.ThrowIfCancellationRequested();
            string dest = finals[item];
            try
            {
                if (overwrites.Contains(dest))
                {
                    DeletePath(dest, item.Candidate.IsDirectory);
                }

                if (item.Candidate.IsDirectory)
                {
                    Directory.Move(temp, dest);
                }
                else
                {
                    File.Move(temp, dest);
                }

                applied.Add(new RenameOperation(item.Candidate.Path, dest, item.Candidate.IsDirectory, action));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add($"Finalize failed for {item.Candidate.Path}: {ex.Message}");
                try
                {
                    if (item.Candidate.IsDirectory)
                    {
                        Directory.Move(temp, item.Candidate.Path);
                    }
                    else
                    {
                        File.Move(temp, item.Candidate.Path);
                    }
                }
                catch (Exception)
                { /* best-effort rollback */
                }
            }

            progress?.Report(++done);
        }

        return new RenameApplyResult(applied, errors);
    }

    private static string UniquePath(string dest)
    {
        if (!File.Exists(dest) && !Directory.Exists(dest))
        {
            return dest;
        }

        string dir = Path.GetDirectoryName(dest) ?? "";
        string name = Path.GetFileNameWithoutExtension(dest);
        string ext = Path.GetExtension(dest);
        for (int i = 2; i < 10000; i++)
        {
            string candidate = Path.Combine(dir, $"{name} ({i}){ext}");
            if (!File.Exists(candidate) && !Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return dest;
    }

    private static void DeletePath(string path, bool isDirectory)
    {
        if (isDirectory)
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        else if (File.Exists(path))
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }
    }

    private static void CopyPath(string source, string dest, bool isDirectory)
    {
        if (!isDirectory)
        {
            File.Copy(source, dest, overwrite: false);
            return;
        }

        Directory.CreateDirectory(dest);
        foreach (string entry in Directory.EnumerateFileSystemEntries(source))
        {
            string target = Path.Combine(dest, Path.GetFileName(entry));
            if (Directory.Exists(entry))
            {
                CopyPath(entry, target, isDirectory: true);
            }
            else
            {
                File.Copy(entry, target, overwrite: false);
            }
        }
    }

    // ---------------------------------------------------------------- rule application

    private static string ApplyRules(string name, bool isDirectory, string fullPath,
        IReadOnlyList<RenameRule> rules, int sequenceIndex)
    {
        string current = name;
        foreach (var rule in rules)
        {
            current = ApplyRule(current, isDirectory, fullPath, rule, sequenceIndex);
        }

        return current;
    }

    private static string ApplyRule(string name, bool isDirectory, string fullPath, RenameRule rule, int seq)
    {
        switch (rule.Method)
        {
            case RenameMethod.AddText:
                return TransformScoped(name, isDirectory, rule.Scope,
                    s => rule.Text + s + rule.Text2);
            case RenameMethod.RemoveText:
                return TransformScoped(name, isDirectory, rule.Scope,
                    s => RemoveByMode(s, rule));
            case RenameMethod.ReplaceText:
                return TransformScoped(name, isDirectory, rule.Scope,
                    s => ReplaceText(s, rule.Text, rule.Text2, rule.Flag1, rule.Flag2));
            case RenameMethod.ChangeCase:
                return TransformScoped(name, isDirectory, rule.Scope,
                    s => ChangeCase(s, rule.Number1));
            case RenameMethod.ChangeExtension:
                if (isDirectory)
                {
                    return name;
                }

                {
                    string baseName = Path.GetFileNameWithoutExtension(name);
                    string ext = rule.Text.Trim().TrimStart('.');
                    return ext.Length == 0 ? baseName : baseName + "." + ext;
                }

            case RenameMethod.TrimSpaces:
                return TransformScoped(name, isDirectory, rule.Scope,
                    s => TrimSpaces(s, rule.Flag1, rule.Flag2));
            case RenameMethod.Numbering:
                {
                    long value = (long)rule.Number1 + (long)seq * rule.Number2;
                    string num = rule.Number3 > 0
                        ? value.ToString(CultureInfo.InvariantCulture).PadLeft(rule.Number3, '0')
                        : value.ToString(CultureInfo.InvariantCulture);
                    return TransformScoped(name, isDirectory, RenameScope.Name,
                        s => rule.Flag1 ? num + rule.Text + s : s + rule.Text + num);
                }

            case RenameMethod.Timestamp:
                {
                    DateTime when;
                    try
                    {
                        when = rule.Flag1 ? File.GetCreationTime(fullPath) : File.GetLastWriteTime(fullPath);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        when = DateTime.Now;
                    }

                    string stamp = when.ToString(rule.Text.Length > 0 ? rule.Text : "yyyy-MM-dd");
                    return TransformScoped(name, isDirectory, RenameScope.Name,
                        s => rule.Flag2 ? stamp + rule.Text2 + s : s + rule.Text2 + stamp);
                }

            case RenameMethod.RemoveAccents:
                return TransformScoped(name, isDirectory, rule.Scope, RemoveAccents);
            default:
                return name;
        }
    }

    private static string TransformScoped(string name, bool isDirectory, RenameScope scope, Func<string, string> transform)
    {
        if (isDirectory)
        {
            return scope == RenameScope.Extension ? name : transform(name);
        }

        string ext = Path.GetExtension(name);
        string baseName = ext.Length > 0 ? name[..^ext.Length] : name;
        string extText = ext.TrimStart('.');
        if (ext.Length == 0 && scope == RenameScope.Extension)
        {
            return name;
        }

        string newBase = scope is RenameScope.Name or RenameScope.Both ? transform(baseName) : baseName;
        string newExt = scope is RenameScope.Extension or RenameScope.Both ? transform(extText) : extText;
        return newExt.Length > 0 ? newBase + "." + newExt : newBase;
    }

    private static string RemoveByMode(string s, RenameRule rule)
    {
        switch (rule.Number3)
        {
            case 1: // at position (1-based start, count)
                {
                    int start = Math.Clamp(rule.Number1 - 1, 0, s.Length);
                    int count = Math.Clamp(rule.Number2, 0, s.Length - start);
                    return s[..start] + s[(start + count)..];
                }

            case 2: // first N
                return s[Math.Min(Math.Max(0, rule.Number1), s.Length)..];
            case 3: // last N
                return s[..Math.Max(0, s.Length - Math.Max(0, rule.Number1))];
            default: // literal
                return rule.Text.Length == 0 ? s : RemoveLiteral(s, rule.Text, rule.Flag2);
        }
    }

    private static string RemoveLiteral(string s, string literal, bool matchCase)
    {
        string result = s;
        int idx;
        while ((idx = result.IndexOf(literal,
                   matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            result = result[..idx] + result[(idx + literal.Length)..];
        }

        return result;
    }

    private static string ReplaceText(string s, string find, string replacement, bool useRegex, bool matchCase)
    {
        if (useRegex)
        {
            return Regex.Replace(s, find, replacement,
                matchCase ? RegexOptions.None : RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2));
        }

        if (matchCase)
        {
            return find.Length == 0 ? s : s.Replace(find, replacement, StringComparison.Ordinal);
        }

        return Regex.Replace(s, Regex.Escape(find), replacement.Replace("$", "$$"), RegexOptions.IgnoreCase);
    }

    private static string ChangeCase(string s, int mode) => mode switch
    {
        0 => s.ToLowerInvariant(),
        1 => s.ToUpperInvariant(),
        2 => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant()),
        3 => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..].ToLowerInvariant(),
        _ => s,
    };

    private static string TrimSpaces(string s, bool collapse, bool removeAll)
    {
        if (removeAll)
        {
            return s.Replace(" ", "", StringComparison.Ordinal).Trim();
        }

        string trimmed = s.Trim();
        return collapse ? Regex.Replace(trimmed, @"\s+", " ") : trimmed;
    }

    private static string RemoveAccents(string s)
    {
        string decomposed = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
