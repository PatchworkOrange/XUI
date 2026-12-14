namespace XUI.Theming;

/// <summary>
/// One WCAG contrast requirement between two theme colors.
/// </summary>
public sealed record ContrastCheck(
    string Description,
    string ForegroundKey,
    string BackgroundKey,
    Color Foreground,
    Color Background,
    double Ratio,
    double Required)
{
    public bool Passes => Ratio + 1e-9 >= Required;

    public override string ToString() => $"{Description}: {Ratio:F2}:1 (needs {Required}:1)";
}
