namespace XUI.Notifications;

/// <summary>
/// A button on an alert ("Undo", "Open", "Retry").
/// </summary>
public sealed class AlertButton(string text, object? tag = null, bool primary = false)
{
    public string Text { get; set; } = text;
    public object? Tag { get; set; } = tag;

    /// <summary>
    /// Drawn in the accent color.
    /// </summary>
    public bool IsPrimary { get; set; } = primary;

    /// <summary>
    /// Close the alert when clicked (default true).
    /// </summary>
    public bool ClosesAlert { get; set; } = true;

    public override string ToString() => Text;
}
