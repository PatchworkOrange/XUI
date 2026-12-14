using System.Drawing.Imaging;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace XUI.Pdf;

public sealed class PdfPageCanvas(double width, double height)
{
    public double Width { get; } = width;

    public double Height { get; } = height;

    internal StringBuilder Content { get; } = new StringBuilder();

    internal List<(byte[] Data, int Width, int Height)> Images { get; } = new List<(byte[], int, int)>();

    public void Image(Bitmap bmp, double x, double y, double w, double h)
    {
        int width = bmp.Width;
        int height = bmp.Height;
        BitmapData bitmapData = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        byte[] array = new byte[width * height * 3];
        try
        {
            byte[] array2 = new byte[Math.Abs(bitmapData.Stride)];
            for (int i = 0; i < height; i++)
            {
                Marshal.Copy(bitmapData.Scan0 + i * bitmapData.Stride, array2, 0, array2.Length);
                int num = 0;
                int num2 = i * width * 3;
                while (num < width)
                {
                    array[num2] = array2[num * 3 + 2];
                    array[num2 + 1] = array2[num * 3 + 1];
                    array[num2 + 2] = array2[num * 3];
                    num++;
                    num2 += 3;
                }
            }
        }
        finally
        {
            bmp.UnlockBits(bitmapData);
        }

        byte[] item;
        using (MemoryStream memoryStream = new MemoryStream())
        {
            using (ZLibStream zLibStream = new ZLibStream(memoryStream, CompressionLevel.Optimal, leaveOpen: true))
            {
                zLibStream.Write(array);
            }

            item = memoryStream.ToArray();
        }

        StringBuilder content = Content;
        StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(22, 5, content);
        handler.AppendLiteral("q ");
        handler.AppendFormatted(PdfContent.N(w));
        handler.AppendLiteral(" 0 0 ");
        handler.AppendFormatted(PdfContent.N(h));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(Y(y + h)));
        handler.AppendLiteral(" cm /Im");
        handler.AppendFormatted(Images.Count);
        handler.AppendLiteral(" Do Q\n");
        content.Append(ref handler);
        Images.Add((item, width, height));
    }

    public static double TextWidth(string s, double size, bool bold = false)
    {
        return PdfContent.Width(s, size, bold);
    }

    private double Y(double y)
    {
        return Height - y;
    }

    private static string Rgb(Color c)
    {
        return $"{PdfContent.N((double)(int)c.R / 255.0)} {PdfContent.N((double)(int)c.G / 255.0)} {PdfContent.N((double)(int)c.B / 255.0)}";
    }

    public void FillRect(double x, double y, double w, double h, Color c)
    {
        if (!(w <= 0.0) && !(h <= 0.0))
        {
            StringBuilder content = Content;
            StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(13, 5, content);
            handler.AppendFormatted(Rgb(c));
            handler.AppendLiteral(" rg ");
            handler.AppendFormatted(PdfContent.N(x));
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(Y(y + h)));
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(w));
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(h));
            handler.AppendLiteral(" re f\n");
            content.Append(ref handler);
        }
    }

    public void StrokeRect(double x, double y, double w, double h, Color c, double lineWidth = 0.5)
    {
        StringBuilder content = Content;
        StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(16, 6, content);
        handler.AppendFormatted(Rgb(c));
        handler.AppendLiteral(" RG ");
        handler.AppendFormatted(PdfContent.N(lineWidth));
        handler.AppendLiteral(" w ");
        handler.AppendFormatted(PdfContent.N(x));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(Y(y + h)));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(w));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(h));
        handler.AppendLiteral(" re S\n");
        content.Append(ref handler);
    }

    public void Line(double x1, double y1, double x2, double y2, Color c, double lineWidth = 0.5, bool round = false)
    {
        StringBuilder content = Content;
        StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(17, 7, content);
        handler.AppendFormatted(Rgb(c));
        handler.AppendLiteral(" RG ");
        handler.AppendFormatted(PdfContent.N(lineWidth));
        handler.AppendLiteral(" w ");
        handler.AppendFormatted(round ? "1 J 1 j " : "0 J 0 j ");
        handler.AppendFormatted(PdfContent.N(x1));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(Y(y1)));
        handler.AppendLiteral(" m ");
        handler.AppendFormatted(PdfContent.N(x2));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(Y(y2)));
        handler.AppendLiteral(" l S\n");
        content.Append(ref handler);
    }

    public void Polyline(IReadOnlyList<PointF> pts, Color c, double lineWidth)
    {
        if (pts.Count >= 2)
        {
            StringBuilder stringBuilder = new StringBuilder($"{Rgb(c)} RG {PdfContent.N(lineWidth)} w 1 J 1 j {PdfContent.N(pts[0].X)} {PdfContent.N(Y(pts[0].Y))} m ");
            for (int i = 1; i < pts.Count; i++)
            {
                StringBuilder stringBuilder2 = stringBuilder;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                    4,
                    2,
                    stringBuilder2);
                handler.AppendFormatted(PdfContent.N(pts[i].X));
                handler.AppendLiteral(" ");
                handler.AppendFormatted(PdfContent.N(Y(pts[i].Y)));
                handler.AppendLiteral(" l ");
                stringBuilder2.Append(ref handler);
            }

            Content.Append(stringBuilder).Append("S\n");
        }
    }

    public void Polygon(IReadOnlyList<PointF> pts, Color fill)
    {
        if (pts.Count >= 3)
        {
            StringBuilder stringBuilder = new StringBuilder($"{Rgb(fill)} rg {PdfContent.N(pts[0].X)} {PdfContent.N(Y(pts[0].Y))} m ");
            for (int i = 1; i < pts.Count; i++)
            {
                StringBuilder stringBuilder2 = stringBuilder;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                    4,
                    2,
                    stringBuilder2);
                handler.AppendFormatted(PdfContent.N(pts[i].X));
                handler.AppendLiteral(" ");
                handler.AppendFormatted(PdfContent.N(Y(pts[i].Y)));
                handler.AppendLiteral(" l ");
                stringBuilder2.Append(ref handler);
            }

            Content.Append(stringBuilder).Append("h f\n");
        }
    }

    public void FillEllipse(double cx, double cy, double rx, double ry, Color fill)
    {
        double num = 0.5523;
        double num2 = Y(cy);
        StringBuilder content = Content;
        StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(42, 27, content);
        handler.AppendFormatted(Rgb(fill));
        handler.AppendLiteral(" rg ");
        handler.AppendFormatted(PdfContent.N(cx + rx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2));
        handler.AppendLiteral(" m ");
        handler.AppendFormatted(PdfContent.N(cx + rx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 + ry * num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(cx + rx * num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 + ry));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(cx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 + ry));
        handler.AppendLiteral(" c ");
        handler.AppendFormatted(PdfContent.N(cx - rx * num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 + ry));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(cx - rx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 + ry * num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(cx - rx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2));
        handler.AppendLiteral(" c ");
        handler.AppendFormatted(PdfContent.N(cx - rx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 - ry * num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(cx - rx * num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 - ry));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(cx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 - ry));
        handler.AppendLiteral(" c ");
        handler.AppendFormatted(PdfContent.N(cx + rx * num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 - ry));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(cx + rx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 - ry * num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(cx + rx));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2));
        handler.AppendLiteral(" c f\n");
        content.Append(ref handler);
    }

    public void Text(
        string s,
        double x,
        double y,
        double w,
        double h,
        double size,
        Color c,
        bool bold = false,
        HorizontalAlignment align = HorizontalAlignment.Left,
        bool strike = false)
    {
        if (string.IsNullOrEmpty(s) || w <= 0.0)
        {
            return;
        }

        s = PdfContent.Fit(s.Replace('\r', ' ').Replace('\n', ' '), size, w, bold);
        if (s.Length != 0)
        {
            double num = PdfContent.Width(s, size, bold);
            if (1 == 0)
            {
            }

            double num2 = align switch
            {
                HorizontalAlignment.Right => x + w - num,
                HorizontalAlignment.Center => x + (w - num) / 2.0,
                _ => x,
            };
            if (1 == 0)
            {
            }

            double num3 = num2;
            double num4 = y + h / 2.0 + size * 0.35;
            StringBuilder content = Content;
            StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(33, 6, content);
            handler.AppendLiteral("BT /");
            handler.AppendFormatted(bold ? "F2" : "F1");
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(size));
            handler.AppendLiteral(" Tf ");
            handler.AppendFormatted(Rgb(c));
            handler.AppendLiteral(" rg 1 0 0 1 ");
            handler.AppendFormatted(PdfContent.N(num3));
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(Y(num4)));
            handler.AppendLiteral(" Tm ");
            handler.AppendFormatted(PdfContent.Literal(s));
            handler.AppendLiteral(" Tj ET\n");
            content.Append(ref handler);
            if (strike)
            {
                Line(num3, num4 - size * 0.3, num3 + num, num4 - size * 0.3, c, Math.Max(0.4, size / 14.0));
            }
        }
    }
}
