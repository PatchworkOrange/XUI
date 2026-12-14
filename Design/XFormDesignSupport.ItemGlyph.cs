using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Windows.Forms.Design;
using System.Windows.Forms.Design.Behavior;
using XUI.Forms;

namespace XUI.Design;

internal sealed partial class XFormDesignSupport
{
    private sealed class ItemGlyph(XFormDesignSupport owner, XTitleBarItem item, Rectangle bounds) : Glyph(new ItemBehavior(owner, item))
    {
        public XTitleBarItem Item => item;

        public override Rectangle Bounds => bounds;

        public override Cursor? GetHitTest(Point p)
        {
            return bounds.Contains(p) ? Cursors.Default : null;
        }

        public override void Paint(PaintEventArgs pe)
        {
            if (!owner.IsSelected(item))
            {
                return;
            }

            using Pen pen = new Pen(SystemColors.Highlight, 1.5f)
            {
                DashStyle = DashStyle.Dash
            };
            pe.Graphics.DrawRectangle(pen, Rectangle.Inflate(bounds, 1, 1));
        }
    }
}
