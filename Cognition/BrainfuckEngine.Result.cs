namespace XUI.Cognition;

public static partial class BrainfuckEngine
{
    public sealed record Result(bool Success, string Output, long Steps, string? Error);
}
