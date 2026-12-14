using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace XUI.Controls;

/// <summary>
/// Horizontal bookmark chip bar for file explorers and browsers: folder chips
/// (left-click opens, middle-click removes) plus a "+" chip that raises
/// <see cref="AddRequested"/> (typically: bookmark the current folder).
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(ShowAddButton))]
[Description("Bookmark chip bar with add/remove gestures.")]
public class XBookmarkBar : XControl
{
    private readonly List<string> _bookmarks = [];
    private readonly List<(Rectangle Rect, string? Path)> _chips = [];
    private bool _showAddButton = true;
    private int _hoverIndex = -1;

    public XBookmarkBar()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = false;
    }

    protected override Size DefaultSize => new(800, 36);

    public IReadOnlyList<string> Bookmarks => _bookmarks;

    public void SetBookmarks(IEnumerable<string> paths)
    {
        _bookmarks.Clear();
        _bookmarks.AddRange(paths);
        Invalidate();
    }

    [Category("Appearance"), DefaultValue(true)]
    [Description("Show the trailing '+' chip that raises AddRequested.")]
    public bool ShowAddButton
    {
        get => _showAddButton;
        set
        {
            _showAddButton = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Raised with the bookmark path on left-click.
    /// </summary>
    public event Action<string>? BookmarkClicked;

    /// <summary>
    /// Raised when the '+' chip is clicked.
    /// </summary>
    public event Action? AddRequested;

    /// <summary>
    /// Raised with the bookmark path on middle-click (remove gesture).
    /// </summary>
    public event Action<string>? BookmarkRemoved;

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var bg = new SolidBrush(Theme.Surface))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        using (var pen = new Pen(Theme.Border))
        {
            g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }

        _chips.Clear();
        int chipH = S(24);
        int y = Math.Max(0, (Height - chipH) / 2);
        int x = S(6);
        int limit = Width - S(6);

        for (int i = 0; i < _bookmarks.Count; i++)
        {
            string path = _bookmarks[i];
            string label = LabelFor(path);
            int w = TextRenderer.MeasureText(label, Font).Width + S(20);
            int available = limit - (_showAddButton ? S(34) : 0);
            if (x + w > available)
            {
                break;
            }

            var rect = new Rectangle(x, y, w, chipH);
            _chips.Add((rect, path));
            DrawChip(g, rect, label, i == _hoverIndex);
            x += w + S(6);
        }

        if (_showAddButton && x + S(28) <= limit)
        {
            var rect = new Rectangle(x, y, S(28), chipH);
            int index = _chips.Count;
            _chips.Add((rect, null));
            DrawChip(g, rect, "+", index == _hoverIndex);
        }
    }

    private void DrawChip(Graphics g, Rectangle rect, string label, bool hovered)
    {
        using var path = RoundedRect(rect, S(6));
        using var brush = new SolidBrush(hovered ? Theme.SurfaceHover : Theme.SurfaceAlt);
        g.FillPath(brush, path);
        using var pen = new Pen(hovered ? Theme.BorderHover : Theme.Border);
        g.DrawPath(pen, path);
        TextRenderer.DrawText(g, label, Font, rect, Theme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private static GraphicsPath RoundedRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        if (d <= 0 || rect.Width <= d || rect.Height <= d)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static string LabelFor(string path)
    {
        string trimmed = path.TrimEnd('\\', '/');
        string name = Path.GetFileName(trimmed);
        return name.Length > 0 ? name : path;
    }

    private int ChipAt(Point point)
    {
        for (int i = 0; i < _chips.Count; i++)
        {
            if (_chips[i].Rect.Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = ChipAt(e.Location);
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        ToolTipText = index >= 0 ? (_chips[index].Path ?? "Bookmark current folder") : "";
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        Cursor = Cursors.Default;
        ToolTipText = "";
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int index = ChipAt(e.Location);
        if (index < 0)
        {
            return;
        }

        string? path = _chips[index].Path;
        if (path == null)
        {
            if (e.Button == MouseButtons.Left)
            {
                AddRequested?.Invoke();
            }

            return;
        }

        if (e.Button == MouseButtons.Left)
        {
            BookmarkClicked?.Invoke(path);
        }
        else if (e.Button == MouseButtons.Middle)
        {
            BookmarkRemoved?.Invoke(path);
        }
    }
}
