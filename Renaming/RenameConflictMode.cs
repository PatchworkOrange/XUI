namespace XUI.Renaming;

/// <summary>
/// How apply resolves a destination that already exists.
/// </summary>
public enum RenameConflictMode
{
    Skip,
    Overwrite,
    Unique,
}
