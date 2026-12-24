namespace XUI.Grid;

public partial class XGrid
{
    /// <summary>
    /// Clip host so a partially scrolled detail grid never draws over the header.
    /// </summary>
    private sealed class DetailHost : Panel
    {
        public readonly XGrid Grid;

        public DetailHost(XGrid grid)
        {
            Grid = grid;
            Controls.Add(grid);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
    }
}
