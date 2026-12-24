namespace XUI.Notifications;

public partial class XNotificationCenter
{
    private sealed record Entry(XAlert? Alert, string? Group, int Top, int Height);
}
