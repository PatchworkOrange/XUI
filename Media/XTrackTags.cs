namespace XUI.Media;

/// <summary>
/// Common tags read from an audio file.
/// </summary>
public sealed record XTrackTags(
    string? Title,
    string? Artist,
    string? Album,
    string? Year,
    string? Genre,
    string? Comment,
    string? TagVersion)
{
    public bool IsEmpty => Title is null && Artist is null && Album is null && Year is null && Genre is null;

    public override string ToString() => $"{Artist ?? "?"} — {Title ?? "?"} ({Album ?? "?"}, {Year ?? "?"})";
}
