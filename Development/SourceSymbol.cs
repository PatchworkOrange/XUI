namespace XUI.Development;

/// <summary>
/// One extracted source symbol (procedure, label, constant, macro, function…).
/// </summary>
public sealed record SourceSymbol(string Name, string Kind, int Line, string Detail = "");
