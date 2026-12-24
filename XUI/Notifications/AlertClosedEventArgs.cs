namespace XUI.Notifications;

public class AlertClosedEventArgs(XAlert alert, AlertCloseReason reason) : AlertEventArgs(alert)
{
    public AlertCloseReason Reason { get; } = reason;
}
