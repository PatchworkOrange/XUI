using System.ComponentModel;
using System.Windows.Forms.Design;
using System.Windows.Forms.Design.Behavior;

namespace XUI.Design;

internal sealed partial class XFormDesignSupport
{
    private sealed class AddBehavior(XFormDesignSupport owner) : Behavior
    {
        public override bool OnMouseDown(Glyph? g, MouseButtons button, Point mouseLoc)
        {
            if (g != null)
            {
                owner.ShowAddMenuAt(g.Bounds);
            }

            return true;
        }
    }
}
