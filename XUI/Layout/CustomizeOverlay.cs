using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Layout;

/// <summary>
/// Covers the layout while customizing: a picture of the form with outlines, selection and drop markers.
/// </summary>
internal sealed class CustomizeOverlay : XControl
{
    private readonly XLayoutControl _owner;
    private Bitmap? _snapshot;
    private LayoutElement? _hot;
    private LayoutElement? _down;
    private Point _downPoint;
    private (LayoutElement Target, LayoutDropSide Side)? _drop;
    internal LayoutElement? Selected;

    public CustomizeOverlay(XLayoutControl owner)
    {
        _owner = owner;
        AllowDrop = true;
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
        Cursor = Cursors.SizeAll;
    }

    /// <summary>
    /// Takes a fresh picture of the form underneath.
    /// </summary>
    public new void Capture()
    {
        if (IsDisposed || _owner.Width <= 0 || _owner.Height <= 0)
        {
            return;
        }

        Visible = false;
        var bmp = new Bitmap(_owner.Width, _owner.Height);
        try
        {
            _owner.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size));
        }
        catch (ArgumentException)
        {
        }

        Visible = true;
        _snapshot?.Dispose();
        _snapshot = bmp;
        BringToFront();
        Invalidate();
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        if (_snapshot != null)
        {
            g.DrawImageUnscaled(_snapshot, 0, 0);
        }

        using (var veil = new SolidBrush(Color.FromArgb(t.IsDark ? 40 : 24, t.Accent)))
        {
            g.FillRectangle(veil, ClientRectangle);
        }

        using (var pen = new Pen(ColorUtil.WithAlpha(t.Text, 70)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
        {
            foreach (var el in _owner.Root.Descendants())
            {
                if (!el.Bounds.IsEmpty && (el is not LayoutGroup || el is LayoutGroup { ShowBorder: false, Auto: false }))
                {
                    g.DrawRectangle(pen, Rectangle.Inflate(el.Bounds, S(2), S(2)));
                }
            }
        }

        if (_hot != null && _hot != Selected)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 40), Rectangle.Inflate(_hot.Bounds, S(3), S(3)), S(4f), CornerShape);
        }

        if (Selected != null && !Selected.Bounds.IsEmpty)
        {
            Painter.DrawShape(g, t.Accent, S(2f), Rectangle.Inflate(Selected.Bounds, S(3), S(3)), S(4f), CornerShape);
        }

        if (_drop is { } d)
        {
            var r = d.Target.Bounds;
            if (d.Target == _owner.Root && r.IsEmpty)
            {
                r = ClientRectangle;
            }

            int bar = S(4);
            Rectangle half = d.Side switch
            {
                LayoutDropSide.Left => new Rectangle(r.Left, r.Top, r.Width / 2, r.Height),
                LayoutDropSide.Right => new Rectangle(r.Left + r.Width / 2, r.Top, r.Width - r.Width / 2, r.Height),
                LayoutDropSide.Top => new Rectangle(r.Left, r.Top, r.Width, r.Height / 2),
                LayoutDropSide.Bottom => new Rectangle(r.Left, r.Top + r.Height / 2, r.Width, r.Height - r.Height / 2),
                _ => r,
            };
            using (var b = new SolidBrush(ColorUtil.WithAlpha(t.Accent, 60)))
            {
                g.FillRectangle(b, half);
            }

            Rectangle line = d.Side switch
            {
                LayoutDropSide.Left => new Rectangle(r.Left - bar, r.Top, bar, r.Height),
                LayoutDropSide.Right => new Rectangle(r.Right, r.Top, bar, r.Height),
                LayoutDropSide.Top => new Rectangle(r.Left, r.Top - bar, r.Width, bar),
                LayoutDropSide.Bottom => new Rectangle(r.Left, r.Bottom, r.Width, bar),
                _ => Rectangle.Empty,
            };
            if (!line.IsEmpty)
            {
                Painter.FillShape(g, t.Accent, line, bar / 2f, CornerShape);
            }
            else
            {
                Painter.DrawShape(g, t.Accent, S(2f), Rectangle.Inflate(r, -S(2), -S(2)), S(4f), CornerShape);
            }
        }

        // a hint along the top
        string hint = "Customizing: drag to rearrange · double-click a label to rename · right-click for options · Esc when done";
        int hw = Math.Min(Width - S(16), TextRenderer.MeasureText(hint, Font).Width + S(16));
        int hh = Font.Height + S(8);
        var hr = new Rectangle((Width - hw) / 2, Height - hh - S(6), hw, hh);
        Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 230), hr, S(4f), CornerShape);
        TextRenderer.DrawText(
            g,
            hint,
            Font,
            hr,
            t.AccentText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_down != null && e.Button == MouseButtons.Left)
        {
            var sz = SystemInformation.DragSize;
            if (Math.Abs(e.X - _downPoint.X) >= sz.Width || Math.Abs(e.Y - _downPoint.Y) >= sz.Height)
            {
                var dragged = _down;
                _down = null;
                DoDragDrop(new DataObject(XLayoutControl.DragFormat, dragged), DragDropEffects.Move);
                _drop = null;
                Invalidate();
            }

            return;
        }

        var hot = _owner.ElementAt(e.Location);
        if (hot != _hot)
        {
            _hot = hot;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        var el = _owner.ElementAt(e.Location);
        Selected = el;
        Invalidate();
        if (e.Button == MouseButtons.Left)
        {
            if (e.Clicks >= 2 && el != null)
            {
                _owner.BeginRename(el);
                return;
            }

            _down = el is { } x && x != _owner.Root ? x : null;
            _downPoint = e.Location;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _down = null;
        if (e.Button == MouseButtons.Right)
        {
            _owner.ShowCustomizeMenu(Selected, e.Location, this);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = null;
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _owner.WheelScroll(e.Delta);
    }

    private static LayoutElement? Dragged(DragEventArgs e) => e.Data?.GetData(XLayoutControl.DragFormat) as LayoutElement;

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        var el = Dragged(e);
        if (el == null)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        var p = PointToClient(new Point(e.X, e.Y));
        _drop = _owner.DropTargetAt(p, el);
        e.Effect = _drop == null ? DragDropEffects.None : DragDropEffects.Move;
        Invalidate();
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        _drop = null;
        Invalidate();
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        var el = Dragged(e);
        var d = _drop;
        _drop = null;
        if (el != null && d is { } drop)
        {
            _owner.Drop(el, drop.Target, drop.Side);
            Selected = el;
        }

        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Delete or Keys.Escape or Keys.F2
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Escape:
                _owner.EndCustomization();
                break;
            case Keys.Delete when Selected != null && Selected != _owner.Root:
                _owner.PushUndo();
                _owner.HideElement(Selected);
                Selected = null;
                break;
            case Keys.F2 when Selected != null:
                _owner.BeginRename(Selected);
                break;
            case Keys.Z when e.Control && e.Shift:
                _owner.RedoCustomization();
                break;
            case Keys.Z when e.Control:
                _owner.UndoCustomization();
                break;
            case Keys.Y when e.Control:
                _owner.RedoCustomization();
                break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _snapshot?.Dispose();
        }

        base.Dispose(disposing);
    }
}
