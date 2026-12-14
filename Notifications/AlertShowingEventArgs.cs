namespace XUI.Notifications;

public class AlertShowingEventArgs(XAlert alert) : AlertEventArgs(alert)
{
    public bool Cancel
 { get; set; }
}
