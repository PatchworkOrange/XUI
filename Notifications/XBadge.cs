using System.ComponentModel;

namespace XUI.Notifications;

/// <summary>
/// Adds a count / text badge to the corner of any control (drop it on a form and set "BadgeText on XBadge1"
/// for a button, tab strip, picture…). Counts above MaxCount show as "99+"; "0" hides the badge unless ShowZero.
/// A badge pops when its text changes.
/// </summary>
[ToolboxItem(true)]
[ProvideProperty("BadgeText", typeof(Control))]
[ProvideProperty("BadgeColor", typeof(Control))]
[Description("Count or text badges on the corner of any control.")]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("Position", "Offset", "MaxCount", "ShowZero", "Color", "TextColor")]
public class XBadge : Component, IExtenderProvider
{
    private readonly Dictionary<Control, BadgeOverlay> _badges = [];
    private BadgePosition _position = BadgePosition.TopRight;
    private Point _offset = new(-6, -6);
    private int _maxCount = 99;
    private bool _showZero;
    private Color _color;
    private Color _textColor = Color.White;

    public XBadge()
    {
    }

    public XBadge(IContainer container) : this() => container.Add(this);

    public bool CanExtend(object extendee) => extendee is Control and not Form and not BadgeOverlay;

    [Category("Appearance"), DefaultValue(BadgePosition.TopRight)]
    public BadgePosition Position
    {
        get => _position;
        set
        {
            _position = value;
            RefreshAll();
        }
    }

    [Category("Appearance"), Description("Shift from the corner (logical pixels; negative values pull the badge outside the control).")]
    public Point Offset
    {
        get => _offset;
        set
        {
            _offset = value;
            RefreshAll();
        }
    }

    private bool ShouldSerializeOffset() => _offset != new Point(-6, -6);
    private void ResetOffset() => Offset = new Point(-6, -6);

    [Category("Behavior"), DefaultValue(99)]
    public int MaxCount
    {
        get => _maxCount;
        set
        {
            _maxCount = Math.Max(1, value);
            RefreshAll();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Show \"0\" instead of hiding the badge.")]
    public bool ShowZero
    {
        get => _showZero;
        set
        {
            _showZero = value;
            RefreshAll();
        }
    }

    [Category("Appearance"), Description("Badge color (empty = the theme's danger color).")]
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            RefreshAll();
        }
    }

    private bool ShouldSerializeColor() => !_color.IsEmpty;
    private void ResetColor() => Color = Color.Empty;

    [Category("Appearance")]
    public Color TextColor
    {
        get => _textColor;
        set
        {
            _textColor = value;
            RefreshAll();
        }
    }

    private bool ShouldSerializeTextColor() => _textColor != Color.White;
    private void ResetTextColor() => TextColor = Color.White;

    [Category("Appearance"), DefaultValue(""), Description("Badge text or count for this control (empty hides it).")]
    public string GetBadgeText(Control control) => _badges.TryGetValue(control, out var b) ? b.Raw : "";

    public void SetBadgeText(Control control, string? value)
    {
        value ??= "";
        if (!_badges.TryGetValue(control, out var b))
        {
            if (value.Length == 0)
            {
                return;
            }

            _badges[control] = b = new BadgeOverlay(this, control);
            control.Disposed += (_, _) =>
            {
                if (_badges.Remove(control, out var o))
                {
                    o.Dispose();
                }
            };
        }

        b.SetText(value);
    }

    [Category("Appearance"), Description("This control's badge color (empty = the badge's Color).")]
    public Color GetBadgeColor(Control control) => _badges.TryGetValue(control, out var b) ? b.OwnColor : Color.Empty;

    public void SetBadgeColor(Control control, Color value)
    {
        if (!_badges.TryGetValue(control, out var b))
        {
            SetBadgeText(control, " ");
            b = _badges[control];
            b.SetText("");
        }

        b.OwnColor = value;
        b.Invalidate();
    }

    /// <summary>
    /// Sets a count badge (0 hides it unless ShowZero).
    /// </summary>
    public void SetCount(Control control, int count) => SetBadgeText(control, count.ToString());

    /// <summary>
    /// The text actually shown ("99+", "" when hidden).
    /// </summary>
    public string GetDisplayText(Control control) => _badges.TryGetValue(control, out var b) && b.Visible ? b.Shown : "";

    internal string Display(string raw)
    {
        if (raw.Trim().Length == 0)
        {
            return "";
        }

        if (int.TryParse(raw, out int n))
        {
            return n <= 0 && !_showZero ? "" : n > _maxCount ? _maxCount + "+" : n.ToString();
        }

        return raw;
    }

    internal bool InDesign => DesignMode;

    private void RefreshAll()
    {
        foreach (var b in _badges.Values)
        {
            b.Reposition();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var b in _badges.Values)
            {
                b.Dispose();
            }

            _badges.Clear();
        }

        base.Dispose(disposing);
    }
}
