using System.Drawing.Drawing2D;

namespace XUI.Drawing;

public static class ShapePath
{
    public static GraphicsPath Create(RectangleF r, float radius, CornerShape shape)
    {
        if (r.Width <= 0 || r.Height <= 0)
        {
            return new GraphicsPath();
        }

        float d = Math.Max(0, Math.Min(radius, Math.Min(r.Width, r.Height) / 2f));
        var p = new GraphicsPath();
        if (d <= 0 || shape == CornerShape.Rectangle)
        {
            p.AddRectangle(r);
            return p;
        }

        bool tl = shape is CornerShape.Rounded
            or CornerShape.Cut
            or CornerShape.CutTopLeftBottomRight
            or CornerShape.CutTop
            or CornerShape.CutLeft;
        bool tr = shape is CornerShape.Rounded
            or CornerShape.Cut
            or CornerShape.CutTopRightBottomLeft
            or CornerShape.CutTop
            or CornerShape.CutRight;
        bool br = shape is CornerShape.Rounded
            or CornerShape.Cut
            or CornerShape.CutTopLeftBottomRight
            or CornerShape.CutBottom
            or CornerShape.CutRight;
        bool bl = shape is CornerShape.Rounded
            or CornerShape.Cut
            or CornerShape.CutTopRightBottomLeft
            or CornerShape.CutBottom
            or CornerShape.CutLeft;

        bool round = shape == CornerShape.Rounded;

        PointF tl1 = new(r.Left + (tl ? d : 0), r.Top);
        PointF tr0 = new(r.Right - (tr ? d : 0), r.Top);
        PointF tr1 = new(r.Right, r.Top + (tr ? d : 0));
        PointF br0 = new(r.Right, r.Bottom - (br ? d : 0));
        PointF br1 = new(r.Right - (br ? d : 0), r.Bottom);
        PointF bl0 = new(r.Left + (bl ? d : 0), r.Bottom);
        PointF bl1 = new(r.Left, r.Bottom - (bl ? d : 0));
        PointF tl0 = new(r.Left, r.Top + (tl ? d : 0));

        p.StartFigure();
        if (tl && round)
        {
            p.AddArc(r.Left, r.Top, d * 2, d * 2, 180, 90);
        }
        else
        {
            p.AddLine(tl0, tl1);
        }

        if (tr && round)
        {
            p.AddArc(r.Right - d * 2, r.Top, d * 2, d * 2, 270, 90);
        }
        else
        {
            p.AddLine(tr0, tr1);
        }

        if (br && round)
        {
            p.AddArc(r.Right - d * 2, r.Bottom - d * 2, d * 2, d * 2, 0, 90);
        }
        else
        {
            p.AddLine(br0, br1);
        }

        if (bl && round)
        {
            p.AddArc(r.Left, r.Bottom - d * 2, d * 2, d * 2, 90, 90);
        }
        else
        {
            p.AddLine(bl0, bl1);
        }

        p.CloseFigure();
        return p;
    }
}
