namespace XUI.Files;

/// <summary>
/// Dimensions and format of an image, read from its header.
/// </summary>
public sealed record XImageInfo(int Width, int Height, FileFormat Format)
{
    public override string ToString() => $"{Width}×{Height} {Format}";
}
