namespace XUI.WebSecurity;

public sealed partial class RobotsRules
{
    private sealed record Group(List<string> Agents, List<(bool Allow, string Prefix)> Rules);
}
