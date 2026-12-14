namespace XUI.Files;

/// <summary>
/// How one relative file path differs between two compared folders.
/// </summary>
public enum FolderDiffKind
{
    OnlyInA,
    OnlyInB,
    Different,
    Same,
}
