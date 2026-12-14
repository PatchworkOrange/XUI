namespace XUI.Editors;

/// <summary>
/// Where the caret is in a table: row and column (0-based) and the table's size.
/// </summary>
public readonly record struct RichTableCell(int Row, int Column, int RowCount, int ColumnCount);
