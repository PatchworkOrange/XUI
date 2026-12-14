namespace XUI.Development;

/// <summary>
/// One resolved build step: located executable (null when missing) and final arguments.
/// </summary>
public sealed record BuildPlanStep(
    string Name,
    string? ExePath,
    string[] ExeCandidates,
    string Arguments,
    string WorkingDirectory,
    bool Optional);
