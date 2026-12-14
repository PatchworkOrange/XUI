using System.ComponentModel;
using System.Windows.Forms.Design;
using System.Windows.Forms.Design.Behavior;
using XUI.Forms;

namespace XUI.Design;

internal sealed partial class XFormDesignSupport
{
    private sealed class ItemBehavior(XFormDesignSupport owner, XTitleBarItem item) : Behavior
    {
        public override bool OnMouseDown(Glyph? g, MouseButtons button, Point mouseLoc)
        {
            owner.Select(item);
            return true;
        }

        public override bool OnMouseDoubleClick(Glyph? g, MouseButtons button, Point mouseLoc)
        {
            if (item.Style != TitleBarItemStyle.Separator)
            {
                owner.ShowCode(item);
            }

            return true;
        }
    }
}
