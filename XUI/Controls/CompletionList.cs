using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A borderless, non-activating popup that shows the completion list beside the caret.
/// </summary>
internal partial class CompletionList : Form
{
    private List<CompletionItem> _items = [];
    private int _sel;
    private int _top;

    private const int RowH = 22;
    private const int MaxVisible = 10;

    private readonly Font _font = new("Segoe UI", 9f);
    private readonly Font _badgeFont = new("Segoe UI", 7.5f, FontStyle.Bold);

    public CompletionList()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw,
            true);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 /*WS_EX_NOACTIVATE*/ | 0x80 /*WS_EX_TOOLWINDOW*/;
            return cp;
        }
    }

    public int PageSize => MaxVisible;
    public CompletionItem? SelectedItem => _sel >= 0 && _sel < _items.Count ? _items[_sel] : null;

    public event EventHandler? Committed;

    public void SetItems(IReadOnlyList<CompletionItem> items)
    {
        _items = [.. items];
        _sel = 0;
        _top = 0;
        SizeToItems();
        Invalidate();
    }

    private void SizeToItems()
    {
        using var g = CreateGraphics();
        int w = 140;
        foreach (var it in _items.Take(300))
        {
            string s = it.Detail is { Length: > 0 } ? it.Text + "   " + it.Detail : it.Text;
            w = Math.Max(w, TextRenderer.MeasureText(g, s, _font).Width + RowH + 28);
        }

        int rows = Math.Clamp(_items.Count, 1, MaxVisible);
        Size = new Size(Math.Min(w, 540), rows * RowH + 2);
    }

    public void ShowAt(Point screen, IWin32Window? owner)
    {
        var wa = Screen.FromPoint(screen).WorkingArea;
        int x = Math.Max(wa.Left, Math.Min(screen.X, wa.Right - Width));
        int y = screen.Y + Height > wa.Bottom ? screen.Y - Height - 20 : screen.Y;
        y = Math.Max(wa.Top, y);
        Location = new Point(x, y);
        if (!Visible)
        {
            if (owner is IWin32Window w)
            {
                Show(w);
            }
            else
            {
                Show();
            }
        }
    }

    public void HideList()
    {
        if (Visible)
        {
            Hide();
        }
    }

    public void MoveSelection(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        _sel = Math.Clamp(_sel + delta, 0, _items.Count - 1);
        if (_sel < _top)
        {
            _top = _sel;
        }
        else if (_sel >= _top + MaxVisible)
        {
            _top = _sel - MaxVisible + 1;
        }

        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int i = _top + e.Y / RowH;
        if (i >= 0 && i < _items.Count)
        {
            _sel = i;
            Committed?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        MoveSelection(e.Delta > 0 ? -1 : 1);
    }

    private static Color KindColor(XTheme t, CompletionItemKind k) => k switch
    {
        CompletionItemKind.Keyword => t.Accent,
        CompletionItemKind.Type => t.Success,
        CompletionItemKind.Function => ColorUtil.Blend(t.Accent, t.Danger, 0.5f),
        CompletionItemKind.Variable => t.Warning,
        CompletionItemKind.Literal => t.Danger,
        CompletionItemKind.Property or CompletionItemKind.Field => t.Success,
        CompletionItemKind.Module => t.TextMuted,
        _ => t.TextMuted,
    };

    private static char KindLetter(CompletionItemKind k) => k switch
    {
        CompletionItemKind.Keyword => 'K',
        CompletionItemKind.Type => 'T',
        CompletionItemKind.Function => 'F',
        CompletionItemKind.Variable => 'V',
        CompletionItemKind.Literal => 'L',
        CompletionItemKind.Snippet => 'S',
        CompletionItemKind.Module => 'M',
        CompletionItemKind.Property => 'P',
        CompletionItemKind.Field => 'F',
        _ => 'a',
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var t = ThemeManager.Current;
        g.Clear(t.MenuBack);
        int last = Math.Min(_items.Count, _top + MaxVisible);
        for (int i = _top; i < last; i++)
        {
            int y = (i - _top) * RowH + 1;
            var row = new Rectangle(1, y, Width - 2, RowH);
            bool sel = i == _sel;
            if (sel)
            {
                using (var b = new SolidBrush(t.Accent))
                {
                    g.FillRectangle(b, row);
                }
            }

            // kind badge
            var badge = new Rectangle(row.X + 4, y + 3, RowH - 8, RowH - 6);
            using (var bb = new SolidBrush(KindColor(t, _items[i].Kind)))
            {
                g.FillRectangle(bb, badge);
            }

            TextRenderer.DrawText(g, KindLetter(_items[i].Kind).ToString(), _badgeFont, badge, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            var textRect = new Rectangle(badge.Right + 6, y, row.Right - badge.Right - 10, RowH);
            TextRenderer.DrawText(g, _items[i].Text, _font, textRect, sel ? t.AccentText : t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            if (_items[i].Detail is { Length: > 0 } detail)
            {
                TextRenderer.DrawText(g, detail, _font, textRect, sel ? t.AccentText : t.TextMuted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        using var pen = new Pen(t.MenuBorder);
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _font.Dispose();
            _badgeFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
