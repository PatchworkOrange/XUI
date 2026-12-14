using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Docking;

/// <summary>
/// Visual Studio-style Ctrl+Tab window switcher.
/// </summary>
internal sealed class DockWindowSwitcher : Form
{
    private readonly XDockPanel _panel;
    private readonly List<XDockPane> _items;
    private int _index;
    private readonly List<(XDockPane Pane, Rectangle Bounds)> _rects = [];

    public DockWindowSwitcher(XDockPanel panel, List<XDockPane> items, bool reverse)
    {
        _panel = panel;
        _items = items;
        _index = items.Count > 1 ? (reverse ? items.Count - 1 : 1) : 0;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        DoubleBuffered = true;
        TopMost = true;
        int S(int v) => (int)Math.Round(v * panel.DeviceDpi / 96f);
        int rows = Math.Max(items.Count(p => p.IsDocument), items.Count(p => !p.IsDocument));
        Size = new Size(S(620), S(90) + rows * S(30) + S(60));
        var owner = panel.FindForm();
        var center = owner != null ? new Point(owner.Left + owner.Width / 2, owner.Top + owner.Height / 2) : Cursor.Position;
        Location = new Point(center.X - Width / 2, center.Y - Height / 2);
    }

    private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
        if ((ModifierKeys & Keys.Control) == 0)
        {
            Commit(); // Ctrl already released: behave like a quick switch
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var t = ThemeManager.Current;
        using (var b = new SolidBrush(t.MenuBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        using (var p = new Pen(t.Accent))
        {
            g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        var sel = _items[_index];
        using (var big = new Font(Font.FontFamily, Font.Size * 1.3f, FontStyle.Bold))
        {
            TextRenderer.DrawText(
                g,
                sel.Text,
                big,
                new Rectangle(S(20), S(14), Width - S(40), S(30)),
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        TextRenderer.DrawText(
            g,
            sel.IsDocument ? "Document" : $"Tool window · {sel.DockState}",
            Font,
            new Rectangle(S(20), S(42), Width - S(40), S(20)),
            t.TextMuted,
            TextFormatFlags.Left);

        _rects.Clear();
        int colW = (Width - S(60)) / 2;
        int top = S(76);
        foreach (var (header, docs, x) in new[] { ("Active Tool Windows", false, S(20)), ("Active Files", true, S(40) + colW) })
        {
            TextRenderer.DrawText(g, header, new Font(Font, FontStyle.Bold), new Point(x, top), t.TextMuted);
            int y = top + S(26);
            foreach (var pane in _items.Where(p => p.IsDocument == docs))
            {
                var r = new Rectangle(x, y, colW, S(28));
                _rects.Add((pane, r));
                bool isSel = pane == sel;
                if (isSel)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 70), r, S(4), CornerShape.Rounded);
                }

                GlyphPainter.DrawIcon(
                    g,
                    pane.Image,
                    pane.Glyph,
                    new Rectangle(r.Left + S(4), r.Top, S(22), r.Height),
                    isSel ? t.Text : t.TextMuted,
                    S(14));
                TextRenderer.DrawText(
                    g,
                    pane.Text,
                    Font,
                    Rectangle.FromLTRB(r.Left + S(32), r.Top, r.Right - S(6), r.Bottom),
                    t.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                y += S(30);
            }
        }

        TextRenderer.DrawText(g, "Hold Ctrl · Tab / Shift+Tab / arrows to move · release Ctrl to switch · Esc to cancel", Font,
            new Rectangle(S(20), Height - S(34), Width - S(40), S(24)), ColorUtil.WithAlpha(t.TextMuted, 180), TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        bool shift = (keyData & Keys.Shift) != 0;
        switch (key)
        {
            case Keys.Tab:
                Step(shift ? -1 : 1);
                return true;
            case Keys.Down:
                Step(1);
                return true;
            case Keys.Up:
                Step(-1);
                return true;
            case Keys.Left or Keys.Right:
                SwitchColumn();
                return true;
            case Keys.Enter:
                Commit();
                return true;
            case Keys.Escape:
                Close();
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void Step(int d)
    {
        _index = (_index + d + _items.Count) % _items.Count;
        Invalidate();
    }

    private void SwitchColumn()
    {
        bool toDocs = !_items[_index].IsDocument;
        int i = _items.FindIndex(p => p.IsDocument == toDocs);
        if (i >= 0)
        {
            _index = i;
            Invalidate();
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey)
        {
            Commit();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var hit = _rects.FirstOrDefault(r => r.Bounds.Contains(e.Location)).Pane;
        if (hit != null)
        {
            _index = _items.IndexOf(hit);
            Commit();
        }
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (!_committed)
        {
            BeginInvoke(Close);
        }
    }

    private bool _committed;

    private void Commit()
    {
        if (_committed)
        {
            return;
        }

        _committed = true;
        var pane = _items[_index];
        Close();
        _panel.BeginInvoke(() => _panel.ActivatePane(pane));
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        BeginInvoke(Dispose);
    }
}
