namespace XUI.Vector;

/// <summary>
/// A point in vector-document coordinates.
/// </summary>
public readonly record struct VecPoint(double X, double Y)
{
    public static VecPoint operator +(VecPoint a, VecPoint b) => new(a.X + b.X, a.Y + b.Y);
    public static VecPoint operator -(VecPoint a, VecPoint b) => new(a.X - b.X, a.Y - b.Y);
}
