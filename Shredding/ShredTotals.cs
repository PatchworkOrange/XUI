namespace XUI.Shredding;

/// <summary>
/// Totals returned by folder/free-space shredding.
/// </summary>
public sealed record ShredTotals(int Files, long BytesWritten, int DirectoriesRemoved);
