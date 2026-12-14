namespace XUI.Media;

/// <summary>
/// One entry in a playlist: a path/URL with optional title and duration.
/// </summary>
public sealed record PlaylistEntry(string Path, string? Title = null, double? Seconds = null)
{
    public override string ToString() => Title is { Length: > 0 } ? $"{Title} — {Path}" : Path;
}
