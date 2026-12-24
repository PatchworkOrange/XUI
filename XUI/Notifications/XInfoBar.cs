using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Notifications;

/// <summary>
/// An inline message bar (dock it to the top of a form or panel): severity tint and icon, bold title, message
/// that wraps, an optional action button and a close button. Opening and closing animate its height.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Severity), nameof(Title), nameof(Message), nameof(ActionText), nameof(IsClosable), nameof(IsOpen))]
[DefaultEvent(nameof(ActionClick)), DefaultProperty(nameof(Message))]
[Description("Inline message bar with severity, title, message, action and close buttons.")]
public class XInfoBar : XControl
{
    private AlertSeverity _severity = AlertSeverity.Info;
    private string _title = "";
    private string _message = "";
    private string _action = "";
    private string _glyph = "";
    private bool _closable = true;
    private bool _isOpen = true;
    private bool _showIcon = true;
    private readonly AnimatedValue _open;
    private Rectangle _actionRect;
    private Rectangle _closeRect;
    private int _hot; // 1 action, 2 close
    private Font? _bold;

    public XInfoBar()
    {
        _open = CreateAnimation(1);
        Dock = DockStyle.Top;
    }

    protected override Size DefaultSize => new(480, 48);

    [Category("Action")]
    public event EventHandler? ActionClick;

    /// <summary>
    /// Raised before the bar closes from its close button; set Cancel to keep it.
    /// </summary>
    [Category("Action")]
    public event CancelEventHandler? Closing;

    [Category("Action")]
    public event EventHandler? Closed;

    [Category("Appearance"), DefaultValue(AlertSeverity.Info)]
    public AlertSeverity Severity
    {
        get => _severity;
        set
        {
            _severity = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? "";
            Remeasure();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    public string Message
    {
        get => _message;
        set
        {
            _message = value ?? "";
            Remeasure();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Text of the action button (empty = no button).")]
    public string ActionText
    {
        get => _action;
        set
        {
            _action = value ?? "";
            Remeasure();
        }
    }

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    [Category("Appearance"), DefaultValue(""), Description("Segoe Fluent Icons glyph; empty uses the severity's icon.")]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowIcon
    {
        get => _showIcon;
        set
        {
            _showIcon = value;
            Remeasure();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool IsClosable
    {
        get => _closable;
        set
        {
            _closable = value;
            Remeasure();
        }
    }

    /// <summary>
    /// Shown or not; changing it animates the height (Visible follows at the end).
    /// </summary>
    [Category("Behavior"), DefaultValue(true)]
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (_isOpen == value)
            {
                return;
            }

            _isOpen = value;
            if (value)
            {
                Visible = true;
                Height = 1;
            }

            _open.AnimateTo(value ? 1 : 0, DesignMode || !IsHandleCreated || !Visible ? 0 : 220);
            if (!_open.IsAnimating)
            {
                Height = value ? NaturalHeight() : 0;
                if (!value)
                {
                    Visible = false;
                    Closed?.Invoke(this, EventArgs.Empty);
                }
            }

            Invalidate();
        }
    }

    /// <summary>
    /// Opens the bar with new content.
    /// </summary>
    public void Show(string title, string message, AlertSeverity severity = AlertSeverity.Info, string actionText = "")
    {
        _title = title ?? "";
        _message = message ?? "";
        _severity = severity;
        _action = actionText ?? "";
        if (_isOpen)
        {
            Remeasure();
        }
        else
        {
            IsOpen = true;
        }

        Invalidate();
    }

    private Font Bold => _bold != null && _bold.Size == Font.Size ? _bold : (_bold = new Font(Font, FontStyle.Bold));

    protected override void OnFontChanged(EventArgs e)
    {
        _bold?.Dispose();
        _bold = null;
        base.OnFontChanged(e);
        Remeasure();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_open.IsAnimating && _isOpen && Dock != DockStyle.Fill)
        {
            int h = NaturalHeight();
            if (Height != h)
            {
                Height = h;
            }
        }
    }

    private void Remeasure()
    {
        if (_isOpen && !_open.IsAnimating)
        {
            Height = NaturalHeight();
        }

        Invalidate();
    }

    private int IconW => _showIcon ? S(28) : 0;
    private int ActionW => _action.Length > 0 ? TextRenderer.MeasureText(_action, Font).Width + S(24) : 0;

    private Rectangle TextBounds(int width)
    {
        int left = S(14) + (_showIcon ? IconW + S(10) : 0);
        int right = width - S(12) - (_closable ? S(28) : 0) - (_action.Length > 0 ? ActionW + S(10) : 0);
        return Rectangle.FromLTRB(left, S(12), Math.Max(left + S(40), right), S(12));
    }

    private string Combined => _title.Length > 0 && _message.Length > 0 ? _title + "  " + _message : _title + _message;

    /// <summary>
    /// The height the content needs at the current width.
    /// </summary>
    public int NaturalHeight()
    {
        var tb = TextBounds(Width);
        int h = TextRenderer.MeasureText(
            Combined.Length > 0 ? Combined : " ",
            Font,
            new Size(tb.Width, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        return Math.Max(S(48), h + S(24));
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var c = AlertSeverityColor();
        var back = ColorUtil.Blend(Parent?.BackColor is { A: 255 } pb ? pb : t.Surface, c, t.IsDark ? 0.16f : 0.10f);
        var rc = new Rectangle(0, 0, Width - 1, Math.Max(1, Height - 1));
        Painter.FillShape(g, back, rc, S(6), CornerShape);
        Painter.DrawShape(g, ColorUtil.Blend(back, c, 0.45f), 1f, rc, S(6), CornerShape);
        int natural = NaturalHeight();
        int midY = Math.Min(Height, natural) / 2;
        if (_showIcon)
        {
            var ir = new Rectangle(S(14), natural > S(56) ? S(12) : midY - IconW / 2, IconW, IconW);
            using (var ib = new SolidBrush(c))
            {
                g.FillEllipse(ib, ir);
            }

            GlyphPainter.Draw(g, _glyph.Length > 0 ? _glyph : _severity switch
            {
                AlertSeverity.Success => "E73E",
                AlertSeverity.Warning => "E7BA",
                AlertSeverity.Error => "E711",
                _ => "E946"
            }, ir, t.IsDark ? Color.FromArgb(0x1F, 0x1F, 0x1F) : Color.White, S(14));
        }

        var tb = TextBounds(Width);
        tb.Height = natural - S(24);
        // title in bold, then the message on the same line (wrapping under it)
        var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.Top;
        if (_title.Length > 0 && _message.Length > 0)
        {
            int tw = TextRenderer.MeasureText(g, _title, Bold, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            int oneLine = TextRenderer.MeasureText(g, Combined, Font, new Size(tb.Width, int.MaxValue), flags).Height;
            if (oneLine <= Font.Height + 2)
            {
                TextRenderer.DrawText(
                    g,
                    _title,
                    Bold,
                    new Point(tb.Left, tb.Top + (tb.Height - Font.Height) / 2),
                    t.Text,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(
                    g,
                    _message,
                    Font,
                    new Rectangle(tb.Left + tw + S(8), tb.Top, tb.Width - tw - S(8), tb.Height),
                    t.Text,
                    flags | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    _title,
                    Bold,
                    new Rectangle(tb.Left, tb.Top, tb.Width, Font.Height),
                    t.Text,
                    TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(
                    g,
                    _message,
                    Font,
                    new Rectangle(tb.Left, tb.Top + Font.Height + S(2), tb.Width, tb.Height),
                    t.Text,
                    flags);
            }
        }
        else
        {
            TextRenderer.DrawText(
                g,
                Combined,
                _title.Length > 0 ? Bold : Font,
                tb,
                t.Text,
                flags | (tb.Height <= Font.Height + 2 ? TextFormatFlags.VerticalCenter : 0));
        }

        _actionRect = _closeRect = Rectangle.Empty;
        int x = Width - S(12);
        if (_closable)
        {
            _closeRect = new Rectangle(x - S(28), midY - S(14), S(28), S(28));
            if (_hot == 2)
            {
                Painter.FillShape(g, ColorUtil.Blend(back, t.Text, 0.12f), _closeRect, S(4), CornerShape);
            }

            GlyphPainter.Draw(g, "E711", _closeRect, t.Text, S(11));
            x = _closeRect.Left - S(4);
        }

        if (_action.Length > 0)
        {
            _actionRect = new Rectangle(x - ActionW, midY - S(15), ActionW, S(30));
            Painter.FillShape(
                g,
                _hot == 1 ? ColorUtil.Blend(back, t.Text, 0.16f) : ColorUtil.Blend(back, t.Text, 0.08f),
                _actionRect,
                S(5),
                CornerShape);
            Painter.DrawShape(g, ColorUtil.Blend(back, t.Text, 0.25f), 1f, _actionRect, S(5), CornerShape);
            TextRenderer.DrawText(
                g,
                _action,
                Font,
                _actionRect,
                t.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        // height animation
        if (_open.IsAnimating || Height != (int)(natural * _open.Value))
        {
            int h = Math.Max(0, (int)Math.Round(natural * _open.Value));
            if (!_open.IsAnimating && !_isOpen)
            {
                Height = 0;
                Visible = false;
                Closed?.Invoke(this, EventArgs.Empty);
            }
            else if (Height != h && (_open.IsAnimating || _isOpen))
            {
                Height = h;
            }
        }
    }

    private Color AlertSeverityColor() => XAlert.SeverityColor(_severity, Theme);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hot = _actionRect.Contains(e.Location) ? 1 : _closeRect.Contains(e.Location) ? 2 : 0;
        if (hot != _hot)
        {
            _hot = hot;
            Cursor = hot > 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = 0;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_actionRect.Contains(e.Location))
        {
            ActionClick?.Invoke(this, EventArgs.Empty);
        }
        else if (_closeRect.Contains(e.Location))
        {
            CloseFromButton();
        }
    }

    internal void CloseFromButton()
    {
        var c = new CancelEventArgs();
        Closing?.Invoke(this, c);
        if (!c.Cancel)
        {
            IsOpen = false;
        }
    }

    internal void ClickAction() => ActionClick?.Invoke(this, EventArgs.Empty);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bold?.Dispose();
        }

        base.Dispose(disposing);
    }
}
