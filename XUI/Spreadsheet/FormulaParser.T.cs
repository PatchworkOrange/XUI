namespace XUI.Spreadsheet;

internal static partial class FormulaParser
{
    private enum T
    {
        Num,
        Str,
        Bool,
        Err,
        Ref,
        Name,
        Op,
        LParen,
        RParen,
        Comma,
        Colon,
        End
    }
}
