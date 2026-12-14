using System.ComponentModel;
using XUI.Theming;

namespace XUI.Notifications;

/// <summary>
/// One notification. Shown by <see cref="XAlertManager"/> as a toast and kept in an
/// <see cref="XNotificationStore"/>. Changing Caption, Text, Progress or Severity while it is on screen
/// updates the toast (progress toasts for downloads, exports…).
/// </summary>
public sealed class XAlert
{
    private string _caption = "";
    private string _text = "";
    private AlertSeverity _severity;
    private double? _progress;
    private bool _read;

    public XAlert()
    {
    }

    public XAlert(string caption, string text = "", AlertSeverity severity = AlertSeverity.Info)
    {
        _caption = caption ?? "";
        _text = text ?? "";
        _severity = severity;
    }

    /// <summary>
    /// Raised when anything visible changes (the toast and the notification center repaint).
    /// </summary>
    public event EventHandler? Changed;

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    public string Caption
    {
        get => _caption;
        set
        {
            _caption = value ?? "";
            OnChanged();
        }
    }

    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            OnChanged();
        }
    }

    public AlertSeverity Severity
    {
        get => _severity;
        set
        {
            _severity = value;
            OnChanged();
        }
    }

    /// <summary>
    /// 0–1 shows a progress bar (null hides it). An alert with progress below 1 doesn't time out.
    /// </summary>
    public double? Progress
    {
        get => _progress;
        set
        {
            _progress = value is double d ? Math.Clamp(d, 0, 1) : null;
            OnChanged();
        }
    }

    /// <summary>
    /// Segoe Fluent Icons glyph ("E8A5"); empty uses the severity's icon.
    /// </summary>
    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph { get; set; } = "";

    public Image? Image
 { get; set; }

    /// <summary>
    /// Overrides the severity color (stripe and icon).
    /// </summary>
    public Color AccentColor
 { get; set; }

    public List<AlertButton> Buttons { get; } = [];

    /// <summary>
    /// How long the toast stays (ms); null uses the manager's Duration, 0 keeps it until closed.
    /// </summary>
    public int? Duration
 { get; set; }

    public bool ShowCloseButton { get; set; } = true;

    /// <summary>
    /// Small text under the caption ("Sync · just now"); empty shows nothing.
    /// </summary>
    public string Source { get; set; } = "";

    public DateTime Time { get; set; } = DateTime.Now;

    public object? Tag
 { get; set; }

    /// <summary>
    /// Read in the notification center (showing it as a toast doesn't mark it read).
    /// </summary>
    public bool IsRead
    {
        get => _read;
        set
        {
            if (_read == value)
            {
                return;
            }

            _read = value;
            OnChanged();
            ReadChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    internal event EventHandler? ReadChanged;

    /// <summary>
    /// True while its toast is on screen (or waiting in the queue).
    /// </summary>
    public bool IsOpen => Window != null || Queued;

    internal AlertWindow? Window;
    internal bool Queued;
    internal XAlertManager? Manager;

    /// <summary>
    /// Closes its toast (it stays in the notification store).
    /// </summary>
    public void Close() => Manager?.Close(this, AlertCloseReason.Code);

    public XAlert AddButton(string text, object? tag = null, bool primary = false)
    {
        Buttons.Add(new AlertButton(text, tag, primary));
        return this;
    }

    public override string ToString() => Caption;

    /// <summary>
    /// The stripe / icon color for a severity in a theme.
    /// </summary>
    public static Color SeverityColor(AlertSeverity s, XTheme t) => s switch
    {
        AlertSeverity.Success => t.Success,
        AlertSeverity.Warning => t.Warning,
        AlertSeverity.Error => t.Danger,
        AlertSeverity.Info => t.Accent,
        _ => t.TextMuted,
    };

    public static string SeverityGlyph(AlertSeverity s) => s switch
    {
        AlertSeverity.Success => "E930",
        AlertSeverity.Warning => "E7BA",
        AlertSeverity.Error => "EA39",
        AlertSeverity.Info => "E946",
        _ => "EA8F",
    };

    internal Color Color(XTheme t) => AccentColor.IsEmpty ? SeverityColor(_severity, t) : AccentColor;

    internal string IconGlyph => Glyph.Length > 0 ? Glyph : SeverityGlyph(_severity);

    /// <summary>
    /// "just now", "5 min ago", "2 h ago", "Yesterday 14:05", "Mar 3".
    /// </summary>
    public static string TimeAgo(DateTime t, DateTime now)
    {
        var d = now - t;
        if (d.TotalSeconds < 60)
        {
            return "just now";
        }

        if (d.TotalMinutes < 60)
        {
            return $"{(int)d.TotalMinutes} min ago";
        }

        if (t.Date == now.Date)
        {
            return $"{(int)d.TotalHours} h ago";
        }

        if (t.Date == now.Date.AddDays(-1))
        {
            return "Yesterday " + t.ToString("t");
        }

        return t.ToString(t.Year == now.Year ? "MMM d" : "MMM d, yyyy");
    }
}
