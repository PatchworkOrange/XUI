using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Editors;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// A gallery that drops down: on a form or tool bar it works like a ribbon gallery. <see cref="DropDownGalleryStyle.InPlace"/>
/// shows one row of tiles with scroll buttons and a "more" button that opens the full gallery (groups, filter-free,
/// keyboard); <see cref="DropDownGalleryStyle.Button"/> is a compact button with the selected tile. Items, selection and
/// live preview (HotItemChanged) are shared by the row and the drop-down.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ItemClick)), DefaultProperty(nameof(ItemsText))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(ItemsText), nameof(Style), nameof(ItemSize), nameof(ShowCaptions), nameof(DropDownColumns), nameof(DropDownHeight), nameof(ShowGroupsInDropDown))]
[Description("Ribbon-style gallery for forms and tool bars: a row of tiles (or a button) that drops down the full gallery.")]
public class XDropDownGallery : XControl
{
    private readonly XGallery _row = new()
    {
        ShowGroups = false,
        HideScrollBar = true,
        SelectionMode = GallerySelectionMode.Single,
        HoverZoom = false,
        ItemSpacing = 4
    };

    private DropDownGalleryStyle _style = DropDownGalleryStyle.InPlace;
    private int _dropColumns = 5;
    private int _dropHeight = 320;
    private int _hotButton = -1;
    private int _pressedButton = -1;
    private bool _dropGroups = true;
    private XEditBase.PopupHost? _popup;
    private XGallery? _dropView;

    public XDropDownGallery()
    {
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
        _row.ItemSize = new Size(56, 40);
        _row.ShowCaptions = false;
        _row.ItemClick += (_, e) => ItemClick?.Invoke(this, e);
        _row.SelectionChanged += (_, _) =>
        {
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        };
        _row.HotItemChanged += (_, e) => HotItemChanged?.Invoke(this, e);
        _row.MouseWheel += (_, e) => ScrollRows(-Math.Sign(e.Delta));
        Controls.Add(_row);
        Layout();
    }

    protected override Size DefaultSize => new(320, 64);

    public event EventHandler<GalleryItemEventArgs>? ItemClick;
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// The tile under the mouse in the row or the drop-down changed (null when it leaves) — for live previews.
    /// </summary>
    public event EventHandler<GalleryHotItemEventArgs>? HotItemChanged;

    public event EventHandler? DropDownOpening;
    public event EventHandler? DropDownClosed;

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XGalleryItemCollection Items => _row.Items;

    /// <summary>
    /// Designer-friendly items: one per line, "Caption|glyph|description|group".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true)]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Description("Items, one per line: Caption|glyph|description|group")]
    public string ItemsText
    {
        get => _row.ItemsText;
        set
        {
            _row.ItemsText = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(DropDownGalleryStyle.InPlace)]
    public DropDownGalleryStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            Layout();
            Invalidate();
        }
    }

    [Category("Layout"), Description("Tile size in the row and the drop-down (96-DPI pixels).")]
    public Size ItemSize
    {
        get => _row.ItemSize;
        set
        {
            _row.ItemSize = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeItemSize() => _row.ItemSize != new Size(56, 40);
    private void ResetItemSize() => ItemSize = new Size(56, 40);

    [Category("Appearance"), DefaultValue(false), Description("Captions under the tiles of the row (the drop-down always shows them).")]
    public bool ShowCaptions
    {
        get => _row.ShowCaptions;
        set
        {
            _row.ShowCaptions = value;
            Invalidate();
        }
    }

    [Category("Layout"), DefaultValue(5), Description("Columns in the drop-down.")]
    public int DropDownColumns
    {
        get => _dropColumns;
        set => _dropColumns = Math.Clamp(value, 1, 20);
    }

    [Category("Layout"), DefaultValue(320), Description("Height of the drop-down (96-DPI pixels).")]
    public int DropDownHeight
    {
        get => _dropHeight;
        set => _dropHeight = Math.Clamp(value, 80, 1200);
    }

    [Category("Behavior"), DefaultValue(true), Description("Group headers in the drop-down (items' Group).")]
    public bool ShowGroupsInDropDown
    {
        get => _dropGroups;
        set => _dropGroups = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XGalleryItem? SelectedItem
    {
        get => _row.SelectedItem;
        set
        {
            _row.SelectedItem = value;
            if (value != null)
            {
                _row.EnsureVisible(value);
            }

            Invalidate();
        }
    }

    [Browsable(false)]
    public bool IsDropDownOpen => _popup is { Visible: true };

    /// <summary>
    /// The row of tiles (InPlace style), for anything not surfaced here.
    /// </summary>
    [Browsable(false)]
    public XGallery RowGallery => _row;

    #endregion

    #region Layout and paint

    private int ButtonW => S(18);

    private new void Layout()
    {
        _row.Visible = _style == DropDownGalleryStyle.InPlace;
        if (!_row.Visible)
        {
            return;
        }

        int b = S(2);
        _row.SetBounds(b, b, Math.Max(0, Width - ButtonW - b * 2), Math.Max(0, Height - b * 2));
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Layout();
    }

    private Rectangle ButtonRect(int i)
    {
        // up, down, more stacked at the right edge
        int h = (Height - S(2)) / 3;
        return new Rectangle(Width - ButtonW - S(1), S(1) + i * h, ButtonW, i == 2 ? Height - S(2) - 2 * h : h);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(Parent?.BackColor ?? t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        Painter.FillShape(g, t.InputBack, r, S(4f), CornerShape);
        Painter.DrawShape(g, Focused || ContainsFocus || IsDropDownOpen ? t.BorderFocused : t.InputBorder, S(1f), r, S(4f), CornerShape);
        if (_style == DropDownGalleryStyle.InPlace)
        {
            using (var p = new Pen(ColorUtil.WithAlpha(t.Text, 30)))
            {
                g.DrawLine(p, Width - ButtonW - S(1), S(3), Width - ButtonW - S(1), Height - S(4));
            }

            for (int i = 0; i < 3; i++)
            {
                var br = ButtonRect(i);
                bool enabled = i == 2 || (i == 0 ? _row.ScrollOffset > 0 : _row.ScrollOffset + _row.Height < _row.ContentHeight);
                if (enabled && (_hotButton == i || _pressedButton == i))
                {
                    Painter.FillShape(
                        g,
                        _pressedButton == i ? t.SurfacePressed : t.MenuHover,
                        Rectangle.Inflate(br, -S(1), -S(1)),
                        S(3f),
                        CornerShape);
                }

                var c = enabled ? t.TextMuted : t.TextDisabled;
                if (i < 2)
                {
                    Painter.Chevron(g, c, br, S(6f), i == 0 ? ArrowDirection.Up : ArrowDirection.Down, S(1.2f));
                }
                else
                {
                    // "more": a chevron over a bar
                    Painter.Chevron(g, c, new RectangleF(br.X, br.Y + S(1), br.Width, br.Height), S(6f), ArrowDirection.Down, S(1.2f));
                    using var bp = new Pen(c, S(1.2f));
                    g.DrawLine(bp, br.Left + S(5), br.Top + br.Height / 2 - S(4), br.Right - S(5), br.Top + br.Height / 2 - S(4));
                }
            }

            return;
        }

        // button style: the selected tile (glyph / image and caption) and a chevron
        var sel = SelectedItem;
        var content = Rectangle.FromLTRB(S(8), 0, Width - S(26), Height);
        if (sel != null)
        {
            int iconSz = Math.Min(Height - S(10), S(28));
            var ir = new Rectangle(content.Left, (Height - iconSz) / 2, iconSz, iconSz);
            if (sel.Image != null)
            {
                Painter.DrawImage(g, sel.Image, ir, Enabled);
            }
            else if (sel.Glyph.Length > 0)
            {
                GlyphPainter.Draw(g, sel.Glyph, ir, t.Text, iconSz * 0.7f);
            }

            var tr = Rectangle.FromLTRB(ir.Right + S(8), 0, content.Right, Height);
            TextRenderer.DrawText(
                g,
                sel.Caption,
                Font,
                tr,
                t.Text,
                TextFormatFlags.VerticalCenter
                    | TextFormatFlags.Left
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.NoPrefix);
        }
        else
        {
            TextRenderer.DrawText(
                g,
                "Choose…",
                Font,
                content,
                t.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
        }

        Painter.Chevron(
            g,
            t.TextMuted,
            new RectangleF(Width - S(24), 0, S(16), Height),
            S(8f),
            IsDropDownOpen ? ArrowDirection.Up : ArrowDirection.Down,
            S(1.4f));
    }

    #endregion

    #region Input

    private int ButtonAt(Point p)
    {
        if (_style != DropDownGalleryStyle.InPlace)
        {
            return -1;
        }

        for (int i = 0; i < 3; i++)
        {
            if (ButtonRect(i).Contains(p))
            {
                return i;
            }
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int b = ButtonAt(e.Location);
        if (b != _hotButton)
        {
            _hotButton = b;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hotButton = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        if (_style == DropDownGalleryStyle.Button)
        {
            if (IsDropDownOpen)
            {
                CloseDropDown();
            }
            else
            {
                ShowDropDown();
            }

            return;
        }

        _pressedButton = ButtonAt(e.Location);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int b = _pressedButton;
        _pressedButton = -1;
        Invalidate();
        if (b < 0 || ButtonAt(e.Location) != b)
        {
            return;
        }

        if (b == 0)
        {
            ScrollRows(-1);
        }
        else if (b == 1)
        {
            ScrollRows(1);
        }
        else
        {
            ShowDropDown();
        }
    }

    /// <summary>
    /// Scrolls the in-place row by whole rows (+1 down, -1 up).
    /// </summary>
    public void ScrollRows(int delta)
    {
        int step = Math.Max(1, _row.RowStep);
        int row = (int)Math.Round((double)_row.ScrollOffset / step) + delta;
        _row.ScrollTo(Math.Max(0, row * step));
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Down or Keys.Up or Keys.Enter or Keys.Space
        || base.IsInputKey(keyData);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is (Keys.Alt | Keys.Down) or Keys.F4)
        {
            if (IsDropDownOpen)
            {
                CloseDropDown();
            }
            else
            {
                ShowDropDown();
            }

            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_style == DropDownGalleryStyle.Button && e.KeyCode is Keys.Enter or Keys.Space or Keys.Down)
        {
            ShowDropDown();
            e.Handled = true;
        }
    }

    #endregion

    #region Drop-down

    /// <summary>
    /// Opens the full gallery below the control (tiles with captions, groups, keyboard).
    /// </summary>
    public void ShowDropDown()
    {
        if (IsDropDownOpen || !Enabled)
        {
            return;
        }

        DropDownOpening?.Invoke(this, EventArgs.Empty);
        // a separate gallery over copies of the items (an item belongs to one gallery); picks map back
        var view = _dropView = new XGallery
        {
            SelectionMode = GallerySelectionMode.Single,
            ShowGroups = _dropGroups,
            ShowCaptions = true,
            ItemSize = new Size(Math.Max(64, ItemSize.Width + 16), Math.Max(48, ItemSize.Height + 8)),
            ColumnCount = _dropColumns,
            Font = Font
        };
        foreach (var it in Items.Where(i => i.Visible))
        {
            view.Items.Add(new XGalleryItem(it.Caption, it.Glyph)
            {
                Description = it.Description,
                Image = it.Image,
                Group = it.Group,
                Enabled = it.Enabled,
                ToolTip = it.ToolTip,
                Tag = it
            });
        }

        var tile = view.ItemSize;
        int w = Math.Max(Width, S(_dropColumns * (tile.Width + 12 + 8) + 16 + 12));
        view.Size = new Size(w, S(_dropHeight));
        if (view.Items.FirstOrDefault(i => i.Tag == SelectedItem) is { } selCopy)
        {
            view.SelectedItem = selCopy;
            view.EnsureVisible(selCopy);
        }

        view.ItemClick += (_, e) =>
        {
            if (e.Item.Tag is XGalleryItem orig)
            {
                SelectedItem = orig;
                ItemClick?.Invoke(this, new GalleryItemEventArgs(orig));
            }

            CloseDropDown();
        };
        view.HotItemChanged += (_, e) => HotItemChanged?.Invoke(this, new GalleryHotItemEventArgs(e.Item?.Tag as XGalleryItem));
        view.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                CloseDropDown();
                e.Handled = true;
            }
        };
        _popup = new XEditBase.PopupHost(view);
        _popup.Closed += (_, _) =>
        {
            var p = _popup;
            _popup = null;
            _dropView = null;
            Invalidate();
            HotItemChanged?.Invoke(this, new GalleryHotItemEventArgs(null));
            DropDownClosed?.Invoke(this, EventArgs.Empty);
            BeginInvoke(() =>
            {
                p?.Dispose();
                if (Visible)
                {
                    Focus();
                }
            });
        };
        var screen = Screen.FromControl(this).WorkingArea;
        var below = PointToScreen(new Point(0, Height + S(2)));
        var at = below.Y + view.Height > screen.Bottom ? new Point(0, -view.Height - S(2)) : new Point(0, Height + S(2));
        _popup.Show(this, at);
        view.Focus();
        Invalidate();
    }

    public void CloseDropDown() => _popup?.Close(ToolStripDropDownCloseReason.CloseCalled);

    /// <summary>
    /// The gallery in the open drop-down (null when closed).
    /// </summary>
    [Browsable(false)]
    public XGallery? DropDownView => _dropView;

    #endregion
}
