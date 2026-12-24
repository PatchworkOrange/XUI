using System.ComponentModel;
using System.Windows.Forms.Design;
#if XUI_VS_DESIGNER
using Microsoft.DotNet.DesignTools.Designers.Behaviors;
#else
using System.Windows.Forms.Design.Behavior;
#endif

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
