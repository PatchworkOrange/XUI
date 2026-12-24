using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Windows.Forms.Design;
#if XUI_VS_DESIGNER
using Microsoft.DotNet.DesignTools.Designers.Behaviors;
#else
using System.Windows.Forms.Design.Behavior;
#endif
using XUI.Theming;

namespace XUI.Design;

internal sealed partial class XFormDesignSupport
{
    private sealed class AddGlyph(XFormDesignSupport owner, Rectangle bounds) : Glyph(new AddBehavior(owner))
    {
        public override Rectangle Bounds => bounds;

        public override Cursor? GetHitTest(Point p)
        {
            return bounds.Contains(p) ? Cursors.Hand : null;
        }

        public override void Paint(PaintEventArgs pe)
        {
            Graphics graphics = pe.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            XTheme current = ThemeManager.Current;
            using (Pen pen = new Pen(Color.FromArgb(150, current.TitleBarText), 1f)
            {
                DashStyle = DashStyle.Dot
            })
            {
                graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            }

            using Pen pen2 = new Pen(current.TitleBarText, 1.6f);
            int num = bounds.X + bounds.Width / 2;
            int num2 = bounds.Y + bounds.Height / 2;
            int num3 = bounds.Width / 4;
            graphics.DrawLine(pen2, num - num3, num2, num + num3, num2);
            graphics.DrawLine(pen2, num, num2 - num3, num, num2 + num3);
        }
    }
}
