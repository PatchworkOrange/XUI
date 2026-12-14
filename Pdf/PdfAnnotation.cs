namespace XUI.Pdf;

public sealed record PdfAnnotation
{
    public PdfAnnotationKind Kind
 { get; set; }

    public int Page
 { get; set; }

    public RectangleF Bounds
 { get; set; }

    public Color Color { get; set; } = Color.FromArgb(255, 230, 0);

    public float Opacity { get; set; } = 1f;

    public string Contents { get; set; } = "";

    public string Author { get; set; } = "";

    public DateTime? Modified
 { get; set; }

    public float LineWidth { get; set; } = 2f;

    public float FontSize { get; set; } = 12f;

    public IReadOnlyList<RectangleF> Quads { get; set; } = Array.Empty<RectangleF>();

    public IReadOnlyList<IReadOnlyList<PointF>> Paths { get; set; } = Array.Empty<IReadOnlyList<PointF>>();

    public string Subtype { get; set; } = "";

    public string Label { get; set; } = "";

    public Bitmap? Image
 { get; set; }

    public bool ShowDetail { get; set; } = true;

    public DateTime? Created
 { get; set; }

    internal PdfRef? Ref
 { get; set; }

    public bool IsInDocument => Ref != null;

    public bool IsTextMarkup
    {
        get
        {
            PdfAnnotationKind kind = Kind;
            if ((uint)kind <= 3u)
            {
                return true;
            }

            return false;
        }
    }

    public bool IsEditable
    {
        get
        {
            PdfAnnotationKind kind = Kind;
            return kind != PdfAnnotationKind.Link && kind != PdfAnnotationKind.Widget && kind != PdfAnnotationKind.Other;
        }
    }

    public bool IsMovable => IsEditable && !IsTextMarkup;

    public bool IsResizable => IsMovable && Kind != PdfAnnotationKind.Note;

    public PdfAnnotation Transformed(RectangleF bounds)
    {
        RectangleF from = Bounds;
        float sx = ((from.Width > 0.01f) ? (bounds.Width / from.Width) : 1f);
        float sy = ((from.Height > 0.01f) ? (bounds.Height / from.Height) : 1f);
        PdfAnnotation pdfAnnotation = this with
        {
            Bounds = bounds
        };
        List<IReadOnlyList<PointF>> list = new List<IReadOnlyList<PointF>>();
        list.AddRange(((IEnumerable<IReadOnlyList<PointF>>)Paths).Select((Func<IReadOnlyList<PointF>, IReadOnlyList<PointF>>)((IReadOnlyList<PointF> p) =>
        {
            List<PointF> list3 = new List<PointF>();
            list3.AddRange(p.Select(Map));
            return list3;
        })));
        pdfAnnotation.Paths = list;
        List<RectangleF> list2 = new List<RectangleF>();
        list2.AddRange(Quads.Select(MapR));
        pdfAnnotation.Quads = list2;
        return pdfAnnotation;
        PointF Map(PointF p)
        {
            return new PointF(bounds.Left + (p.X - from.Left) * sx, bounds.Top + (p.Y - from.Top) * sy);
        }

        RectangleF MapR(RectangleF r)
        {
            PointF pointF = Map(r.Location);
            PointF pointF2 = Map(new PointF(r.Right, r.Bottom));
            return RectangleF.FromLTRB(pointF.X, pointF.Y, pointF2.X, pointF2.Y);
        }
    }

    public static PdfAnnotationKind KindOf(string subtype)
    {
        if (1 == 0)
        {
        }

        PdfAnnotationKind result = subtype switch
        {
            "Highlight" => PdfAnnotationKind.Highlight,
            "Underline" => PdfAnnotationKind.Underline,
            "StrikeOut" => PdfAnnotationKind.StrikeOut,
            "Squiggly" => PdfAnnotationKind.Squiggly,
            "Text" => PdfAnnotationKind.Note,
            "FreeText" => PdfAnnotationKind.FreeText,
            "Ink" => PdfAnnotationKind.Ink,
            "Square" => PdfAnnotationKind.Rectangle,
            "Circle" => PdfAnnotationKind.Ellipse,
            "Line" => PdfAnnotationKind.Line,
            "Link" => PdfAnnotationKind.Link,
            "Widget" => PdfAnnotationKind.Widget,
            "Stamp" => PdfAnnotationKind.Stamp,
            _ => PdfAnnotationKind.Other,
        };
        if (1 == 0)
        {
        }

        return result;
    }

    public static string SubtypeOf(PdfAnnotationKind k)
    {
        if (1 == 0)
        {
        }

        string result = k switch
        {
            PdfAnnotationKind.Note => "Text",
            PdfAnnotationKind.Rectangle => "Square",
            PdfAnnotationKind.Ellipse => "Circle",
            _ => k.ToString(),
        };
        if (1 == 0)
        {
        }

        return result;
    }
}
