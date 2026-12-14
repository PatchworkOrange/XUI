namespace XUI.Cognition;

/// <summary>
/// One specialist "brain cell" cluster in Eve's mind: a named faculty with
/// its own deterministic machinery where possible (math, logic, spatial,
/// music, vision, drawing) and grounded retrieval/LLM paths where not
/// (programming, memory, self). Routing picks the region; the region's
/// engine answers — the general brain only improvises when no region claims it.
/// </summary>
public sealed record BrainRegion(
    string Id,
    string DisplayName,
    string Domain,
    IReadOnlyList<string> Keywords,
    IReadOnlyList<string> Capabilities)
{
    public bool Matches(string text) =>
        Keywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));
}
