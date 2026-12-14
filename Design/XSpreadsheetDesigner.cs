using XUI.Spreadsheet;

namespace XUI.Design;

public sealed class XSpreadsheetDesigner : XDataDesigner
{
    protected override string DataProperty => "WorkbookData";

    protected override string EditVerb => "Edit workbook…";

    protected override string FileFilter => "Workbooks|*.xlsx;*.csv";

    protected override (Control, Func<string>, string) CreateEditor(string data)
    {
        XSpreadsheet xSpreadsheet = (XSpreadsheet)Control;
        XSpreadsheet ed = new XSpreadsheet
        {
            ShowFormulaBar = true,
            ShowSheetTabs = true
        };
        if (data.Length > 0)
        {
            ed.WorkbookData = data;
        }

        return (ed, () => XSpreadsheet.EncodeWorkbook(ed.Workbook), "Type values and formulas, format with the right-click menu; sheets via the tabs.");
    }

    protected override string ImportFile(string path)
    {
        Workbook book = (path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? CsvBook(path) : SpreadsheetIO.LoadXlsx(path));
        return XSpreadsheet.EncodeWorkbook(book);
    }

    private static Workbook CsvBook(string path)
    {
        Workbook workbook = new Workbook();
        SpreadsheetIO.LoadCsv(workbook.Sheets[0], File.ReadAllText(path));
        return workbook;
    }
}
