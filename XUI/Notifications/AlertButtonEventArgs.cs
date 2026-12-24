namespace XUI.Notifications;

public class AlertButtonEventArgs(XAlert alert, AlertButton button) : AlertEventArgs(alert)
{
    public AlertButton Button { get; } = button;
}
