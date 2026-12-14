using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Native;
using XUI.Theming;
using static XUI.Native.NativeMethods;

namespace XUI.Forms;

/// <summary>
/// A form with a fully custom, themeable title bar and border.
/// <list type="bullet">
/// <item>Native behaviour kept: Aero Snap, Win11 Snap Layouts on the maximize button, min/max animations, system menu.</item>
/// <item><see cref="DropShadow"/> can be turned off (the form then paints its own border and resize grips).</item>
/// <item>Everything about the title bar is in <see cref="TitleBar"/>; the border in <see cref="Border"/>.</item>
/// <item>Title bar buttons via <see cref="XTitleBarItem"/> on any XForm.</item>
/// </list>
/// </summary>
[ToolboxItem(false)]
[DesignerCategory("Form")]
public partial class XForm : Form
{
    private readonly TitleBarOptions _titleBar;
    private readonly FormBorderOptions _border;
    private readonly bool _designTime;
    private bool _dropShadow = true;
    private FormCornerStyle _corner = FormCornerStyle.Default;
    private int _cornerCutSize = 16;
    private bool _customBack;
    private bool _customFore;
    private bool _active = true;
    private FormWindowState _lastState;

    private Rectangle _titleRect;
    private Rectangle _iconRect;
    private Rectangle _textRect;
    private Rectangle _minRect;
    private Rectangle _maxRect;
    private Rectangle _closeRect;
    private CaptionButton _hoverCaption;
    private CaptionButton _pressedCaption;
    private bool _ncTracking;

    private readonly List<XTitleBarItem> _items = [];
    private readonly List<TitleBarButtonInfo> _buttons = [];
    private int _leftItemsEnd;

    // ---- design-time support (title bar items are selected and added on the form itself) ----
    internal event Action? TitleBarLaidOut;

    internal IReadOnlyList<TitleBarButtonInfo> TitleButtons => _buttons;
    internal Rectangle TitleRect => _titleRect;

    /// <summary>
    /// X just after the last left-aligned item (where the designer's "+" goes).
    /// </summary>
    internal int LeftItemsEnd => _leftItemsEnd;

    internal Color TitleForeColorForItems => TitleForeColor;

    /// <summary>
    /// Design time: the Windows Forms root designer pushes SystemColors.Control into the form while its BackColor is
    /// unset (so nothing is written to code). Put the theme's window color back so the designer shows the real look.
    /// </summary>
    internal void ApplyDesignerDefaultBack()
    {
        _customBack = false;
        base.BackColor = ThemeManager.Current.Window;
        base.ForeColor = ThemeManager.Current.Text;
        Invalidate(true);
    }

    private Design.XFormDesignSupport? _designSupport;

    public override ISite? Site
    {
        get => base.Site;
        set
        {
            base.Site = value;
            _designSupport?.Dispose();
            _designSupport = value is { DesignMode: true } ? new Design.XFormDesignSupport(this, value) : null;
        }
    }

    private string _themeName = "";

    /// <summary>
    /// The theme applied when this form is created, so the designer shows the form (and everything on it) the way it will
    /// look at run time. Empty keeps the application's current theme.
    /// </summary>
    [Category("Appearance"), DefaultValue(""), TypeConverter(typeof(ThemeNameConverter))]
    [Description("Theme applied when this form is created, and shown in the designer. Empty keeps the application's current theme.")]
    public string ThemeName
    {
        get => _themeName;
        set
        {
            _themeName = value ?? "";
            if (_themeName.Length > 0 && ThemeManager.Find(_themeName) is { } theme)
            {
                ThemeManager.Current = theme;
            }
        }
    }

    private TitleBarButtonInfo? _hoverButton;
    private TitleBarButtonInfo? _pressedButton;
    private XToolTip? _tip;
    private Bitmap? _iconCache;

    private readonly Dictionary<Control, EdgeHook> _hooks = [];

    public XForm()
    {
        _designTime = LicenseManager.UsageMode == LicenseUsageMode.Designtime;
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.UserPaint,
            true);
        _titleBar = new TitleBarOptions(this);
        _border = new FormBorderOptions(this);
        base.BackColor = ThemeManager.Current.Window;
        base.ForeColor = ThemeManager.Current.Text;
        ThemeManager.ThemeChanged += OnGlobalThemeChanged;
    }

    #region Public properties

    [Category("Window Style"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Description("Everything about the title bar: height, colors, font, icon, caption alignment, buttons.")]
    public TitleBarOptions TitleBar => _titleBar;

    [Category("Window Style"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Description("Border width, colors and resize grip size.")]
    public FormBorderOptions Border => _border;

    [Category("Window Style"), DefaultValue(true)]
    [Description("Replaces the gray native scroll bars of standard controls inside the form (multiline text boxes, auto-scrolling panels, list boxes…) with themed ones.")]
    public bool ThemeScrollBars
    {
        get => _themeScrollBars;
        set
        {
            _themeScrollBars = value;
            if (value && IsHandleCreated && !_designTime)
            {
                ThemedScrollBars.Apply(this);
            }
        }
    }

    private bool _themeScrollBars = true;

    [Category("Window Style"), DefaultValue(true)]
    [Description("Shows the Windows drop shadow. Always true: the no-shadow path removes the native frame and produced border/edge artifacts across Windows versions, so it is retired — flat windows use Border.Width = 0 instead.")]
    public bool DropShadow
    {
        get => _dropShadow;
        set
        {
            // Always true (see description): assigning false is coerced to true so
            // no form can fall back into the buggy frameless path.
            value = true;
            if (_dropShadow == value)
            {
                return;
            }

            _dropShadow = value;
            if (ChromeActive)
            {
                ApplyDwm();
                FrameChanged(Handle);
            }

            OnChromeOptionsChanged(true);
        }
    }

    [Category("Window Style"), DefaultValue(FormCornerStyle.Default)]
    [Description("Window corner shape. Round/RoundSmall/Square use the Windows 11 DWM preference; Cut styles clip the window with a shaped region.")]
    public FormCornerStyle CornerStyle
    {
        get => _corner;
        set
        {
            _corner = value;
            ApplyDwm();
            ApplyCornerRegion();
        }
    }

    [Category("Window Style"), DefaultValue(16)]
    [Description("Size in logical pixels of the diagonal cut when CornerStyle is a Cut style.")]
    public int CornerCutSize
    {
        get => _cornerCutSize;
        set
        {
            _cornerCutSize = Math.Clamp(value, 0, 128);
            ApplyCornerRegion();
        }
    }

    /// <summary>
    /// Corner shape corresponding to <see cref="CornerStyle"/>, for derived forms painting with the shape helpers.
    /// </summary>
    protected CornerShape CornerShape => _corner switch
    {
        FormCornerStyle.Square => CornerShape.Rectangle,
        FormCornerStyle.Cut => CornerShape.Cut,
        FormCornerStyle.CutTopLeftBottomRight => CornerShape.CutTopLeftBottomRight,
        FormCornerStyle.CutTopRightBottomLeft => CornerShape.CutTopRightBottomLeft,
        _ => CornerShape.Rounded,
    };

    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            _customBack = !value.IsEmpty;
            base.BackColor = value.IsEmpty ? ThemeManager.Current.Window : value;
        }
    }

    private bool ShouldSerializeBackColor() => _customBack;
    public override void ResetBackColor() => BackColor = Color.Empty;

    public override Color ForeColor
    {
        get => base.ForeColor;
        set
        {
            _customFore = !value.IsEmpty;
            base.ForeColor = value.IsEmpty ? ThemeManager.Current.Text : value;
        }
    }

    private bool ShouldSerializeForeColor() => _customFore;
    public override void ResetForeColor() => ForeColor = Color.Empty;

    /// <summary>
    /// The title bar items attached to this form.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<XTitleBarItem> TitleBarItems => _items;

    [Browsable(false)]
    public bool IsActiveWindow => _active;

    #endregion

    #region Extension points for derived forms

    protected virtual int DefaultTitleBarHeight => 32;

    internal int DefaultTitleBarHeightInternal => DefaultTitleBarHeight;

    protected static XTheme Theme => ThemeManager.Current;

    /// <summary>
    /// The title bar rectangle in client coordinates.
    /// </summary>
    protected Rectangle TitleBarBounds => _titleRect;

    /// <summary>
    /// Lets a derived form claim space at the start of the title bar, right after the icon and before any title bar items
    /// (e.g. a menu bar). Returns the X where the title bar items should start.
    /// </summary>
    protected virtual int LayoutTitleBarLeadingContent(Rectangle available) => available.Left;

    /// <summary>
    /// Lets a derived form claim part of the free title bar space (e.g. tabs). Returns the space left for the caption.
    /// </summary>
    protected virtual Rectangle LayoutTitleBarContent(Rectangle available) => available;

    /// <summary>
    /// Paints derived-form content in the title bar (called after background, before caption text).
    /// </summary>
    protected virtual void PaintTitleBarContent(Graphics g)
    {
    }

    /// <summary>
    /// Return true where the derived form handles the mouse itself (not a drag area).
    /// </summary>
    protected virtual bool IsTitleBarInteractive(Point client) => false;

    /// <summary>
    /// Adds extra title bar buttons (e.g. a ribbon's Quick Access Toolbar).
    /// </summary>
    protected virtual void CollectTitleBarButtons(List<TitleBarButtonInfo> buttons)
    {
    }

    protected int S(int logical) => (int)Math.Round(logical * DeviceDpi / 96f);
    protected float S(float logical) => logical * DeviceDpi / 96f;

    protected Color TitleForeColor => _active
        ? _titleBar.ForeColor.Or(Theme.TitleBarText)
        : _titleBar.InactiveForeColor.Or(Theme.TitleBarTextInactive);

    /// <summary>
    /// Second gradient color of the title bar (empty = solid).
    /// </summary>
    protected virtual Color TitleBackColorEnd => _active ? _titleBar.BackColorEnd.Or(Theme.TitleBarBackEnd) : Color.Empty;

    protected virtual Color TitleBackColor => _active
        ? _titleBar.BackColor.Or(Theme.TitleBarBack)
        : _titleBar.InactiveBackColor.Or(Theme.TitleBarBackInactive);

    #endregion

    #region Chrome state

    private bool HasChrome => FormBorderStyle != FormBorderStyle.None;

    private bool ChromeActive => !_designTime && HasChrome && IsHandleCreated;
    private bool IsMaximized => WindowState == FormWindowState.Maximized;
    private bool Sizable => FormBorderStyle is FormBorderStyle.Sizable or FormBorderStyle.SizableToolWindow;

    /// <summary>
    /// Border thickness inset from the client area. Always applied when a border
    /// exists (not only in no-shadow mode): otherwise docked children (status
    /// strip, side panels) paint right over the bottom/right border lines and
    /// the frame looks broken — an "illusion" of a missing border. Insetting
    /// the client by the border width keeps the themed line visible all around.
    /// </summary>
    private int PaintedBorder => HasChrome && !_designTime && !IsMaximized && _border.Width > 0 ? 1 : 0;

    private int TitleHeightPx => HasChrome && _titleBar.Visible ? S(_titleBar.Height) : 0;

    public override Rectangle DisplayRectangle
    {
        get
        {
            var r = base.DisplayRectangle;
            if (!HasChrome)
            {
                return r;
            }

            int b = PaintedBorder;
            return Rectangle.FromLTRB(
                r.Left + b,
                r.Top + b + TitleHeightPx,
                Math.Max(r.Left + b, r.Right - b),
                Math.Max(r.Top + b + TitleHeightPx, r.Bottom - b));
        }
    }

    /// <summary>
    /// For dialogs laid out with absolute positions: adds a panel that fills the area below the custom title bar
    /// (inside any painted border) and sizes the form so that area is <paramref name="contentSize"/>. Put the
    /// dialog's controls in the returned panel; their (0, 0) is the top-left of the usable area.
    /// </summary>
    public Panel CreateDialogContent(Size contentSize)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };
        Controls.Add(panel);
        SetDialogContentSize(contentSize);
        return panel;
    }

    /// <summary>
    /// Resizes the form so the area below the title bar (and inside the border) is <paramref name="contentSize"/>.
    /// </summary>
    public void SetDialogContentSize(Size contentSize)
    {
        int b = PaintedBorder;
        ClientSize = new Size(contentSize.Width + 2 * b, contentSize.Height + TitleHeightPx + 2 * b);
    }

    internal void OnChromeOptionsChanged(bool layout)
    {
        if (layout)
        {
            LayoutTitleBar();
            PerformLayout();
        }

        ApplyDwmBorderColor();
        Invalidate();
    }

    internal void OnTitleBarItemsChanged()
    {
        LayoutTitleBar();
        Invalidate(_titleRect);
    }

    internal void AddTitleBarItem(XTitleBarItem item)
    {
        if (!_items.Contains(item))
        {
            _items.Add(item);
        }

        OnTitleBarItemsChanged();
    }

    internal void RemoveTitleBarItem(XTitleBarItem item)
    {
        _items.Remove(item);
        OnTitleBarItemsChanged();
    }

    /// <summary>
    /// Call from derived forms when their title bar content changes size.
    /// </summary>
    protected void RefreshTitleBar()
    {
        LayoutTitleBar();
        Invalidate(_titleRect);
    }

    #endregion

    #region DWM / handle

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_designTime)
        {
            return;
        }

        ApplyDwm();
        ApplyCornerRegion();
        if (HasChrome)
        {
            FrameChanged(Handle);
        }

        foreach (Control c in Controls)
        {
            HookTree(c);
        }

        if (_themeScrollBars)
        {
            ThemedScrollBars.Apply(this);
        }
    }

    private void ApplyDwm()
    {
        if (!IsHandleCreated || _designTime)
        {
            return;
        }

        SetDwmInt(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, Theme.IsDark ? 1 : 0);
        if (!HasChrome)
        {
            return;
        }

        SetDwmInt(Handle, DWMWA_NCRENDERING_POLICY, _dropShadow ? DWMNCRP_ENABLED : DWMNCRP_DISABLED);
        // Frameless client (WM_NCCALCSIZE returns the full window rect). Margins stay
        // 0: extending the glass into the client (-1) makes unpainted areas see-through
        // (the "ghost window over light backgrounds" bug) — DWM draws the shadow and
        // border around the window rect regardless, no extension needed for either.
        try
        {
            DwmExtendFrameIntoClientArea(Handle, new MARGINS(0));
        }
        catch (DllNotFoundException)
        {
        }

        if (IsWindows11)
        {
            int pref = _corner switch
            {
                FormCornerStyle.Square => 1,
                FormCornerStyle.Round => 2,
                FormCornerStyle.RoundSmall => 3,
                FormCornerStyle.Cut or FormCornerStyle.CutTopLeftBottomRight or FormCornerStyle.CutTopRightBottomLeft => 1,
                _ => 0
            };
            SetDwmInt(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, pref);
        }

        ApplyDwmBorderColor();
    }

    /// <summary>
    /// Applies a shaped window region for the Cut corner styles (all corners cut, or only the
    /// top-left/bottom-right / top-right/bottom-left pair). No-op for the DWM-driven styles.
    /// </summary>
    private void ApplyCornerRegion()
    {
        if (_designTime || !IsHandleCreated)
        {
            return;
        }

        bool cut = _corner is FormCornerStyle.Cut or FormCornerStyle.CutTopLeftBottomRight or FormCornerStyle.CutTopRightBottomLeft;
        if (!cut || WindowState != FormWindowState.Normal || Width <= 0 || Height <= 0)
        {
            if (Region != null)
            {
                Region = null;
            }

            return;
        }

        var shape = _corner switch
        {
            FormCornerStyle.CutTopLeftBottomRight => CornerShape.CutTopLeftBottomRight,
            FormCornerStyle.CutTopRightBottomLeft => CornerShape.CutTopRightBottomLeft,
            _ => CornerShape.Cut,
        };
        // Built from whole-pixel rows (not from a GraphicsPath) so the window region and the painted border
        // agree pixel for pixel on every edge: GDI's region rasterization drops the last pixel of the lower
        // diagonals, which used to clip the bottom cut borders away.
        Region = CreateCutRegion(Width, Height, CutPixels(Width, Height), shape);
    }

    /// <summary>
    /// Size in device pixels of the diagonal cut for a window of the given size.
    /// </summary>
    private int CutPixels(int width, int height)
    {
        return Math.Max(0, Math.Min(S(_cornerCutSize), Math.Min(width, height) / 2));
    }

    /// <summary>
    /// First and last pixel column of row <paramref name="y"/> inside a cut-corner shape.
    /// </summary>
    private static (int Left, int Right) CutRowSpan(int y, int width, int height, int cut, CornerShape shape)
    {
        bool tl = shape is CornerShape.Cut or CornerShape.CutTopLeftBottomRight;
        bool tr = shape is CornerShape.Cut or CornerShape.CutTopRightBottomLeft;
        bool br = shape is CornerShape.Cut or CornerShape.CutTopLeftBottomRight;
        bool bl = shape is CornerShape.Cut or CornerShape.CutTopRightBottomLeft;
        int fromTop = y;
        int fromBottom = height - 1 - y;
        int left = 0;
        int right = width - 1;
        if (tl && fromTop < cut)
        {
            left = Math.Max(left, cut - fromTop);
        }

        if (bl && fromBottom < cut)
        {
            left = Math.Max(left, cut - fromBottom);
        }

        if (tr && fromTop < cut)
        {
            right = Math.Min(right, width - 1 - (cut - fromTop));
        }

        if (br && fromBottom < cut)
        {
            right = Math.Min(right, width - 1 - (cut - fromBottom));
        }

        return (left, right);
    }

    /// <summary>
    /// The window region for a cut-corner shape, one rectangle per row inside the cuts.
    /// </summary>
    private static Region CreateCutRegion(int width, int height, int cut, CornerShape shape)
    {
        var region = new Region(new Rectangle(0, cut, width, Math.Max(0, height - 2 * cut)));
        for (int y = 0; y < height; y++)
        {
            if (y >= cut && y < height - cut)
            {
                continue;
            }

            var (left, right) = CutRowSpan(y, width, height, cut, shape);
            if (right >= left)
            {
                region.Union(new Rectangle(left, y, right - left + 1, 1));
            }
        }

        return region;
    }

    /// <summary>
    /// Paints the 1-pixel border of a cut-corner window on exactly the outermost pixels of its region.
    /// </summary>
    private void PaintCutBorder(Graphics g, Color color, CornerShape shape)
    {
        int width = ClientSize.Width;
        int height = ClientSize.Height;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        int cut = CutPixels(width, height);
        var oldSmoothing = g.SmoothingMode;
        var oldOffset = g.PixelOffsetMode;
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.None;
        using (var brush = new SolidBrush(color))
        {
            for (int y = 0; y < height; y++)
            {
                var (left, right) = CutRowSpan(y, width, height, cut, shape);
                if (right < left)
                {
                    continue;
                }

                if (y == 0 || y == height - 1)
                {
                    g.FillRectangle(brush, left, y, right - left + 1, 1);
                    continue;
                }

                // Where a diagonal moves more than one pixel per row (never for 45° cuts, but kept exact for
                // any size) the gap to the previous row is filled so the line stays connected.
                var (previousLeft, previousRight) = CutRowSpan(y - 1, width, height, cut, shape);
                int leftFrom = Math.Min(left, previousLeft + 1);
                int rightTo = Math.Max(right, previousRight - 1);
                g.FillRectangle(brush, Math.Min(left, leftFrom), y, Math.Max(1, Math.Abs(left - leftFrom) + 1), 1);
                g.FillRectangle(brush, Math.Min(right, rightTo), y, Math.Max(1, Math.Abs(rightTo - right) + 1), 1);
            }
        }

        g.SmoothingMode = oldSmoothing;
        g.PixelOffsetMode = oldOffset;
    }

    private Color CurrentBorderColor => _active
        ? _border.Color.Or(Theme.FormBorder)
        : _border.InactiveColor.Or(Theme.FormBorderInactive);

    private void ApplyDwmBorderColor()
    {
        if (!ChromeActive || !IsWindows11)
        {
            return;
        }

        int value = !_dropShadow || _border.Width == 0 ? DWMWA_COLOR_NONE : ToColorRef(CurrentBorderColor);
        SetDwmInt(Handle, DWMWA_BORDER_COLOR, value);
    }

    private void OnGlobalThemeChanged(object? sender, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => OnGlobalThemeChanged(sender, e));
            return;
        }

        if (!_customBack)
        {
            base.BackColor = Theme.Window;
        }

        if (!_customFore)
        {
            base.ForeColor = Theme.Text;
        }

        ApplyDwm();
        OnThemeChanged();
        Invalidate(true);
    }

    /// <summary>
    /// Called after the application theme changes.
    /// </summary>
    protected virtual void OnThemeChanged()
    {
    }

    protected override Size SizeFromClientSize(Size clientSize)
    {
        if (_designTime || !HasChrome)
        {
            return base.SizeFromClientSize(clientSize);
        }

        // Frameless in both modes now: the client area is the whole window
        // (WM_NCCALCSIZE returns the full rect), so window size == client size.
        return clientSize;
    }

    /// <summary>
    /// WinForms turns a ClientSize into a window size with the native frame (caption included) and never asks
    /// <see cref="SizeFromClientSize"/>, so every XForm came out one caption too tall, designer-built ones too
    /// (a ClientSize set before the handle exists is re-applied through here while the form is shown). Let Form do its
    /// bookkeeping, then size the window for the chrome frame.
    /// </summary>
    protected override void SetClientSizeCore(int x, int y)
    {
        base.SetClientSizeCore(x, y);
        if (_designTime || !HasChrome || !IsHandleCreated || WindowState != FormWindowState.Normal)
        {
            return;
        }

        var want = SizeFromClientSize(new Size(x, y));
        if (Size != want)
        {
            Size = want;
        }
    }

    /// <summary>
    /// Auto-scaling (AutoScaleMode Font / Dpi) scales a form's client area by stripping the native frame from the
    /// window size, scaling the rest and adding the frame back; with the native caption in that frame, XForms lost
    /// a caption's worth of scaling. Redo the client part with the chrome frame (side and bottom borders only).
    /// </summary>
    protected override Rectangle GetScaledBounds(Rectangle bounds, SizeF factor, BoundsSpecified specified)
    {
        var r = base.GetScaledBounds(bounds, factor, specified);
        if (_designTime || !HasChrome)
        {
            return r;
        }

        var frame = SizeFromClientSize(Size.Empty);
        if ((specified & BoundsSpecified.Width) != 0 && !GetStyle(ControlStyles.FixedWidth))
        {
            r.Width = (int)Math.Round((bounds.Width - frame.Width) * factor.Width) + frame.Width;
        }

        if ((specified & BoundsSpecified.Height) != 0 && !GetStyle(ControlStyles.FixedHeight))
        {
            r.Height = (int)Math.Round((bounds.Height - frame.Height) * factor.Height) + frame.Height;
        }

        return r;
    }

    #endregion

    #region WndProc

    protected override unsafe void WndProc(ref Message m)
    {
        if (!ChromeActive)
        {
            base.WndProc(ref m);
            return;
        }

        switch (m.Msg)
        {
            // Border drawn AFTER the whole tree (base.WndProc paints form + children):
            // docked children at the edges (status strip, side panels) otherwise paint
            // straight over the bottom/right border lines and the frame looks broken.
            case WM_PAINT:
                base.WndProc(ref m);
                if (!_designTime && _border.Width > 0)
                {
                    // Overlay after the children with a FRESH HDC: the paint HDC in
                    // m.WParam is already released by the framework's own WM_PAINT
                    // handling, so drawing into it silently goes nowhere.
                    using var g = CreateGraphics();
                    PaintBorder(g);
                }

                return;

            // uxtheme's caption / frame painting draws the native caption buttons over our title bar (seen at load,
            // gone after a move): nothing of the native caption is wanted, so these are swallowed
            case WM_NCUAHDRAWCAPTION or WM_NCUAHDRAWFRAME:
                m.Result = IntPtr.Zero;
                return;

            // the system menu, everywhere Windows would show it, is our themed menu
            case WM_NCRBUTTONUP when (int)m.WParam is HTCAPTION or HTMINBUTTON or HTMAXBUTTON or HTCLOSE:
                ShowSystemMenu(new Point(LoWord(m.LParam), HiWord(m.LParam)));
                m.Result = IntPtr.Zero;
                return;
            case WM_CONTEXTMENU when m.LParam != new IntPtr(-1)
                && HitTest(PointToClient(new Point(LoWord(m.LParam), HiWord(m.LParam)))) is HTCAPTION:
                ShowSystemMenu(new Point(LoWord(m.LParam), HiWord(m.LParam)));
                m.Result = IntPtr.Zero;
                return;
            case WM_POPUPSYSTEMMENU:
                ShowSystemMenu(new Point(LoWord(m.LParam), HiWord(m.LParam)));
                m.Result = IntPtr.Zero;
                return;
            case WM_SYSCOMMAND when ((int)m.WParam & 0xFFF0) == SC_KEYMENU && (int)m.LParam == ' ':
                ShowSystemMenu(PointToScreen(new Point(
                    _iconRect.Left > 0 ? _iconRect.Left : S(4),
                    _titleBar.Visible ? _titleRect.Bottom : S(4))));
                m.Result = IntPtr.Zero;
                return;
            case WM_SYSCOMMAND when ((int)m.WParam & 0xFFF0) is SC_MAXIMIZE or SC_RESTORE or SC_MINIMIZE:
                // one composited pass so maximize / restore don't flash half-painted controls
                if (_flickerFree)
                {
                    SetComposited(true);
                    BeginInvoke(() =>
                    {
                        if (!_inSizeMove)
                        {
                            SetComposited(false);
                        }
                    });
                }

                break;
            case WM_ENTERSIZEMOVE:
                _inSizeMove = true;
                if (_flickerFree)
                {
                    SetComposited(true);
                }

                break;
            case WM_EXITSIZEMOVE:
                _inSizeMove = false;
                if (_flickerFree)
                {
                    SetComposited(false);
                }

                break;

            case WM_NCCALCSIZE when m.WParam != IntPtr.Zero:
                {
                    var rc = (RECT*)m.LParam;
                    RECT orig = *rc;
                    base.WndProc(ref m);
                    RECT def = *rc;
                    bool max = IsZoomed(Handle);
                    int frame = def.Left - orig.Left;
                    if (_dropShadow)
                    {
                        // Frameless: client = whole window. The glass extension (ApplyDwm)
                        // keeps DWM's shadow/border; resize grips are handled by HitTest.
                        // Keeping the native side/bottom frame here was the pale-halo bug:
                        // an unthemed native strip showing around the custom chrome.
                        *rc = orig;
                    }
                    else
                    {
                        *rc = orig;
                        if (max)
                        {
                            rc->Left += frame;
                            rc->Right -= orig.Right - def.Right;
                            rc->Top += frame;
                            rc->Bottom -= orig.Bottom - def.Bottom;
                        }
                    }

                    m.Result = IntPtr.Zero;
                    return;
                }

            case WM_NCHITTEST:
                {
                    if (_dropShadow)
                    {
                        base.WndProc(ref m);
                        int native = (int)m.Result;
                        if (native != HTCLIENT && native != HTCAPTION)
                        {
                            return;
                        }
                    }

                    var pt = PointToClient(new Point(LoWord(m.LParam), HiWord(m.LParam)));
                    m.Result = HitTest(pt);
                    return;
                }

            case WM_NCACTIVATE:
                {
                    _active = m.WParam != IntPtr.Zero;
                    m.LParam = new IntPtr(-1); // don't let DefWindowProc paint a caption
                    base.WndProc(ref m);
                    ApplyDwmBorderColor();
                    Invalidate();
                    return;
                }

            case WM_NCMOUSEMOVE:
                {
                    var btn = ToCaption((int)m.WParam);
                    SetHoverCaption(btn);
                    if (btn != CaptionButton.None)
                    {
                        TrackNcLeave();
                        m.Result = IntPtr.Zero;
                        return;
                    }

                    break;
                }

            case WM_NCMOUSELEAVE:
                _ncTracking = false;
                _pressedCaption = CaptionButton.None;
                SetHoverCaption(CaptionButton.None);
                break;

            case WM_NCLBUTTONDOWN:
                {
                    var btn = ToCaption((int)m.WParam);
                    if (btn != CaptionButton.None)
                    {
                        _pressedCaption = btn;
                        Invalidate(_titleRect);
                        m.Result = IntPtr.Zero;
                        return;
                    }

                    break;
                }

            case WM_NCLBUTTONDBLCLK:
                {
                    int code = (int)m.WParam;
                    if (ToCaption(code) != CaptionButton.None)
                    {
                        m.Result = IntPtr.Zero;
                        return;
                    }

                    if (code == HTCAPTION && !_titleBar.DoubleClickMaximize)
                    {
                        m.Result = IntPtr.Zero;
                        return;
                    }

                    break;
                }

            case WM_NCLBUTTONUP:
                {
                    var btn = ToCaption((int)m.WParam);
                    var pressed = _pressedCaption;
                    _pressedCaption = CaptionButton.None;
                    if (btn != CaptionButton.None)
                    {
                        Invalidate(_titleRect);
                        if (btn == pressed)
                        {
                            PerformCaption(btn);
                        }

                        m.Result = IntPtr.Zero;
                        return;
                    }

                    break;
                }
        }

        base.WndProc(ref m);
    }

    private static CaptionButton ToCaption(int ht) => ht switch
    {
        HTMINBUTTON => CaptionButton.Minimize,
        HTMAXBUTTON => CaptionButton.Maximize,
        HTCLOSE => CaptionButton.Close,
        _ => CaptionButton.None,
    };

    private void TrackNcLeave()
    {
        if (_ncTracking)
        {
            return;
        }

        var tme = new TRACKMOUSEEVENT
        {
            cbSize = System.Runtime.InteropServices.Marshal.SizeOf<TRACKMOUSEEVENT>(),
            dwFlags = TME_LEAVE | TME_NONCLIENT,
            hwndTrack = Handle,
        };
        _ncTracking = TrackMouseEvent(ref tme);
    }

    private void SetHoverCaption(CaptionButton b)
    {
        if (_hoverCaption == b)
        {
            return;
        }

        _hoverCaption = b;
        Invalidate(_titleRect);
    }

    private void PerformCaption(CaptionButton b)
    {
        int cmd = b switch
        {
            CaptionButton.Minimize => SC_MINIMIZE,
            CaptionButton.Maximize => IsMaximized ? SC_RESTORE : SC_MAXIMIZE,
            _ => SC_CLOSE,
        };
        PostMessage(Handle, WM_SYSCOMMAND, cmd, IntPtr.Zero);
    }

    private int HitTest(Point p)
    {
        int w = ClientSize.Width;
        int h = ClientSize.Height;
        if (Sizable && WindowState == FormWindowState.Normal)
        {
            int t = S(_border.ResizeThickness);
            bool top = p.Y < t;
            bool left = p.X < t;
            bool right = p.X >= w - t;
            bool bottom = p.Y >= h - t;
            if (top && left)
            {
                return HTTOPLEFT;
            }

            if (top && right)
            {
                return HTTOPRIGHT;
            }

            if (bottom && left)
            {
                return HTBOTTOMLEFT;
            }

            if (bottom && right)
            {
                return HTBOTTOMRIGHT;
            }

            if (top)
            {
                return HTTOP;
            }

            if (left)
            {
                return HTLEFT;
            }

            if (right)
            {
                return HTRIGHT;
            }

            if (bottom)
            {
                return HTBOTTOM;
            }
        }

        if (_titleBar.Visible && _titleRect.Contains(p))
        {
            if (_closeRect.Contains(p))
            {
                return HTCLOSE;
            }

            if (_maxRect.Contains(p))
            {
                return HTMAXBUTTON;
            }

            if (_minRect.Contains(p))
            {
                return HTMINBUTTON;
            }

            if (_iconRect.Contains(p))
            {
                return HTCLIENT;
            }

            if (HitButton(p) != null)
            {
                return HTCLIENT;
            }

            if (IsTitleBarInteractive(p))
            {
                return HTCLIENT;
            }

            return HTCAPTION;
        }

        return HTCLIENT;
    }

    internal bool IsInResizeEdge(Point screen)
    {
        if (!Sizable || WindowState != FormWindowState.Normal)
        {
            return false;
        }

        var p = PointToClient(screen);
        int t = S(_border.ResizeThickness);
        return p.X < t || p.Y < t || p.X >= ClientSize.Width - t || p.Y >= ClientSize.Height - t;
    }

    #endregion

    #region Layout

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_lastState != WindowState)
        {
            _lastState = WindowState;
            PerformLayout();
        }

        LayoutTitleBar();
        ApplyCornerRegion();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        _iconCache?.Dispose();
        _iconCache = null;
        LayoutTitleBar();
        PerformLayout();
        ApplyCornerRegion();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        RefreshTitleBar();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        RefreshTitleBar();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        _active = true;
        Invalidate();
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (_designTime)
        {
            return;
        }

        _active = false;
        Invalidate();
    }

    protected override void OnStyleChanged(EventArgs e)
    {
        base.OnStyleChanged(e);
        RefreshTitleBar();
        Invalidate();
    }

    private void LayoutTitleBar()
    {
        if (!HasChrome)
        {
            _titleRect = _iconRect = _textRect = _minRect = _maxRect = _closeRect = Rectangle.Empty;
            return;
        }

        int b = PaintedBorder;
        int th = TitleHeightPx;
        _titleRect = new Rectangle(b, b, Math.Max(0, ClientSize.Width - b * 2), th);
        _minRect = _maxRect = _closeRect = _iconRect = _textRect = Rectangle.Empty;
        if (th == 0)
        {
            return;
        }

        int top = _titleRect.Top;
        int left = _titleRect.Left;
        int right = _titleRect.Right;
        int bw = S(_titleBar.ButtonWidth);

        if (ControlBox)
        {
            _closeRect = new Rectangle(right - bw, top, bw, th);
            right -= bw;
            if (MaximizeBox)
            {
                _maxRect = new Rectangle(right - bw, top, bw, th);
                right -= bw;
            }

            if (MinimizeBox)
            {
                _minRect = new Rectangle(right - bw, top, bw, th);
                right -= bw;
            }
        }

        int pad = S(_titleBar.TextPadding);
        left += pad;
        if (ShowIcon && _titleBar.ShowIcon && Icon != null)
        {
            int s = S(_titleBar.IconSize);
            _iconRect = new Rectangle(left, top + (th - s) / 2, s, s);
            left += s + S(8);
        }

        left = Math.Max(left, LayoutTitleBarLeadingContent(new Rectangle(left, top, Math.Max(0, right - left), th)));

        // Title bar buttons
        _buttons.Clear();
        foreach (var item in _items.OrderBy(i => i.Order))
        {
            if (item.Visible)
            {
                _buttons.Add(item.CreateInfo(this));
            }
        }

        CollectTitleBarButtons(_buttons);

        int spacing = S(_titleBar.ItemSpacing);
        int ih = Math.Min(th - S(6), S(30));
        int iy = top + (th - ih) / 2;
        using (var g = CreateGraphics())
        {
            foreach (var bi in _buttons.Where(x => x.Alignment == TitleBarItemAlignment.Left))
            {
                int w = MeasureButton(g, bi, ih);
                bi.Bounds = new Rectangle(left, iy, w, ih);
                left += w + spacing;
            }

            _leftItemsEnd = left;
            int r = right - S(4);
            foreach (var bi in _buttons.Where(x => x.Alignment == TitleBarItemAlignment.Right))
            {
                int w = MeasureButton(g, bi, ih);
                bi.Bounds = new Rectangle(r - w, iy, w, ih);
                r -= w + spacing;
            }

            right = r;
        }

        TitleBarLaidOut?.Invoke();
        var available = Rectangle.FromLTRB(left, top, Math.Max(left, right), top + th);
        var textArea = LayoutTitleBarContent(available);
        _textRect = Rectangle.FromLTRB(
            textArea.Left + (textArea.Left == left ? 0 : pad),
            textArea.Top,
            Math.Max(textArea.Left, textArea.Right - pad),
            textArea.Bottom);
    }

    private int MeasureButton(Graphics g, TitleBarButtonInfo bi, int height)
    {
        if (bi.Style == TitleBarItemStyle.Separator)
        {
            return S(9);
        }

        if (bi.FixedWidth > 0)
        {
            return S(bi.FixedWidth);
        }

        int w = S(8) * 2;
        bool img = bi.Image != null && bi.Display != TitleBarItemDisplay.Text;
        bool txt = !string.IsNullOrEmpty(bi.Text) && (bi.Display != TitleBarItemDisplay.Image || bi.Image == null);
        if (img)
        {
            w += S(16);
        }

        if (img && txt)
        {
            w += S(6);
        }

        if (txt)
        {
            w += TextRenderer.MeasureText(g, bi.Text, _titleBar.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        }

        if (bi.Style == TitleBarItemStyle.DropDown)
        {
            w += S(12);
        }

        return Math.Max(w, height);
    }

    private TitleBarButtonInfo? HitButton(Point p)
    {
        foreach (var b in _buttons)
        {
            if (b.Style != TitleBarItemStyle.Separator && b.Bounds.Contains(p))
            {
                return b;
            }
        }

        return null;
    }

    #endregion

    #region Mouse (title bar items & icon)

    private XToolTip Tip => _tip ??= new XToolTip();

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SetHoverCaption(CaptionButton.None);
        var hit = HitButton(e.Location);
        if (hit != _hoverButton)
        {
            _hoverButton = hit;
            Invalidate(_titleRect);
            if (hit?.ToolTip is { } tt)
            {
                Tip.ShowAt(tt, this, new Point(hit.Bounds.Left, hit.Bounds.Bottom + S(4)));
            }
            else
            {
                _tip?.Hide(this);
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverButton != null || _pressedButton != null)
        {
            _hoverButton = _pressedButton = null;
            _tip?.Hide(this);
            Invalidate(_titleRect);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_iconRect.Contains(e.Location) && e.Clicks == 1)
        {
            ShowSystemMenu(PointToScreen(new Point(_iconRect.Left, _titleRect.Bottom)));
            return;
        }

        _pressedButton = HitButton(e.Location);
        if (_pressedButton is { Enabled: false })
        {
            _pressedButton = null;
        }

        if (_pressedButton != null)
        {
            Invalidate(_titleRect);
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left && _iconRect.Contains(e.Location))
        {
            Close();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var pressed = _pressedButton;
        _pressedButton = null;
        if (pressed == null)
        {
            return;
        }

        Invalidate(_titleRect);
        if (pressed.Bounds.Contains(e.Location) && pressed.Enabled)
        {
            _tip?.Hide(this);
            pressed.Click?.Invoke(pressed.Bounds);
            RefreshTitleBar();
        }
    }

    private bool _flickerFree = true;
    private bool _inSizeMove;
    private bool _composited;
    private Controls.XContextMenuStrip? _sysMenu;

    /// <summary>
    /// Raised before the themed system menu opens: add, remove or change its items.
    /// </summary>
    public event EventHandler<SystemMenuEventArgs>? SystemMenuOpening;

    /// <summary>
    /// Paint the whole window in one composited pass while it is being resized, moved, maximized or restored, so child
    /// controls don't flicker or show half-painted edges.
    /// </summary>
    [Category("Window Style"), DefaultValue(true), Description("Paint the window in one composited pass while resizing, maximizing or restoring (no flicker).")]
    public bool FlickerFreeResize
    {
        get => _flickerFree;
        set
        {
            _flickerFree = value;
            if (!value)
            {
                SetComposited(false);
            }
        }
    }

    private void SetComposited(bool on)
    {
        if (!IsHandleCreated || _designTime || _composited == on)
        {
            return;
        }

        _composited = on;
        long ex = (long)GetWindowLongPtr(Handle, GWL_EXSTYLE);
        ex = on ? ex | WS_EX_COMPOSITED : ex & ~(long)WS_EX_COMPOSITED;
        SetWindowLongPtr(Handle, GWL_EXSTYLE, new IntPtr(ex));
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // the first frame can be composed from the native caption before our WM_NCCALCSIZE takes over; recalculate the
        // frame once the window is on screen so the native caption buttons never show
        if (!_designTime && HasChrome && IsHandleCreated)
        {
            FrameChanged(Handle);
            Invalidate();
        }
    }

    /// <summary>
    /// Shows the system menu (Restore, Move, Size, Minimize, Maximize, Close) as a themed menu. It also opens on a
    /// right-click on the title bar, a click on the icon, Alt+Space and Shift+right-click on the taskbar button.
    /// </summary>
    public void ShowSystemMenu(Point screen)
    {
        if (!IsHandleCreated)
        {
            return;
        }

        _sysMenu?.Close();
        var menu = _sysMenu = new Controls.XContextMenuStrip();
        bool max = WindowState == FormWindowState.Maximized;
        bool min = WindowState == FormWindowState.Minimized;
        bool normal = !max && !min;
        ToolStripMenuItem Item(string text, string glyph, int cmd, bool enabled, string shortcut = "")
        {
            var mi = new ToolStripMenuItem(text, GlyphImage(glyph), (_, _) => PostMessage(Handle, WM_SYSCOMMAND, cmd, IntPtr.Zero))
            {
                Enabled = enabled,
                ShortcutKeyDisplayString = shortcut,
                Tag = cmd
            };
            return mi;
        }

        menu.Items.Add(Item("Restore", "", SC_RESTORE, !normal && (MaximizeBox || min)));
        menu.Items.Add(Item("Move", "", SC_MOVE, normal));
        menu.Items.Add(Item("Size", "", SC_SIZE, normal && Sizable));
        menu.Items.Add(Item("Minimize", "", SC_MINIMIZE, MinimizeBox && !min));
        menu.Items.Add(Item("Maximize", "", SC_MAXIMIZE, MaximizeBox && !max && Sizable));
        menu.Items.Add(new ToolStripSeparator());
        var close = Item("Close", "", SC_CLOSE, ControlBox, "Alt+F4");
        close.Font = new Font(menu.Font, FontStyle.Bold);
        menu.Items.Add(close);
        var args = new SystemMenuEventArgs(menu);
        SystemMenuOpening?.Invoke(this, args);
        if (args.Cancel || menu.Items.Count == 0)
        {
            menu.Dispose();
            _sysMenu = null;
            return;
        }

        menu.Closed += (_, _) => BeginInvoke(() =>
        {
            if (_sysMenu == menu)
            {
                _sysMenu = null;
            }

            foreach (ToolStripItem i in menu.Items)
            {
                i.Image?.Dispose();
            }

            menu.Dispose();
        });
        menu.Show(screen);
    }

    private Bitmap? GlyphImage(string glyph)
    {
        if (glyph.Length == 0)
        {
            return null;
        }

        int px = S(16);
        var bmp = new Bitmap(px, px);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Navigation.GlyphPainter.Draw(g, glyph, new Rectangle(0, 0, px, px), Theme.Text, S(10f));
        return bmp;
    }

    #endregion

    #region Painting

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!HasChrome)
        {
            return;
        }

        var g = e.Graphics;
        if (_titleBar.Visible && _titleRect.Height > 0 && e.ClipRectangle.IntersectsWith(_titleRect))
        {
            PaintTitleBar(g);
        }

        PaintBorder(g);
    }

    private void PaintTitleBar(Graphics g)
    {
        var back = TitleBackColor;
        var backEnd = TitleBackColorEnd;
        if (!backEnd.IsEmpty && back != backEnd)
        {
            using var lg = new LinearGradientBrush(Rectangle.Inflate(_titleRect, 1, 1), back, backEnd, _titleBar.GradientAngle);
            g.FillRectangle(lg, _titleRect);
        }
        else
        {
            using var bb = new SolidBrush(back);
            g.FillRectangle(bb, _titleRect);
        }

        if (_titleBar.BackgroundImage is { } bgi)
        {
            PaintBackgroundImage(g, bgi);
        }

        var fore = TitleForeColor;

        if (!_iconRect.IsEmpty && Icon != null)
        {
            if (_iconCache == null || _iconCache.Width != _iconRect.Width)
            {
                _iconCache?.Dispose();
                using var ico = new Icon(Icon, _iconRect.Size);
                _iconCache = ico.ToBitmap();
            }

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_iconCache, _iconRect);
        }

        foreach (var b in _buttons)
        {
            PaintTitleButton(g, b, fore);
        }

        PaintTitleBarContent(g);

        if (_titleBar.ShowText && !string.IsNullOrEmpty(Text) && _textRect.Width > 0)
        {
            var font = _titleBar.Font;
            var flags = TextFormatFlags.SingleLine
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix;
            var rect = _textRect;
            switch (_titleBar.TextAlign)
            {
                case TitleTextAlignment.Center:
                    {
                        int tw = TextRenderer.MeasureText(
                            g,
                            Text,
                            font,
                            Size.Empty,
                            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
                        int cx = _titleRect.Left + (_titleRect.Width - tw) / 2;
                        if (cx >= _textRect.Left && cx + tw <= _textRect.Right)
                        {
                            rect = new Rectangle(cx, _textRect.Top, tw + 2, _textRect.Height);
                        }
                        else
                        {
                            flags |= TextFormatFlags.HorizontalCenter;
                        }

                        break;
                    }

                case TitleTextAlignment.Right:
                    flags |= TextFormatFlags.Right;
                    break;
            }

            TextRenderer.DrawText(g, Text, font, rect, fore, flags);
        }

        PaintCaptionButton(g, _minRect, CaptionButton.Minimize, fore);
        PaintCaptionButton(g, _maxRect, CaptionButton.Maximize, fore);
        PaintCaptionButton(g, _closeRect, CaptionButton.Close, fore);

        if (_titleBar.ShowSeparator)
        {
            using var p = new Pen(_titleBar.SeparatorColor.Or(Theme.Border));
            g.DrawLine(p, _titleRect.Left, _titleRect.Bottom - 1, _titleRect.Right, _titleRect.Bottom - 1);
        }
    }

    private void PaintBackgroundImage(Graphics g, Image img)
    {
        var state = g.Save();
        g.SetClip(_titleRect);
        switch (_titleBar.BackgroundImageLayout)
        {
            case ImageLayout.None:
                g.DrawImage(img, _titleRect.Location);
                break;
            case ImageLayout.Tile:
                using (var tb = new TextureBrush(img))
                {
                    g.FillRectangle(tb, _titleRect);
                }

                break;
            case ImageLayout.Center:
                g.DrawImage(img, Painter.Align(img.Size, _titleRect, ContentAlignment.MiddleCenter));
                break;
            case ImageLayout.Zoom:
                {
                    float sc = Math.Min((float)_titleRect.Width / img.Width, (float)_titleRect.Height / img.Height);
                    var sz = new Size((int)(img.Width * sc), (int)(img.Height * sc));
                    g.DrawImage(img, Painter.Align(sz, _titleRect, ContentAlignment.MiddleCenter));
                    break;
                }

            default:
                g.DrawImage(img, _titleRect);
                break;
        }

        g.Restore(state);
    }

    private void PaintTitleButton(Graphics g, TitleBarButtonInfo b, Color fore)
    {
        var r = b.Bounds;
        if (b.Style == TitleBarItemStyle.Separator)
        {
            using var sp = new Pen(ColorUtil.WithAlpha(fore, 70));
            int x = r.Left + r.Width / 2;
            g.DrawLine(sp, x, r.Top + S(6), x, r.Bottom - S(6));
            return;
        }

        bool hover = b == _hoverButton || (b.Source != null && b.Source == _hoverButton?.Source);
        bool pressed = hover && _pressedButton != null && (b == _pressedButton || b.Source == _pressedButton.Source);
        var oldSm = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (b.Checked)
        {
            Painter.FillShape(g, _titleBar.ItemCheckedColor.Or(ColorUtil.WithAlpha(Theme.Accent, 70)), r, S(4f), CornerShape);
        }

        if (b.Enabled && (hover || pressed))
        {
            var c = pressed
                ? _titleBar.ButtonPressedColor.Or(Theme.CaptionButtonPressed)
                : _titleBar.ItemHoverColor.Or(Theme.CaptionButtonHover);
            Painter.FillShape(g, c, r, S(4f), CornerShape);
        }

        g.SmoothingMode = oldSm;

        var color = b.ForeColor.Or(fore);
        if (!b.Enabled)
        {
            color = ColorUtil.WithAlpha(color, 100);
        }

        int x0 = r.Left + S(8);
        int right = r.Right - S(8);
        if (b.Style == TitleBarItemStyle.DropDown)
        {
            Painter.Chevron(g, color, new RectangleF(r.Right - S(16f), r.Top, S(10f), r.Height), S(7f), ArrowDirection.Down, S(1.2f));
            right -= S(12);
        }

        bool img = b.Image != null && b.Display != TitleBarItemDisplay.Text;
        bool txt = !string.IsNullOrEmpty(b.Text) && (b.Display != TitleBarItemDisplay.Image || b.Image == null);
        if (img && !txt)
        {
            x0 = r.Left + (right + S(8) - r.Left - S(16)) / 2;
        }

        if (img)
        {
            int s = S(16);
            Painter.DrawImage(g, b.Image!, new Rectangle(x0, r.Top + (r.Height - s) / 2, s, s), b.Enabled);
            x0 += s + S(6);
        }

        if (txt)
        {
            TextRenderer.DrawText(g, b.Text, _titleBar.Font, Rectangle.FromLTRB(x0, r.Top, right, r.Bottom), color,
                TextFormatFlags.SingleLine
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.Left
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding);
        }
    }

    private void PaintCaptionButton(Graphics g, Rectangle r, CaptionButton b, Color fore)
    {
        if (r.IsEmpty)
        {
            return;
        }

        bool hover = _hoverCaption == b;
        bool pressed = hover && _pressedCaption == b;
        Color glyph = _titleBar.ButtonGlyphColor.IsEmpty || !_active ? fore : _titleBar.ButtonGlyphColor;
        Color fill = Color.Empty;
        if (b == CaptionButton.Close && hover)
        {
            var ch = _titleBar.CloseHoverColor.Or(Theme.CloseButtonHover);
            fill = pressed ? ColorUtil.Blend(ch, Color.Black, 0.15f) : ch;
            glyph = _titleBar.CloseHoverGlyphColor.Or(Theme.CloseButtonHoverText);
        }
        else if (pressed)
        {
            fill = _titleBar.ButtonPressedColor.Or(Theme.CaptionButtonPressed);
        }
        else if (hover)
        {
            fill = _titleBar.ButtonHoverColor.Or(Theme.CaptionButtonHover);
        }

        if (!fill.IsEmpty)
        {
            using var fb = new SolidBrush(fill);
            g.FillRectangle(fb, r);
        }

        float pw = Math.Max(1f, _titleBar.GlyphThickness * DeviceDpi / 96f);
        int size = S(10);
        int cx = r.Left + r.Width / 2;
        int cy = r.Top + r.Height / 2;
        var oldSm = g.SmoothingMode;
        var oldPo = g.PixelOffsetMode;
        using var pen = new Pen(glyph, pw);
        switch (b)
        {
            case CaptionButton.Minimize:
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Default;
                g.DrawLine(pen, cx - size / 2, cy, cx + size / 2, cy);
                break;
            case CaptionButton.Maximize:
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Default;
                if (IsMaximized)
                {
                    int s = size - S(2);
                    int o = S(2);
                    g.DrawRectangle(pen, cx - size / 2, cy - size / 2 + o, s, s);
                    g.DrawLines(pen, [
                        new Point(cx - size / 2 + o, cy - size / 2 + o),
                        new Point(cx - size / 2 + o, cy - size / 2),
                        new Point(cx + size / 2, cy - size / 2),
                        new Point(cx + size / 2, cy + size / 2 - o),
                        new Point(cx + size / 2 - o, cy + size / 2 - o)]);
                }
                else
                {
                    g.DrawRectangle(pen, cx - size / 2, cy - size / 2, size, size);
                }

                break;
            case CaptionButton.Close:
                Painter.CloseGlyph(g, glyph, r, size, pw);
                break;
        }

        g.SmoothingMode = oldSm;
        g.PixelOffsetMode = oldPo;
    }

    private void PaintBorder(Graphics g)
    {
        if (_designTime || _border.Width == 0)
        {
            return;
        }

        var color = CurrentBorderColor;
        // Always paint the full theme border following the corner shape. Relying on DWM's
        // 1px border alone left windows visibly borderless whenever that attribute did
        // not take (hairline too subtle, region-clipped corners, older Windows).
        // The border is always exactly one device pixel, whatever Border.Width, DPI or state.
        var shape = CornerShape;
        if (shape is CornerShape.Cut or CornerShape.CutTopLeftBottomRight or CornerShape.CutTopRightBottomLeft
            && WindowState == FormWindowState.Normal)
        {
            PaintCutBorder(g, color, shape);
            return;
        }

        float radius = shape == CornerShape.Rounded ? S(8) : 0;
        Painter.DrawShape(g, color, Painter.BorderPixel, new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), radius,
            shape == CornerShape.Rounded ? CornerShape.Rounded : CornerShape.Rectangle);
    }

    #endregion

    #region Edge hit-test hooks (no-shadow mode)

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control != null)
        {
            HookTree(e.Control);
        }
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control != null)
        {
            UnhookTree(e.Control);
        }
    }

    private void HookTree(Control c)
    {
        if (_designTime)
        {
            return;
        }

        if (!_hooks.ContainsKey(c))
        {
            _hooks[c] = new EdgeHook(this, c);
            c.ControlAdded += Child_ControlAdded;
            c.ControlRemoved += Child_ControlRemoved;
        }

        foreach (Control child in c.Controls)
        {
            HookTree(child);
        }
    }

    private void UnhookTree(Control c)
    {
        foreach (Control child in c.Controls)
        {
            UnhookTree(child);
        }

        if (_hooks.Remove(c, out var hook))
        {
            hook.Detach();
            c.ControlAdded -= Child_ControlAdded;
            c.ControlRemoved -= Child_ControlRemoved;
        }
    }

    private void Child_ControlAdded(object? sender, ControlEventArgs e)
    {
        if (e.Control != null)
        {
            HookTree(e.Control);
        }
    }

    private void Child_ControlRemoved(object? sender, ControlEventArgs e)
    {
        if (e.Control != null)
        {
            UnhookTree(e.Control);
        }
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemeManager.ThemeChanged -= OnGlobalThemeChanged;
            foreach (var c in _hooks.Keys.ToList())
            {
                UnhookTree(c);
            }

            _tip?.Dispose();
            _iconCache?.Dispose();
            foreach (var i in _items.ToList())
            {
                i.Form = null;
            }
        }

        base.Dispose(disposing);
    }
}
