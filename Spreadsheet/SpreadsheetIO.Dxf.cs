using System.IO.Compression;

namespace XUI.Spreadsheet;

public static partial class SpreadsheetIO
{
    private sealed record Dxf(Color Back, Color Fore, bool? Bold, bool? Italic);
}
