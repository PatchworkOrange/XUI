namespace XUI.Spreadsheet;

public class CellValidationEventArgs(Worksheet sheet, CellAddress cell, string input, string message) : CellEventArgs(sheet, cell)
{
    public string Input { get; } = input;

    public string Message { get; } = message;

    public bool Retry
 { get; set; }

    public bool Handled
 { get; set; }
}
