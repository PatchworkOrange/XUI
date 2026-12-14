namespace XUI.PE;

/// <summary>
/// One comparator row: a property and its values in files A and B.
/// </summary>
public sealed record PeDiffRow(string Item, string A, string B)
{
    public bool Different => !string.Equals(A, B, StringComparison.Ordinal);
}
