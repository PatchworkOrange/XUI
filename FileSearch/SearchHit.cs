namespace XUI.FileSearch;

/// <summary>
/// One search result. <see cref="MatchCount"/> is -1 for filename-only searches.
/// </summary>
public sealed record SearchHit(string Path, long Size, DateTime Modified, int MatchCount, string Snippet);
