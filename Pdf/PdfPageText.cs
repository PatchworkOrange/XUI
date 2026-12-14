namespace XUI.Pdf;

public sealed class PdfPageText
{
    public int PageIndex
 { get; }

    public string Text
 { get; }

    public IReadOnlyList<RectangleF> CharBounds
 { get; }

    internal int[] LineOf
 { get; }

    internal PdfPageText(int page, string text, RectangleF[] bounds, int[] lines)
    {
        PageIndex = page;
        Text = text;
        CharBounds = bounds;
        LineOf = lines;
    }

    public static PdfPageText Empty(int page)
    {
        return new PdfPageText(page, "", Array.Empty<RectangleF>(), Array.Empty<int>());
    }

    public int HitTest(PointF p, bool exactOnly = false)
    {
        if (Text.Length == 0)
        {
            return -1;
        }

        for (int i = 0; i < CharBounds.Count; i++)
        {
            RectangleF rect = CharBounds[i];
            if (rect.Width > 0f && RectangleF.Inflate(rect, 1f, 1f).Contains(p))
            {
                return (p.X > rect.Left + rect.Width / 2f) ? (i + 1) : i;
            }
        }

        if (exactOnly)
        {
            return -1;
        }

        int val = -1;
        double num = double.MaxValue;
        for (int j = 0; j < CharBounds.Count; j++)
        {
            RectangleF rectangleF = CharBounds[j];
            if (!(rectangleF.Height <= 0f))
            {
                double num2 = ((p.Y < rectangleF.Top)
                    ? (rectangleF.Top - p.Y)
                    : ((p.Y > rectangleF.Bottom) ? (p.Y - rectangleF.Bottom) : 0f));
                double num3 = ((p.X < rectangleF.Left)
                    ? (rectangleF.Left - p.X)
                    : ((p.X > rectangleF.Right) ? (p.X - rectangleF.Right) : 0f));
                double num4 = num2 * 8.0 + num3;
                if (num4 < num)
                {
                    num = num4;
                    val = ((p.X > rectangleF.Left + rectangleF.Width / 2f) ? (j + 1) : j);
                }
            }
        }

        return Math.Min(val, Text.Length);
    }

    public bool IsOverText(PointF p)
    {
        return HitTest(p, exactOnly: true) >= 0;
    }

    public List<RectangleF> RangeBounds(int start, int length)
    {
        List<RectangleF> list = new List<RectangleF>();
        int num = Math.Min(Text.Length, start + length);
        RectangleF rectangleF = RectangleF.Empty;
        int num2 = -1;
        for (int i = Math.Max(0, start); i < num; i++)
        {
            RectangleF rectangleF2 = CharBounds[i];
            if (rectangleF2.Width <= 0f && rectangleF2.Height <= 0f)
            {
                continue;
            }

            if (num2 == LineOf[i] && !rectangleF.IsEmpty)
            {
                rectangleF = RectangleF.Union(rectangleF, rectangleF2);
                continue;
            }

            if (!rectangleF.IsEmpty)
            {
                list.Add(rectangleF);
            }

            rectangleF = rectangleF2;
            num2 = LineOf[i];
        }

        if (!rectangleF.IsEmpty)
        {
            list.Add(rectangleF);
        }

        return list;
    }

    public (int Start, int Length) WordAt(int index)
    {
        if (Text.Length == 0)
        {
            return (Start: 0, Length: 0);
        }

        index = Math.Clamp(index, 0, Text.Length - 1);
        if (!W(Text[index]) && index > 0 && W(Text[index - 1]))
        {
            index--;
        }

        if (!W(Text[index]))
        {
            return (Start: index, Length: 1);
        }

        int num = index;
        int i = index;
        while (num > 0 && W(Text[num - 1]))
        {
            num--;
        }

        for (; i < Text.Length - 1 && W(Text[i + 1]); i++)
        {
        }

        return (Start: num, Length: i - num + 1);
        static bool W(char c)
        {
            bool flag = char.IsLetterOrDigit(c);
            bool flag2 = flag;
            if (!flag2)
            {
                bool flag3;
                switch (c)
                {
                    case '\'':
                    case '-':
                    case '_':
                    case '’':
                        flag3 = true;
                        break;
                    default:
                        flag3 = false;
                        break;
                }

                flag2 = flag3;
            }

            return flag2;
        }
    }
}
