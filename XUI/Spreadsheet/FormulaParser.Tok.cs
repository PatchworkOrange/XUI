namespace XUI.Spreadsheet;

internal static partial class FormulaParser
{
    private readonly record struct Tok(T Kind, string Text);
}
