namespace XUI.Spreadsheet;

public sealed record DataValidation
{
    public CellRange Range
 { get; set; }

    public ValidationType Type { get; set; } = ValidationType.List;

    public ValidationOperator Operator { get; set; } = ValidationOperator.Between;

    public string Value1 { get; set; } = "";

    public string Value2 { get; set; } = "";

    public bool AllowBlank { get; set; } = true;

    public bool ShowDropDown { get; set; } = true;

    public string ErrorTitle { get; set; } = "";

    public string ErrorMessage { get; set; } = "";

    public string InputMessage { get; set; } = "";
}
