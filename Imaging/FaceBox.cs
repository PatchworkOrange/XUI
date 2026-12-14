namespace XUI.Imaging;

/// <summary>
/// One detected face-like region in an image (pixel coordinates of the examined image).
/// </summary>
public sealed record FaceBox(int X, int Y, int Width, int Height, double Score)
{
    public int CenterX => X + Width / 2;
    public int CenterY => Y + Height / 2;
}
