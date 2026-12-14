namespace XUI.Downloads;

/// <summary>
/// Persisted progress of one byte-range segment (inclusive [Start, End]).
/// </summary>
public sealed record SegmentState(long Start, long End, long Downloaded);
