namespace XUI.Renaming;

/// <summary>
/// Preview result for one candidate: destination path plus any validation error.
/// </summary>
public sealed class RenamePreviewItem
{
    public required RenameCandidate Candidate
 { get; init; }

    public required string NewName
 { get; init; }

    public required string DestinationPath
 { get; init; }

    public string? Error
 { get; init; }

    public bool DestinationExists
 { get; init; }

    /// <summary>
    /// True when the destination differs from the source (case-only changes count).
    /// </summary>
    public bool IsChanged =>
        Error == null &&
        !string.Equals(DestinationPath, Candidate.Path, StringComparison.Ordinal);
}
