namespace XUI.Barcodes;

/// <summary>
/// A one-dimensional symbol: bar modules (true = dark), which modules are guard bars (drawn longer), 
/// and the human-readable text.
/// </summary>
public sealed class LinearSymbol
{
    public required bool[] Modules
 { get; init; }

    public bool[] Guards { get; init; } = [];

    /// <summary>
    /// Human-readable text pieces and the module range each sits under 
    /// (EAN puts the first digit outside the bars).
    /// </summary>
    public List<(string Text, int From, int To)> TextRuns { get; init; } = [];

    /// <summary>
    /// The text actually encoded (with any check digit added).
    /// </summary>
    public string Encoded { get; init; } = "";
}
