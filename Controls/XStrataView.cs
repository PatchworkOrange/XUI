using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Forensics;

namespace XUI.Controls;

/// <summary>
/// Binary stratigraphy view: geological-style columns per data block, colored
/// by Shannon entropy (green → yellow → red), with signature markers. Click a
/// column to select its block.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(ShowGrid))]
[Description("Entropy stratigraphy view for binary files.")]
public class XStrataView : XControl
{
    private IReadOnlyList<StrataBlock> _blocks = [];
    private int _selectedIndex = -1;
    private bool _showGrid = true;

    public XStrataView()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = false;
        Cursor = Cursors.Hand;
    }

    protected override Size DefaultSize => new(900, 220);

    public IReadOnlyList<StrataBlock> Blocks => _blocks;

    public void SetBlocks(IReadOnlyList<StrataBlock> blocks)
    {
        _blocks = blocks;
        _selectedIndex = -1;
        Invalidate();
    }

    [Category("Appearance"), DefaultValue(true)]
    [Description("Draw entropy gridlines at 2/4/6/8.")]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }

    [Browsable(false)]
    public StrataBlock? SelectedBlock =>
        _selectedIndex >= 0 && _selectedIndex < _blocks.Count ? _blocks[_selectedIndex] : null;

    /// <summary>
    /// Raised when a block is clicked, with its index and data.
    /// </summary>
    public event Action<int, StrataBlock>? BlockSelected;

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var bg = new SolidBrush(Theme.Window))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        if (_blocks.Count == 0)
        {
            TextRenderer.DrawText(g, "No binary loaded", Font, ClientRectangle, Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        var plot = new RectangleF(S(34), S(14), Math.Max(10, Width - S(46)), Math.Max(10, Height - S(42)));
        float Y(double entropy) => plot.Bottom - (float)Math.Clamp(entropy, 0, 8) / 8f * plot.Height;

        if (_showGrid)
        {
            using var pen = new Pen(Color.FromArgb(45, Theme.Border));
            using var labelBrush = new SolidBrush(Theme.TextMuted);
            foreach (double level in new[] { 2.0, 4.0, 6.0, 8.0 })
            {
                float y = Y(level);
                g.DrawLine(pen, plot.Left, y, plot.Right, y);
                TextRenderer.DrawText(g, ((int)level).ToString(), Font,
                    new Rectangle(S(4), (int)(y - S(8)), S(24), S(16)), Theme.TextMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }

        float colW = plot.Width / _blocks.Count;
        for (int i = 0; i < _blocks.Count; i++)
        {
            var block = _blocks[i];
            float x = plot.Left + i * colW;
            float top = Y(block.Entropy);
            using var brush = new SolidBrush(EntropyColor(block.Entropy));
            g.FillRectangle(brush, x, top, Math.Max(1, colW - 0.5f), plot.Bottom - top);

            if (block.Signature != null)
            {
                float cx = x + Math.Max(1, colW) / 2;
                using var path = new GraphicsPath();
                float r = Math.Max(3, S(4));
                path.AddLine(cx, plot.Top - r, cx + r, plot.Top);
                path.AddLine(cx + r, plot.Top, cx, plot.Top + r);
                path.AddLine(cx, plot.Top + r, cx - r, plot.Top);
                path.CloseFigure();
                using var marker = new SolidBrush(Theme.Accent);
                g.FillPath(marker, path);
            }

            if (i == _selectedIndex)
            {
                using var pen = new Pen(Theme.Accent, 2);
                g.DrawRectangle(pen, x - 1, plot.Top - 1, Math.Max(2, colW) + 1, plot.Height + 2);
            }
        }

        using var borderPen = new Pen(Theme.Border);
        g.DrawRectangle(borderPen, plot.Left, plot.Top, plot.Width, plot.Height);

        long total = _blocks.Count > 0 ? _blocks[^1].Offset + _blocks[^1].Size : 0;
        TextRenderer.DrawText(g, "0x0", Font, new Rectangle((int)plot.Left, (int)(plot.Bottom + 2), S(60), S(16)),
            Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine);
        TextRenderer.DrawText(g, $"0x{total:X}", Font,
            new Rectangle((int)(plot.Right - S(80)), (int)(plot.Bottom + 2), S(80), S(16)),
            Theme.TextMuted, TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.SingleLine);
    }

    private static Color EntropyColor(double entropy)
    {
        double t = Math.Clamp(entropy / 8.0, 0, 1);
        // green -> yellow -> red
        int r;
        int g;
        if (t < 0.5)
        {
            double f = t * 2;
            r = (int)(70 + (235 - 70) * f);
            g = (int)(180 + (200 - 180) * f);
        }
        else
        {
            double f = (t - 0.5) * 2;
            r = (int)(235 + (210 - 235) * f);
            g = (int)(200 + (60 - 200) * f);
        }

        return Color.FromArgb(r, g, 70);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left || _blocks.Count == 0)
        {
            return;
        }

        var plot = new RectangleF(S(34), S(14), Math.Max(10, Width - S(46)), Math.Max(10, Height - S(42)));
        if (!plot.Contains(e.Location))
        {
            return;
        }

        int index = (int)((e.Location.X - plot.Left) / plot.Width * _blocks.Count);
        index = Math.Clamp(index, 0, _blocks.Count - 1);
        _selectedIndex = index;
        BlockSelected?.Invoke(index, _blocks[index]);
        Invalidate();
        Focus();
    }
}
