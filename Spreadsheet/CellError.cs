namespace XUI.Spreadsheet;

public sealed class CellError
{
    public static readonly CellError Div0 = new CellError("#DIV/0!");

    public static readonly CellError Value = new CellError("#VALUE!");

    public static readonly CellError Ref = new CellError("#REF!");

    public static readonly CellError Name = new CellError("#NAME?");

    public static readonly CellError NA = new CellError("#N/A");

    public static readonly CellError Num = new CellError("#NUM!");

    public static readonly CellError Null = new CellError("#NULL!");

    public static readonly CellError Circular = new CellError("#CIRC!");

    public string Code
 { get; }

    private CellError(string code)
    {
        Code = code;
    }

    public static CellError? FromCode(string code)
    {
        return new CellError[8] {
            Div0,
            Value,
            Ref,
            Name,
            NA,
            Num,
            Null,
            Circular }.FirstOrDefault((CellError e) => e.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
    }

    public override string ToString()
    {
        return Code;
    }
}
