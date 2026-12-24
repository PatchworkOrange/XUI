using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using XUI.Drawing;
using XUI.Native;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed drop-down list (owner-drawn ComboBox).
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XComboBoxDesigner, XUI")]
[Description("Themed drop-down list with a configurable border and themed items.")]

public partial class XComboBox : ComboBox
{
    private bool _hover;
    private int _radius = 4;
    private CornerShape _cornerShape = XUI.Theming.ThemeManager.DefaultShape;
    private Color _fill;
    private Color _border;
    private Color _itemHover;
    private Color _arrow;
    private Color _text;

    public XComboBox()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
        DrawMode = DrawMode.OwnerDrawFixed;
        DropDownStyle = ComboBoxStyle.DropDownList;
        FlatStyle = FlatStyle.Flat;
        ItemHeight = 24;
        ThemeManager.ThemeChanged += OnTheme;
    }

    [DefaultValue(DrawMode.OwnerDrawFixed), Browsable(false)]
    public new DrawMode DrawMode
    {
        get => base.DrawMode;
        set => base.DrawMode = value;
    }

    [DefaultValue(ComboBoxStyle.DropDownList), Category("Appearance"), Description("DropDownList picks from the list; DropDown also lets you type.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public new ComboBoxStyle DropDownStyle
    {
        get => base.DropDownStyle;
        set => base.DropDownStyle = value;
    }

    [DefaultValue(24)]
    public new int ItemHeight
    {
        get => base.ItemHeight;
        set => base.ItemHeight = value;
    }

    [Category("Appearance"), DefaultValue(4)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int CornerRadius
    {
        get => _radius;
        set
        {
            value = Math.Max(0, value);
            if (_radius == value)
            {
                return;
            }

            _radius = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(XUI.Theming.ThemeManager.DefaultShape)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public CornerShape CornerShape
    {
        get => _cornerShape;
        set
        {
            if (_cornerShape == value)
            {
                return;
            }

            _cornerShape = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color FillColor
    {
        get => _fill;
        set
        {
            if (_fill == value)
            {
                return;
            }

            _fill = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color BorderColor
    {
        get => _border;
        set
        {
            _border = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ItemHoverColor
    {
        get => _itemHover;
        set
        {
            _itemHover = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ArrowColor
    {
        get => _arrow;
        set
        {
            _arrow = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TextColor
    {
        get => _text;
        set
        {
            _text = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeFillColor() => !_fill.IsEmpty;
    private bool ShouldSerializeBorderColor() => !_border.IsEmpty;
    private bool ShouldSerializeItemHoverColor() => !_itemHover.IsEmpty;
    private bool ShouldSerializeArrowColor() => !_arrow.IsEmpty;
    private bool ShouldSerializeTextColor() => !_text.IsEmpty;
    private void ResetFillColor() => FillColor = Color.Empty;
    private void ResetBorderColor() => BorderColor = Color.Empty;
    private void ResetItemHoverColor() => ItemHoverColor = Color.Empty;
    private void ResetArrowColor() => ArrowColor = Color.Empty;
    private void ResetTextColor() => TextColor = Color.Empty;

    private static XTheme T => ThemeManager.Current;

    private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

    protected override bool ShowFocusCues => false;

    public override Color BackColor
    {
        get => _fill.Or(T.InputBack);
        set => FillColor = value;
    }

    public override Color ForeColor
    {
        get => _text.Or(T.Text);
        set => TextColor = value;
    }

    private bool ShouldSerializeBackColor() => false;
    private bool ShouldSerializeForeColor() => false;

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
    }

    protected override void OnDropDownClosed(EventArgs e)
    {
        base.OnDropDownClosed(e);
        Invalidate();
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        base.OnSelectedIndexChanged(e);
        Invalidate();
        ClearEditSelectionLater();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        ClearEditSelectionLater();
    }

    /// <summary>
    /// Windows selects an editable combo's text whenever an item is chosen; don't show that highlight while the box isn't focused.
    /// </summary>
    private void ClearEditSelectionLater()
    {
        if (DropDownStyle != ComboBoxStyle.DropDown || !IsHandleCreated || Focused)
        {
            return;
        }

        BeginInvoke(() =>
        {
            if (!IsDisposed && !Focused && DropDownStyle == ComboBoxStyle.DropDown)
            {
                SelectionLength = 0;
            }
        });
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.SetWindowTheme(Handle, T.IsDark ? "DarkMode_CFD" : "CFD", null);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var t = T;
        using (var pb = new SolidBrush(Parent?.BackColor ?? t.Window))
        {
            g.FillRectangle(pb, ClientRectangle);
        }

        g.HighQuality();
        var r = new RectangleF(0, 0, Width, Height);
        float radius = _radius * DeviceDpi / 96f;
        var fill = !Enabled ? t.SurfaceAlt : _hover ? ColorUtil.Blend(BackColor, t.SurfaceHover, 0.6f) : BackColor;
        Painter.FillShape(g, fill, r, radius, _cornerShape);
        var border = _border.Or(Focused || IsListOpen ? t.BorderFocused : _hover ? t.BorderHover : t.InputBorder);
        Painter.DrawShape(g, border, DeviceDpi / 96f, r, radius, _cornerShape);
        var arrowR = new RectangleF(Width - S(28), 0, S(24), Height);
        Painter.Chevron(
            g,
            Enabled ? _arrow.Or(t.TextMuted) : t.TextDisabled,
            arrowR,
            S(8),
            IsListOpen ? ArrowDirection.Up : ArrowDirection.Down,
            S(1) * 1.3f);
        if (SelectedIndex >= 0)
        {
            TextRenderer.DrawText(g, GetItemText(SelectedItem), Font, Rectangle.FromLTRB(S(10), 0, Width - S(30), Height),
                Enabled ? ForeColor : t.TextDisabled, TextFormatFlags.VerticalCenter
                    | TextFormatFlags.Left
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.SingleLine);
        }
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        var t = T;
        bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
        using (var b = new SolidBrush(sel ? _itemHover.Or(t.MenuHover) : t.MenuBack))
        {
            e.Graphics.FillRectangle(b, e.Bounds);
        }

        if (sel)
        {
            using var ab = new SolidBrush(t.Accent);
            e.Graphics.FillRectangle(ab, e.Bounds.Left, e.Bounds.Top + S(4), S(3), e.Bounds.Height - S(8));
        }

        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, Rectangle.FromLTRB(
            e.Bounds.Left + S(10),
            e.Bounds.Top,
            e.Bounds.Right - S(4),
            e.Bounds.Bottom),
            t.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
    }

    private void OnTheme(object? s, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        if (IsHandleCreated)
        {
            NativeMethods.SetWindowTheme(Handle, T.IsDark ? "DarkMode_CFD" : "CFD", null);
        }

        Invalidate();
    }

    #region Themed drop-down list

    private ToolStripDropDown? _listHost;

    private ComboList? _list;

    /// <summary>
    /// Whether the (themed) drop-down list is open.
    /// </summary>
    [Browsable(false)]
    public bool IsListOpen => _listHost != null || DroppedDown;

    /// <summary>
    /// The open list (for tests and custom keyboard handling), or null.
    /// </summary>
    internal Control? OpenList => _list;

    /// <summary>
    /// Opens the themed drop-down list (the native one, with its gray scroll bar, is never shown).
    /// </summary>
    public void ShowList()
    {
        if (_listHost != null || Items.Count == 0 || !Enabled)
        {
            return;
        }

        OnDropDown(EventArgs.Empty);
        var list = _list = new ComboList(this);
        var host = new Editors.XEditBase.PopupHost(list);
        _listHost = host;
        host.Closed += (_, _) =>
        {
            if (_listHost == host)
            {
                _listHost = null;
                _list = null;
            }

            BeginInvoke(host.Dispose);
            OnDropDownClosed(EventArgs.Empty);
            Invalidate();
        };
        host.Show(this, new Point(0, Height));
        list.Focus();
        Invalidate();
    }

    public void CloseList() => _listHost?.Close();

    private IntPtr _editBrush;
    private Color _editBrushColor;

    protected override void WndProc(ref Message m)
    {
        const int WM_LBUTTONDOWN = 0x0201;
        const int WM_LBUTTONDBLCLK = 0x0203;
        const int WM_CTLCOLOREDIT = 0x0133;
        const int WM_DESTROY = 0x0002;
        if (m.Msg == WM_CTLCOLOREDIT)
        {
            // DropDown style: the native edit box asks us for its colors; give it the theme's instead of the system's
            var back = Enabled ? BackColor : T.SurfaceAlt;
            if (_editBrush == IntPtr.Zero || _editBrushColor != back)
            {
                if (_editBrush != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(_editBrush);
                }

                _editBrush = NativeMethods.CreateSolidBrush(NativeMethods.ColorRef(back));
                _editBrushColor = back;
            }

            NativeMethods.SetBkColor(m.WParam, NativeMethods.ColorRef(back));
            NativeMethods.SetTextColor(m.WParam, NativeMethods.ColorRef(Enabled ? ForeColor : T.TextDisabled));
            m.Result = _editBrush;
            return;
        }

        if (m.Msg == WM_DESTROY && _editBrush != IntPtr.Zero)
        {
            NativeMethods.DeleteObject(_editBrush);
            _editBrush = IntPtr.Zero;
        }

        if ((m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK) && !DesignMode)
        {
            Focus();
            if (_listHost != null)
            {
                CloseList();
            }
            else
            {
                ShowList();
            }

            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F4 || e.Alt && e.KeyCode is Keys.Down or Keys.Up)
        {
            e.Handled = e.SuppressKeyPress = true;
            ShowList();
            return;
        }

        base.OnKeyDown(e);
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemeManager.ThemeChanged -= OnTheme;
        }

        base.Dispose(disposing);
    }
}
