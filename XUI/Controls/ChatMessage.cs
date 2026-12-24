namespace XUI.Controls;

/// <summary>
/// One message in an <see cref="XChatTranscript"/>.
/// </summary>
public sealed record ChatMessage(bool IsUser, string Speaker, string Text);
