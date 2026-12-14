namespace XUI.Controls;

/// <summary>
/// One proportional segment on an <see cref="XFileMap"/> bar.
/// </summary>
public sealed record FileMapSegment(
    long Start,
    long Length,
    string Label,
    Color? Color = null,
    string? Tag = null);
