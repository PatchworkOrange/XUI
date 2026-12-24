namespace XUI.Editors;

public partial class XItemList
{
    public readonly record struct Item(string Text, bool IsHeader = false, object? Tag = null);
}
