namespace XUI.Net;

public sealed record XChatMessage(string Sender, string Text, ChatMessageKind Kind, DateTimeOffset Time)
{
    public static XChatMessage Say(string sender, string text)
    {
        return new XChatMessage(sender, text, ChatMessageKind.Chat, DateTimeOffset.Now);
    }

    public override string ToString()
    {
        return (Kind == ChatMessageKind.Chat) ? (Sender + ": " + Text) : ("* " + Text);
    }
}
