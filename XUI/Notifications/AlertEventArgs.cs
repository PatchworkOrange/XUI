namespace XUI.Notifications;

public class AlertEventArgs(XAlert alert) : EventArgs
{
    public XAlert Alert { get; } = alert;
}
