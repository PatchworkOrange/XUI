namespace XUI.Development;

/// <summary>
/// A fully resolved build: ordered steps plus the expected output path.
/// </summary>
public sealed record BuildPlan(
    IReadOnlyList<BuildPlanStep> Steps,
    string OutputPath,
    string ProjectDir);
