namespace XUI.Cognition;

public static partial class LogicEngine
{
    // Node kinds: 0 var, 1 not, 2 and, 3 or, 4 xor, 5 implies, 6 const
    private sealed record Node(int Kind, string? Name = null, Node? Left = null, Node? Right = null, bool Const = false);
}
