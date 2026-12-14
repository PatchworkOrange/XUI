namespace XUI.FileSearch;

/// <summary>
/// Criteria for a file search (name pattern, content text, size/date/extension filters).
/// </summary>
public sealed class FileSearchOptions
{
    /// <summary>
    /// Root folder (or a single file) to search from.
    /// </summary>
    public required string Root
 { get; init; }

    /// <summary>
    /// Name pattern: substring match, or regex when <see cref="UseRegex"/> is set. Empty = everything.
    /// </summary>
    public string NamePattern { get; init; } = "";

    public bool UseRegex
 { get; init; }

    public bool MatchCase
 { get; init; }

    /// <summary>
    /// Content text to grep for (ANSI/UTF-8/UTF-16LE). Null/empty = filename-only search.
    /// </summary>
    public string? ContentText
 { get; init; }

    /// <summary>
    /// Extension filter like ".txt" (empty = all). Case-insensitive.
    /// </summary>
    public string[] Extensions { get; init; } = [];

    public long MinSize { get; init; } = -1;
    public long MaxSize { get; init; } = -1;

    public DateTime? ModifiedAfter
 { get; init; }

    public DateTime? ModifiedBefore
 { get; init; }

    public bool IncludeSubfolders { get; init; } = true;
    public bool IncludeHidden { get; init; } = true;

    public int MaxResults { get; init; } = 100_000;

    /// <summary>
    /// Content search reads at most this many bytes per file.
    /// </summary>
    public long MaxContentBytes { get; init; } = 16 * 1024 * 1024;
}
