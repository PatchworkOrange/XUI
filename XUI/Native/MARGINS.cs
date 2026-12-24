namespace XUI.Native;

internal struct MARGINS
{
    public int Left;

    public int Right;

    public int Top;

    public int Bottom;

    public MARGINS(int all)
    {
        Left = (Right = (Top = (Bottom = all)));
    }
}
