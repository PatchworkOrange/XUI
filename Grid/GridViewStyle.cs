namespace XUI.Grid;

public enum GridViewStyle
{
    /// <summary>
    /// Rows and columns.
    /// </summary>
    Table,
    /// <summary>
    /// One card per record: a caption and a label / value line per column.
    /// </summary>
    Cards,
    /// <summary>
    /// Compact tiles: an image (if there's an image column), a title and a couple of fields.
    /// </summary>
    Tiles,
}
