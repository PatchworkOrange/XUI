using System.Runtime.InteropServices;

namespace XUI.Spreadsheet;

public partial class XSpreadsheet
{
    private enum Drag
    {
        None,
        Select,
        ColResize,
        RowResize,
        Fill,
        ColSelect,
        RowSelect,
        Point
    }
}
