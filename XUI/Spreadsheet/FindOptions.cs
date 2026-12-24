namespace XUI.Spreadsheet;

public sealed record FindOptions(bool MatchCase = false, bool EntireCell = false, bool InFormulas = true, bool AllSheets = false);
