namespace XUI.Spreadsheet;

internal sealed record FuncNode(string Name, IReadOnlyList<Node> Args) : Node;
