namespace XUI.Files;

/// <summary>
/// What to do when a copy/move destination already exists.
/// </summary>
public enum CollisionPolicy
{
    /// <summary>
    /// Replace the destination file.
    /// </summary>
    Overwrite,

    /// <summary>
    /// Create "name (2).ext", "name (3).ext", … instead.
    /// </summary>
    UniqueName,

    /// <summary>
    /// Leave the destination untouched and skip the source file.
    /// </summary>
    Skip,
}
