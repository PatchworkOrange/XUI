namespace XUI.Spreadsheet;

internal sealed record UnaryNode(char Op, Node Operand) : Node;
