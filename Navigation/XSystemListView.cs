using System.ComponentModel;
using System.Runtime.InteropServices;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// WinForms-native <see cref="ListView"/> skinned flat to match XUI (Explorer theme, full-row
/// selection, owner-drawn rows and column headers, no focus rectangle). Drop-in replacement
/// where a real system ListView is required; for a fully custom list use <see cref="XListView"/>.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Items))]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(SelectedBackColor), nameof(SelectedForeColor), nameof(HeaderBackColor), nameof(HeaderForeColor), nameof(View), nameof(FullRowSelect), nameof(GridLines))]
[Description("Native ListView skinned to match XUI.")]
public class XSystemListView : ListView
{
    private Color _selectedBackColor = Color.Empty;
    private Color _selectedForeColor = Color.Empty;
    private Color _headerBackColor = Color.Empty;
    private Color _headerForeColor = Color.Empty;
    private int _hotIndex = -1;

    [Category("XUI")]
    [Description("Selection background. Empty uses the theme accent.")]
    public Color SelectedBackColor
    {
        get => _selectedBackColor;
        set
        {
            _selectedBackColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeSelectedBackColor() => !_selectedBackColor.IsEmpty;
    private void ResetSelectedBackColor() => SelectedBackColor = Color.Empty;

    [Category("XUI")]
    [Description("Selection text color. Empty uses the theme accent text.")]
    public Color SelectedForeColor
    {
        get => _selectedForeColor;
        set
        {
            _selectedForeColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeSelectedForeColor() => !_selectedForeColor.IsEmpty;
    private void ResetSelectedForeColor() => SelectedForeColor = Color.Empty;

    [Category("XUI")]
    [Description("Column header background (Details view). Empty uses the theme surface-alt.")]
    public Color HeaderBackColor
    {
        get => _headerBackColor;
        set
        {
            _headerBackColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeHeaderBackColor() => !_headerBackColor.IsEmpty;
    private void ResetHeaderBackColor() => HeaderBackColor = Color.Empty;

    [Category("XUI")]
    [Description("Column header text color. Empty uses the theme text.")]
    public Color HeaderForeColor
    {
        get => _headerForeColor;
        set
        {
            _headerForeColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeHeaderForeColor() => !_headerForeColor.IsEmpty;
    private void ResetHeaderForeColor() => HeaderForeColor = Color.Empty;

    public XSystemListView()
    {
        OwnerDraw = true;
        View = View.Details;
        FullRowSelect = true;
        GridLines = false;
        HideSelection = false;
        BorderStyle = BorderStyle.None;
        var t = ThemeManager.Current;
        BackColor = t.Window.IsEmpty ? Color.FromArgb(14, 26, 34) : t.Window;
        ForeColor = t.Text.IsEmpty ? Color.FromArgb(230, 237, 240) : t.Text;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        DoubleBuffered = true;
    }

    private Color SelBack => _selectedBackColor.IsEmpty ? ThemeManager.Current.Accent : _selectedBackColor;
    private Color SelFore => _selectedForeColor.IsEmpty ? ThemeManager.Current.AccentText : _selectedForeColor;
    private Color HdrBack => _headerBackColor.IsEmpty ? ThemeManager.Current.SurfaceAlt : _headerBackColor;
    private Color HdrFore => _headerForeColor.IsEmpty ? ThemeManager.Current.Text : _headerForeColor;

    /// <summary>
    /// No focus rectangles anywhere (matches XControl).
    /// </summary>
    protected override bool ShowFocusCues => false;

    protected override bool ShowKeyboardCues => false;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            SetWindowTheme(Handle, "Explorer", null);
        }
        catch
        {
        }

        SendMessage(Handle, LVM_SETEXTENDEDSTYLE, (IntPtr)LVS_EX_DOUBLEBUFFER, (IntPtr)LVS_EX_DOUBLEBUFFER);
        SendMessage(Handle, LVM_SETBKCOLOR, IntPtr.Zero, (IntPtr)ColorToWin32(BackColor));
        SendMessage(Handle, LVM_SETTEXTCOLOR, IntPtr.Zero, (IntPtr)ColorToWin32(ForeColor));
    }

    protected override void OnDrawItem(DrawListViewItemEventArgs e)
    {
        if (e.Item == null)
        {
            return;
        }

        var g = e.Graphics;
        var t = ThemeManager.Current;
        bool selected = e.Item.Selected;
        bool hot = e.Item.Index == _hotIndex && Enabled;
        var row = View == View.Details && FullRowSelect
            ? new Rectangle(0, e.Bounds.Top, ClientSize.Width, e.Bounds.Height)
            : e.Bounds;

        Color back = selected ? SelBack : hot ? t.SurfaceHover : BackColor;
        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, row);
        }

        if (View == View.Details)
        {
            return; // text is drawn per-subitem in OnDrawSubItem
        }

        Color fore = !Enabled ? t.TextDisabled : selected ? SelFore : ForeColor;
        if (View == View.LargeIcon || View == View.Tile)
        {
            int iconSize = ActiveImages?.ImageSize.Height ?? 0;
            int ix = row.Left + (row.Width - (ActiveImages?.ImageSize.Width ?? 0)) / 2;
            int iy = row.Top + 4;
            DrawItemIcon(g, e.Item, ix, iy);
            var textRect = new Rectangle(row.Left + 2, iy + iconSize + 2, Math.Max(0, row.Width - 4),
                Math.Max(0, row.Bottom - iy - iconSize - 2));
            var flags = TextFormatFlags.HorizontalCenter
                | TextFormatFlags.Top
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.WordBreak
                | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(g, e.Item.Text, Font, textRect, fore, flags);
            if (View == View.Tile)
            {
                int y = textRect.Top + TextRenderer.MeasureText(e.Item.Text, Font, new Size(textRect.Width, int.MaxValue), flags).Height;
                for (int si = 1; si < e.Item.SubItems.Count; si++)
                {
                    var sub = e.Item.SubItems[si];
                    var sr = new Rectangle(textRect.Left, y, textRect.Width, Font.Height + 2);
                    TextRenderer.DrawText(g, sub.Text, Font, sr, fore, flags);
                    y += Font.Height + 2;
                }
            }
        }
        else
        {
            int x = DrawItemIcon(g, e.Item, row.Left + 4, row.Top + (row.Height - (ActiveImages?.ImageSize.Height ?? 0)) / 2);
            var textRect = new Rectangle(x, row.Top, Math.Max(0, row.Right - x - 2), row.Height);
            TextRenderer.DrawText(g, e.Item.Text, Font, textRect, fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    private System.Windows.Forms.ImageList? ActiveImages => View is View.LargeIcon or View.Tile ? LargeImageList : SmallImageList;

    private int DrawItemIcon(Graphics g, ListViewItem item, int x, int y)
    {
        int nextX = x;
        if (StateImageList != null && item.StateImageIndex >= 0 && item.StateImageIndex < StateImageList.Images.Count)
        {
            StateImageList.Draw(g, x, y, item.StateImageIndex);
            nextX = x + StateImageList.ImageSize.Width + 2;
        }

        if (ActiveImages != null && item.ImageIndex >= 0 && item.ImageIndex < ActiveImages.Images.Count)
        {
            ActiveImages.Draw(g, nextX, y, item.ImageIndex);
            nextX += ActiveImages.ImageSize.Width + 4;
        }
        else if (ActiveImages != null && !string.IsNullOrEmpty(item.ImageKey))
        {
            int idx = ActiveImages.Images.IndexOfKey(item.ImageKey);
            if (idx >= 0)
            {
                ActiveImages.Draw(g, nextX, y, idx);
                nextX += ActiveImages.ImageSize.Width + 4;
            }
        }

        return nextX == x ? x : nextX;
    }

    protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
    {
        if (e.Item == null || e.SubItem == null)
        {
            return;
        }

        var g = e.Graphics;
        var t = ThemeManager.Current;
        bool selected = e.Item.Selected;
        Color fore = !Enabled ? t.TextDisabled : selected ? SelFore : ForeColor;

        int x = e.Bounds.Left;
        if (e.SubItem == e.Item.SubItems[0])
        {
            x = DrawItemIcon(g, e.Item, x + 2, e.Bounds.Top + (e.Bounds.Height - (ActiveImages?.ImageSize.Height ?? 0)) / 2) + 2;
        }

        int subIdx = 0;
        for (int i = 0; i < e.Item.SubItems.Count; i++)
        {
            if (ReferenceEquals(e.Item.SubItems[i], e.SubItem))
            {
                subIdx = i;
                break;
            }
        }

        var align = (subIdx < Columns.Count ? Columns[subIdx].TextAlign : HorizontalAlignment.Left) switch
        {
            HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
            HorizontalAlignment.Right => TextFormatFlags.Right,
            _ => TextFormatFlags.Left,
        };
        var textRect = new Rectangle(x, e.Bounds.Top, Math.Max(0, e.Bounds.Right - x - 4), e.Bounds.Height);
        TextRenderer.DrawText(g, e.SubItem.Text, Font, textRect, fore,
            TextFormatFlags.VerticalCenter | align | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
    {
        var g = e.Graphics;
        var t = ThemeManager.Current;
        using (var b = new SolidBrush(HdrBack))
        {
            g.FillRectangle(b, e.Bounds);
        }

        using (var pen = new Pen(t.Border, 1))
        {
            g.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            using (var sep = new Pen(ColorUtil.WithAlpha(t.Border, 110), 1))
            {
                g.DrawLine(sep, e.Bounds.Right - 1, e.Bounds.Top + 2, e.Bounds.Right - 1, e.Bounds.Bottom - 2);
            }
        }

        var align = e.Header?.TextAlign switch
        {
            HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
            HorizontalAlignment.Right => TextFormatFlags.Right,
            _ => TextFormatFlags.Left,
        };
        var textRect = Rectangle.Inflate(e.Bounds, -4, 0);
        TextRenderer.DrawText(g, e.Header?.Text ?? "", e.Font ?? Font, textRect, HdrFore,
            TextFormatFlags.VerticalCenter | align | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int idx = -1;
        if (View == View.Details)
        {
            var hit = HitTest(e.Location);
            idx = hit.Item?.Index ?? -1;
        }

        if (idx != _hotIndex)
        {
            _hotIndex = idx;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hotIndex != -1)
        {
            _hotIndex = -1;
            Invalidate();
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0014) // WM_ERASEBKGND
        {
            m.Result = (IntPtr)1;
            return;
        }

        base.WndProc(ref m);
    }

    private static int ColorToWin32(Color c) => c.R | (c.G << 8) | (c.B << 16);

    private const int LVM_SETBKCOLOR = 0x1000 + 20;
    private const int LVM_SETTEXTCOLOR = 0x1000 + 21;
    private const int LVM_SETEXTENDEDSTYLE = 0x1000 + 55;
    private const int LVS_EX_DOUBLEBUFFER = 0x0004;

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string? appName, string? idList);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
