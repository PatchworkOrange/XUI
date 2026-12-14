namespace XUI.PE;

/// <summary>
/// Aggregated resource-directory entries for one resource type.
/// </summary>
public sealed record PeResourceSummary(string TypeName, int EntryCount, long TotalSize);
