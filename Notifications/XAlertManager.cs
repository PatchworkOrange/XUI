using System.ComponentModel;
using System.Diagnostics;
using System.Media;

namespace XUI.Notifications;

/// <summary>
/// Toast notifications: <c>Show("Saved", "Tour budget.xlsx", AlertSeverity.Success)</c> pops a themed alert that
/// slides into a corner of the screen (or of the owner window), stacks with the others, counts down (pausing while
/// the mouse is over it) and goes away. Alerts can carry buttons, a progress bar that you keep updating, an icon or
/// image; extra ones wait in a queue. Every alert can also be kept in an <see cref="XNotificationStore"/>
/// for a notification center. No timers: the toasts animate and count down from their own paint loop.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(AlertClick)), DefaultProperty(nameof(Position))]
[Description("Toast notifications that stack in a corner, with buttons, progress and a history store.")]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("Position", "Host", "Duration", "MaxVisible", "PauseOnHover", "CloseOnClick", "ShowCountdown", "Animation", "AlertWidth", "Store")]
public class XAlertManager : Component
{
    private readonly List<AlertWindow> _open = [];
    private readonly List<AlertWindow> _closing = [];
    private readonly List<XAlert> _queue = [];
    private AlertPosition _position = AlertPosition.BottomRight;
    private AlertHost _host = AlertHost.Screen;
    private Form? _owner;
    private int _duration = 6000;
    private int _maxVisible = 4;
    private int _width = 360;
    private int _spacing = 10;
    private int _margin = 16;
    private int _animationMs = 260;
    private Font? _font;
    private bool _idleHooked;

    public XAlertManager()
    {
    }

    public XAlertManager(IContainer container) : this() => container.Add(this);

    #region Events

    /// <summary>
    /// Before an alert shows; set Cancel to drop it.
    /// </summary>
    public event EventHandler<AlertShowingEventArgs>? AlertShowing;

    /// <summary>
    /// The alert body was clicked.
    /// </summary>
    public event EventHandler<AlertEventArgs>? AlertClick;

    public event EventHandler<AlertButtonEventArgs>? ButtonClick;
    public event EventHandler<AlertClosedEventArgs>? AlertClosed;

    #endregion

    #region Properties

    [Category("Layout"), DefaultValue(AlertPosition.BottomRight)]
    public AlertPosition Position
    {
        get => _position;
        set
        {
            _position = value;
            Relayout(true);
        }
    }

    [Category("Layout"), DefaultValue(AlertHost.Screen), Description("Stack on the screen, or inside the owner window (it follows the window).")]
    public AlertHost Host
    {
        get => _host;
        set
        {
            _host = value;
            Relayout(true);
        }
    }

    [Category("Layout"), DefaultValue(null), Description("The window alerts belong to (Host = Owner stacks inside it). Empty uses the active form.")]
    public Form? Owner
    {
        get => _owner;
        set
        {
            if (_owner == value)
            {
                return;
            }

            if (_owner != null)
            {
                _owner.Move -= OwnerMoved;
                _owner.Resize -= OwnerMoved;
                _owner.FormClosed -= OwnerClosed;
            }

            _owner = value;
            if (_owner != null)
            {
                _owner.Move += OwnerMoved;
                _owner.Resize += OwnerMoved;
                _owner.FormClosed += OwnerClosed;
            }
        }
    }

    [Category("Behavior"), DefaultValue(6000), Description("How long an alert stays (ms); 0 keeps alerts until they are closed.")]
    public int Duration
    {
        get => _duration;
        set => _duration = Math.Max(0, value);
    }

    [Category("Behavior"), DefaultValue(4), Description("Alerts on screen at once; the rest wait their turn.")]
    public int MaxVisible
    {
        get => _maxVisible;
        set
        {
            _maxVisible = Math.Max(1, value);
            Dequeue();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Hovering an alert stops its countdown.")]
    public bool PauseOnHover { get; set; } = true;

    [Category("Behavior"), DefaultValue(true), Description("Clicking the alert body closes it (after AlertClick).")]
    public bool CloseOnClick { get; set; } = true;

    [Category("Behavior"), DefaultValue(false), Description("Play the Windows sound for the severity.")]
    public bool PlaySound
 { get; set; }

    [Category("Behavior"), DefaultValue(null), Description("Keep every alert shown here (for a notification center or bell).")]
    public XNotificationStore? Store
 { get; set; }

    [Category("Appearance"), DefaultValue(true), Description("A thin bar along the bottom that runs down with the time left.")]
    public bool ShowCountdown { get; set; } = true;

    [Category("Appearance"), DefaultValue(AlertAnimation.SlideAndFade)]
    public AlertAnimation Animation { get; set; } = AlertAnimation.SlideAndFade;

    [Category("Appearance"), DefaultValue(260)]
    public int AnimationDuration
    {
        get => _animationMs;
        set => _animationMs = Math.Max(0, value);
    }

    [Category("Appearance"), DefaultValue(360), Description("Alert width (logical pixels).")]
    public int AlertWidth
    {
        get => _width;
        set
        {
            _width = Math.Max(200, value);
        }
    }

    [Category("Layout"), DefaultValue(10)]
    public int Spacing
    {
        get => _spacing;
        set
        {
            _spacing = Math.Max(0, value);
            Relayout(true);
        }
    }

    [Category("Layout"), DefaultValue(16), Description("Distance from the screen / window edges.")]
    public int EdgeMargin
    {
        get => _margin;
        set
        {
            _margin = Math.Max(0, value);
            Relayout(true);
        }
    }

    [Category("Appearance"), DefaultValue(5), Description("Lines of body text before it is cut with an ellipsis.")]
    public int MaxTextLines { get; set; } = 5;

    [Category("Appearance"), AmbientValue(null)]
    public Font Font
    {
        get => _font ?? (_owner?.Font ?? SystemFonts.MessageBoxFont ?? Control.DefaultFont);
        set => _font = value;
    }

    private bool ShouldSerializeFont() => _font != null;
    private void ResetFont() => _font = null;

    /// <summary>
    /// Alerts on screen (newest first).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<XAlert> OpenAlerts => _open.Select(w => w.Alert).ToList();

    /// <summary>
    /// Alerts waiting for room.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<XAlert> QueuedAlerts => _queue;

    #endregion

    #region Showing and closing

    public XAlert Show(
        string caption,
        string text = "",
        AlertSeverity severity = AlertSeverity.Info) => Show(new XAlert(caption, text, severity));

    /// <summary>
    /// Shows an alert (or queues it when MaxVisible are already up) and returns it for later updates.
    /// </summary>
    public XAlert Show(XAlert alert)
    {
        if (alert.IsOpen)
        {
            return alert;
        }

        var e = new AlertShowingEventArgs(alert);
        AlertShowing?.Invoke(this, e);
        if (e.Cancel)
        {
            return alert;
        }

        alert.Manager = this;
        Store?.Add(alert);
        if (_open.Count >= _maxVisible)
        {
            alert.Queued = true;
            _queue.Add(alert);
            return alert;
        }

        Open(alert);
        return alert;
    }

    private void Open(XAlert alert)
    {
        alert.Queued = false;
        var owner = _owner ?? Form.ActiveForm;
        var w = new AlertWindow(this, alert);
        alert.Window = w;
        _open.Insert(0, w);
        if (_host == AlertHost.Owner && owner != null && !owner.IsDisposed)
        {
            w.Owner = owner;
        }

        Relayout(false, w);
        w.ShowNoActivate();
        if (PlaySound)
        {
            (alert.Severity switch
            {
                AlertSeverity.Error => SystemSounds.Hand,
                AlertSeverity.Warning => SystemSounds.Exclamation,
                AlertSeverity.Success => SystemSounds.Asterisk,
                _ => SystemSounds.Asterisk
            }).Play();
        }

        HookIdle();
    }

    /// <summary>
    /// Closes an alert's toast (or drops it from the queue).
    /// </summary>
    public void Close(XAlert alert, AlertCloseReason reason = AlertCloseReason.Code)
    {
        if (alert.Queued)
        {
            _queue.Remove(alert);
            alert.Queued = false;
            AlertClosed?.Invoke(this, new AlertClosedEventArgs(alert, reason));
            return;
        }

        if (alert.Window is not { } w || !_open.Remove(w))
        {
            return;
        }

        _closing.Add(w);
        w.BeginClose(reason);
        Relayout(false);
        Dequeue();
    }

    /// <summary>
    /// Closes every toast and empties the queue.
    /// </summary>
    public void CloseAll()
    {
        foreach (var a in _queue.ToList())
        {
            Close(a);
        }

        foreach (var w in _open.ToList())
        {
            Close(w.Alert);
        }
    }

    internal void WindowGone(AlertWindow w, AlertCloseReason reason)
    {
        _closing.Remove(w);
        _open.Remove(w);
        w.Alert.Window = null;
        AlertClosed?.Invoke(this, new AlertClosedEventArgs(w.Alert, reason));
        Dequeue();
        if (_open.Count == 0 && _closing.Count == 0)
        {
            UnhookIdle();
        }
    }

    private void Dequeue()
    {
        while (_queue.Count > 0 && _open.Count < _maxVisible)
        {
            var a = _queue[0];
            _queue.RemoveAt(0);
            Open(a);
        }
    }

    internal void RaiseClick(XAlert a) => AlertClick?.Invoke(this, new AlertEventArgs(a));
    internal void RaiseButton(XAlert a, AlertButton b) => ButtonClick?.Invoke(this, new AlertButtonEventArgs(a, b));

    #endregion

    #region Layout

    private void OwnerMoved(object? s, EventArgs e)
    {
        if (_host != AlertHost.Owner)
        {
            return;
        }

        bool minimized = _owner?.WindowState == FormWindowState.Minimized;
        foreach (var w in _open)
        {
            w.Visible = !minimized;
        }

        Relayout(true);
    }

    private void OwnerClosed(object? s, EventArgs e)
    {
        foreach (var w in _open.Concat(_closing).ToList())
        {
            w.Dispose();
        }

        _open.Clear();
        _closing.Clear();
        _queue.Clear();
    }

    /// <summary>
    /// The rectangle alerts stack in (screen coordinates).
    /// </summary>
    internal Rectangle StackArea(int dpi)
    {
        int m = Scale(_margin, dpi);
        var owner = _owner ?? (_open.Count > 0 ? _open[0].Owner : null) ?? Form.ActiveForm;
        Rectangle area = _host == AlertHost.Owner && owner != null && !owner.IsDisposed
            ? owner.RectangleToScreen(owner.DisplayRectangle) // XForm leaves its own title bar out of this
            : (owner != null && !owner.IsDisposed ? Screen.FromControl(owner) : Screen.PrimaryScreen!).WorkingArea;
        return Rectangle.Inflate(area, -m, -m);
    }

    internal static int Scale(int v, int dpi) => (int)Math.Round(v * dpi / 96f);

    /// <summary>
    /// Moves every open toast to its slot: newest nearest the corner.
    /// </summary>
    internal void Relayout(bool snap, AlertWindow? fresh = null)
    {
        if (_open.Count == 0)
        {
            return;
        }

        int dpi = _open[0].DeviceDpi;
        var area = StackArea(dpi);
        int gap = Scale(_spacing, dpi);
        bool bottom = _position is AlertPosition.BottomRight or AlertPosition.BottomLeft or AlertPosition.BottomCenter;
        int y = bottom ? area.Bottom : area.Top;
        foreach (var w in _open)
        {
            int x = _position switch
            {
                AlertPosition.BottomLeft or AlertPosition.TopLeft => area.Left,
                AlertPosition.TopCenter or AlertPosition.BottomCenter => area.Left + (area.Width - w.Width) / 2,
                _ => area.Right - w.Width,
            };
            int top = bottom ? y - w.Height : y;
            w.MoveTo(x, top, snap || w == fresh);
            y = bottom ? top - gap : top + w.Height + gap;
        }
    }

    /// <summary>
    /// Which way a toast slides in from (screen pixels per unit of "hidden").
    /// </summary>
    internal Point SlideVector(int width, int dpi) => _position switch
    {
        AlertPosition.TopCenter => new Point(0, -Scale(40, dpi)),
        AlertPosition.BottomCenter => new Point(0, Scale(40, dpi)),
        AlertPosition.BottomLeft or AlertPosition.TopLeft => new Point(-width / 3, 0),
        _ => new Point(width / 3, 0),
    };

    #endregion

    #region Idle safety net

    // the toasts drive themselves from their paint loops; Idle also advances them in case a toast isn't painted
    // (covered by a full-screen window, say), so time-outs still happen on time
    private void HookIdle()
    {
        if (_idleHooked)
        {
            return;
        }

        _idleHooked = true;
        Application.Idle += OnIdle;
    }

    private void UnhookIdle()
    {
        if (!_idleHooked)
        {
            return;
        }

        _idleHooked = false;
        Application.Idle -= OnIdle;
    }

    private void OnIdle(object? s, EventArgs e)
    {
        foreach (var w in _open.Concat(_closing).ToList())
        {
            w.Advance();
        }
    }

    /// <summary>
    /// Advances every toast's clock by <paramref name="ms"/> (tests and demos).
    /// </summary>
    internal void Tick(int ms)
    {
        foreach (var w in _open.Concat(_closing).ToList())
        {
            w.Advance(ms);
        }
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UnhookIdle();
            foreach (var w in _open.Concat(_closing).ToList())
            {
                w.Dispose();
            }

            _open.Clear();
            _closing.Clear();
            _queue.Clear();
            Owner = null;
        }

        base.Dispose(disposing);
    }
}
