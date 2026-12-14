namespace XUI.Pivot;

public partial class XPivotGrid
{
    internal readonly record struct Sel(int Left, int Top, int Right, int Bottom)
    {
        public bool Contains(int col, int row) => col >= Left && col <= Right && row >= Top && row <= Bottom;

        public bool IsEmpty => Left < 0;
    }
}
