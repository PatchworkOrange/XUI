namespace XUI.Development;

/// <summary>
/// One parsed compiler/assembler diagnostic (severity "error" or "warning").
/// </summary>
public sealed record BuildError(
    string File,
    int Line,
    int? Column,
    string Severity,
    string? Code,
    string Message);
