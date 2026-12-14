namespace XUI.Grid;

/// <summary>
/// Options for <see cref="XGrid.ExportToPdf(string, GridPdfOptions?)"/>.
/// </summary>
public sealed class GridPdfOptions
{
    /// <summary>
    /// Printed above the table on the first page (and the PDF's title).
    /// </summary>
    public string? Title
 { get; set; }

    public GridPdfPageSize PageSize { get; set; } = GridPdfPageSize.Letter;

    /// <summary>
    /// null = landscape when the columns need the room.
    /// </summary>
    public bool? Landscape
 { get; set; }

    /// <summary>
    /// Points.
    /// </summary>
    public float FontSize { get; set; } = 8.5f;

    /// <summary>
    /// Points on every side.
    /// </summary>
    public float Margin { get; set; } = 36;

    public bool IncludeSummaries { get; set; } = true;

    /// <summary>
    /// Conditional formatting, column colors, data bars and icons (in light-theme colors).
    /// </summary>
    public bool ApplyFormatting { get; set; } = true;

    public bool SelectedRowsOnly
 { get; set; }

    public bool AlternatingRows { get; set; } = true;
}
