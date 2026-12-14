namespace XUI.Development;

/// <summary>
/// Outcome of a build run.
/// </summary>
public sealed record BuildResult(bool Success, int ExitCode, string? FailedStep);
