namespace XUI.Net;

public sealed record IrcChatEventArgs(string From, string Target, string Text, bool IsNotice, bool IsAction);
