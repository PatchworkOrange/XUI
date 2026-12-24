using System.Data;

namespace XUI.Charts;

public sealed class HeatmapCellEventArgs(int row, int column, string rowLabel, string columnLabel, double value) : EventArgs
{
    public int Row { get; } = row;
    public int Column { get; } = column;
    public string RowLabel { get; } = rowLabel;
    public string ColumnLabel { get; } = columnLabel;

    /// <summary>
    /// NaN for a missing cell.
    /// </summary>
    public double Value { get; } = value;
}
