namespace XUI.Controls;

/// <summary>
/// A foldable range: the header line stays visible, lines Start+1 .. End hide when collapsed.
/// </summary>
public readonly record struct FoldRange(int Start, int End);
