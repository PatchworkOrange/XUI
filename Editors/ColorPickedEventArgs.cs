namespace XUI.Editors;

internal sealed class ColorPickedEventArgs(Color color, bool close) : EventArgs
{
    public Color Color { get; } = color;
    public bool Close { get; } = close;
}
