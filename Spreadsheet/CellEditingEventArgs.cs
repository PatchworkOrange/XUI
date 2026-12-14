using System.ComponentModel;

namespace XUI.Spreadsheet;

public class CellEditingEventArgs(Worksheet sheet, CellAddress cell, string input) : CancelEventArgs
{
    public Worksheet Sheet { get; } = sheet;

    public CellAddress Cell { get; } = cell;

    public string Input { get; set; } = input;
}
