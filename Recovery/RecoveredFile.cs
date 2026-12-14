namespace XUI.Recovery;

/// <summary>
/// One file (or folder) entry found by a recovery scan. Content is exposed lazily via
/// <see cref="OpenContent"/> so large files are not buffered during scanning; the volume
/// reader used by the scanner must stay alive until recovery completes.
/// </summary>
public sealed class RecoveredFile
{
    /// <summary>
    /// Display name (file or folder name; first character may be '_' for FAT deletions).
    /// </summary>
    public required string Name
 { get; init; }

    /// <summary>
    /// Resolved parent path (e.g. <c>\Users\me\Documents</c>), or null when unknown.
    /// </summary>
    public string? ParentPath
 { get; set; }

    /// <summary>
    /// File size in bytes (0 for folders).
    /// </summary>
    public long Size
 { get; init; }

    public bool IsDirectory
 { get; init; }

    /// <summary>
    /// True when the entry is a deleted record (NTFS inactive / FAT 0xE5).
    /// </summary>
    public bool Deleted
 { get; init; }

    public DateTime Modified
 { get; init; }

    /// <summary>
    /// Provenance detail, e.g. "NTFS MFT record 12345" or "FAT root directory".
    /// </summary>
    public string Source { get; init; } = "";

    /// <summary>
    /// Opens a readable stream over the file bytes, or null for folders/unavailable data.
    /// </summary>
    public Func<Stream?>? OpenContent
 { get; init; }

    /// <summary>
    /// Containing path + name, for display.
    /// </summary>
    public string DisplayPath => string.IsNullOrEmpty(ParentPath)
        ? Name
        : ParentPath!.TrimEnd('\\') + "\\" + Name;

    /// <summary>
    /// Extension including dot ("" for folders/no extension), for type columns.
    /// </summary>
    public string Extension => IsDirectory ? "" : Path.GetExtension(Name) ?? "";
}
