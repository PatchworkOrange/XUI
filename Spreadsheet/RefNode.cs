namespace XUI.Spreadsheet;

internal sealed record RefNode(string? Sheet, int Row, int Col, bool AbsRow, bool AbsCol) : Node;
