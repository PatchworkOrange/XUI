namespace XUI.Files;

/// <summary>
/// One compared file: sizes and SHA-256 hashes (when computed) per side.
/// </summary>
public sealed record FolderDiffEntry(
    FolderDiffKind Kind,
    string RelativePath,
    long SizeA,
    long SizeB,
    string? HashA,
    string? HashB)
{
    public string DisplayKind => Kind switch
    {
        FolderDiffKind.OnlyInA => "Only in A",
        FolderDiffKind.OnlyInB => "Only in B",
        FolderDiffKind.Different => "Different",
        _ => "Same",
    };

    public string ShortHashA => HashA != null && HashA.Length > 12 ? HashA[..12] : HashA ?? "—";
    public string ShortHashB => HashB != null && HashB.Length > 12 ? HashB[..12] : HashB ?? "—";
}
