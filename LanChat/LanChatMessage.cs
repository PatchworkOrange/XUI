namespace XUI.LanChat;

/// <summary>
/// One chat message travelling the LAN mesh (group chat, direct message, or info share).
/// </summary>
public sealed record LanChatMessage(
    string Id,
    string From,
    string Text,
    DateTimeOffset Timestamp,
    string Kind = "chat",
    string? ToName = null)
{
    public bool IsDirect => Kind == "dm";
}
