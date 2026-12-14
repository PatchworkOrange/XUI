using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using XUI.Theming;

namespace XUI.Pdf;

/// <summary>
/// The drawing surface of the signature dialog: freehand strokes plus a preview overlay.
/// </summary>
[System.ComponentModel.ToolboxItem(false)]
internal sealed class PdfSignaturePad : Control
{
    public readonly List<List<PointF>> Strokes = new List<List<PointF>>();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Ink { get; set; } = Color.FromArgb(20, 20, 24);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float PenWidth { get; set; } = 2.4f;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Drawing { get; set; } = true;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Graphics, Rectangle>? PaintOverlay
 { get; set; }

    public PdfSignaturePad()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer,
            value: true);
        Cursor = Cursors.Cross;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics graphics = e.Graphics;
        graphics.Clear(Color.White);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (Pen pen = new Pen(ThemeManager.Current.Border))
        {
            graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        int num = (int)((double)Height * 0.72);
        using (Pen pen2 = new Pen(Color.FromArgb(200, 200, 205))
        {
            DashStyle = DashStyle.Dash
        })
        {
            graphics.DrawLine(pen2, (float)Width * 0.08f, num, (float)Width * 0.92f, num);
        }

        TextRenderer.DrawText(graphics, "×", Font, new Point((int)((float)Width * 0.08f) - 14, num - Font.Height + 2), Color.Gray);
        if (Drawing)
        {
            using Pen pen3 = new Pen(Ink, PenWidth)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            foreach (List<PointF> item in Strokes.Where((List<PointF> s) => s.Count > 1))
            {
                graphics.DrawCurve(pen3, new ReadOnlySpan<PointF>(item.ToArray()), 0.4f);
            }

            if (Strokes.All((List<PointF> s) => s.Count == 0))
            {
                TextRenderer.DrawText(
                    graphics,
                    "Sign here with the mouse or a pen",
                    Font,
                    new Rectangle(0, 0, Width, num - 6),
                    Color.Gray,
                    TextFormatFlags.Bottom | TextFormatFlags.HorizontalCenter);
            }
        }

        PaintOverlay?.Invoke(graphics, ClientRectangle);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Drawing && e.Button == MouseButtons.Left)
        {
            List<List<PointF>> strokes = Strokes;
            int num = 1;
            List<PointF> list = new List<PointF>(num);
            CollectionsMarshal.SetCount(list, num);
            CollectionsMarshal.AsSpan(list)[0] = e.Location;
            strokes.Add(list);
            Capture = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Drawing && Capture && Strokes.Count != 0 && e.Button == MouseButtons.Left)
        {
            List<List<PointF>> strokes = Strokes;
            List<PointF> list = strokes[strokes.Count - 1];
            PointF pointF = list[list.Count - 1];
            if (!(Math.Abs((float)e.X - pointF.X) + Math.Abs((float)e.Y - pointF.Y) < 2f))
            {
                List<List<PointF>> strokes2 = Strokes;
                strokes2[strokes2.Count - 1].Add(e.Location);
                Invalidate();
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Capture = false;
        Invalidate();
    }
}
