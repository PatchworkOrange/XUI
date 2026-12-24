using XUI.Charts;
using XUI.Drawing;

namespace XUI.Diagrams;

public partial class XDiagram
{
    #region Tree layout

    /// <summary>
    /// Arranges shapes as trees following the connectors (from → to): parents centered over their children, one row
    /// (or column) per level. Shapes without an incoming connector are roots; extra links don't move anything.
    /// One undo step.
    /// </summary>
    public void ApplyTreeLayout(
        DiagramLayoutDirection direction = DiagramLayoutDirection.TopToBottom,
        float siblingGap = 40,
        float levelGap = 60)
    {
        if (_readOnly || Shapes.Count == 0)
        {
            return;
        }

        bool down = direction == DiagramLayoutDirection.TopToBottom;
        float Cross(RectangleF b) => down ? b.Width : b.Height;
        float Main(RectangleF b) => down ? b.Height : b.Width;
        float CrossPos(DiagramShape s) => down ? s.Center.X : s.Center.Y;
        var parent = new Dictionary<DiagramShape, DiagramShape>();
        var children = Shapes.ToDictionary(s => s, _ => new List<DiagramShape>());
        foreach (var c in Connectors)
        {
            if (c.From is { } f && c.To is { } t && f != t && !parent.ContainsKey(t) && !IsAncestor(t, f))
            {
                parent[t] = f;
                children[f].Add(t);
            }
        }

        bool IsAncestor(DiagramShape a, DiagramShape of)
        {
            for (var p = of; p != null; p = parent.GetValueOrDefault(p))
            {
                if (p == a)
                {
                    return true;
                }
            }

            return false;
        }

        foreach (var list in children.Values)
        {
            list.Sort((a, b) => CrossPos(a).CompareTo(CrossPos(b)));
        }

        var roots = Shapes.Where(s => !parent.ContainsKey(s)).OrderBy(CrossPos).ToList();
        // the size of each level along the main axis
        var depth = new Dictionary<DiagramShape, int>();
        void Depth(DiagramShape s, int d)
        {
            depth[s] = d;
            foreach (var c in children[s])
            {
                Depth(c, d + 1);
            }
        }

        foreach (var r in roots)
        {
            Depth(r, 0);
        }

        int levels = depth.Count == 0 ? 0 : depth.Values.Max() + 1;
        var levelSize = new float[levels];
        foreach (var (s, d) in depth)
        {
            levelSize[d] = Math.Max(levelSize[d], Main(s.Bounds));
        }

        var levelPos = new float[levels];
        for (int i = 1; i < levels; i++)
        {
            levelPos[i] = levelPos[i - 1] + levelSize[i - 1] + levelGap;
        }

        var extent = new Dictionary<DiagramShape, float>();
        float Extent(DiagramShape s)
        {
            float kids = children[s].Count == 0 ? 0 : children[s].Sum(Extent) + siblingGap * (children[s].Count - 1);
            return extent[s] = Math.Max(Cross(s.Bounds), kids);
        }

        var origin = ContentBounds().Location;
        var placed = new Dictionary<DiagramShape, RectangleF>();
        void Place(DiagramShape s, float start)
        {
            float ext = extent[s];
            float center = start + ext / 2;
            int d = depth[s];
            var b = s.Bounds;
            float main = levelPos[d] + (levelSize[d] - Main(b)) / 2;
            placed[s] = down
                ? new RectangleF(origin.X + center - b.Width / 2, origin.Y + main, b.Width, b.Height)
                : new RectangleF(origin.X + main, origin.Y + center - b.Height / 2, b.Width, b.Height);
            float kids = children[s].Count == 0 ? 0 : children[s].Sum(c => extent[c]) + siblingGap * (children[s].Count - 1);
            float x = start + (ext - kids) / 2;
            foreach (var c in children[s])
            {
                Place(c, x);
                x += extent[c] + siblingGap;
            }
        }

        float pos = 0;
        foreach (var r in roots)
        {
            Extent(r);
            Place(r, pos);
            pos += extent[r] + siblingGap * 2;
        }

        Record("Arrange", () =>
        {
            foreach (var (s, b) in placed)
            {
                s.Bounds = _snap
                    ? new RectangleF(
                        (float)Math.Round(b.X / _gridSize) * _gridSize,
                        (float)Math.Round(b.Y / _gridSize) * _gridSize,
                        b.Width,
                        b.Height)
                    : b;
            }

            // let lines leave from the side that faces the next level
            foreach (var c in Connectors.Where(c => c.From != null && c.To != null && parent.GetValueOrDefault(c.To) == c.From))
            {
                c.FromPort = DiagramPort.Auto;
                c.ToPort = DiagramPort.Auto;
            }
        });
        ZoomToFit();
    }

    #endregion

    #region Export

    /// <summary>
    /// The diagram as a bitmap (<paramref name="scale"/> pixels per unit, with a margin), on the canvas color.
    /// </summary>
    public Bitmap ToBitmap(float scale = 1f, int margin = 20)
    {
        var c = ContentBounds();
        if (c.IsEmpty)
        {
            c = new RectangleF(0, 0, 100, 60);
        }

        int w = (int)Math.Ceiling(c.Width * scale) + 2 * margin;
        int h = (int)Math.Ceiling(c.Height * scale) + 2 * margin;
        var bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h), System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.HighQuality();
        g.Clear(Canvas);
        var r = new DiagramRenderer(Theme, Font, scale, new PointF(-c.X * scale + margin, -c.Y * scale + margin)) { Canvas = Canvas };
        r.Render(new ChartCanvas(g, 96), Shapes, Connectors);
        r.Dispose();
        return bmp;
    }

    /// <summary>
    /// The diagram as SVG (vector shapes, real text).
    /// </summary>
    public string ToSvg(int margin = 20)
    {
        var c = ContentBounds();
        if (c.IsEmpty)
        {
            c = new RectangleF(0, 0, 100, 60);
        }

        int w = (int)Math.Ceiling(c.Width) + 2 * margin;
        int h = (int)Math.Ceiling(c.Height) + 2 * margin;
        var canvas = ChartCanvas.Svg(w, h, 96);
        using (var bg = new SolidBrush(Canvas))
        {
            canvas.FillRectangle(bg, 0, 0, w, h);
        }

        var r = new DiagramRenderer(Theme, Font, 1f, new PointF(-c.X + margin, -c.Y + margin)) { Canvas = Canvas };
        r.Render(canvas, Shapes, Connectors);
        r.Dispose();
        return canvas.ToSvg();
    }

    /// <summary>
    /// A one-page PDF of the diagram (rendered at 3× for print).
    /// </summary>
    public byte[] ToPdf()
    {
        using var bmp = ToBitmap(3f, 60);
        var pdf = new Pdf.PdfBuilder { Title = "Diagram" };
        double w = bmp.Width / 3.0 * 0.75;
        double h = bmp.Height / 3.0 * 0.75;
        pdf.AddPage(w, h).Image(bmp, 0, 0, w, h);
        return pdf.Build();
    }

    /// <summary>
    /// Saves as PNG, JPEG, BMP, SVG or PDF by the file extension.
    /// </summary>
    public void SaveImage(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".svg":
                File.WriteAllText(path, ToSvg());
                return;
            case ".pdf":
                File.WriteAllBytes(path, ToPdf());
                return;
        }

        using var bmp = ToBitmap(2f);
        bmp.Save(path, Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg,
            ".bmp" => System.Drawing.Imaging.ImageFormat.Bmp,
            _ => System.Drawing.Imaging.ImageFormat.Png
        });
    }

    #endregion
}
