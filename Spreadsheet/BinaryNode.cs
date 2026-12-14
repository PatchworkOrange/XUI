namespace XUI.Spreadsheet;

internal sealed record BinaryNode(string Op, Node Left, Node Right) : Node;
