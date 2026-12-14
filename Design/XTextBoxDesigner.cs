using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XTextBoxDesigner : ControlDesigner
{
    public override SelectionRules SelectionRules
    {
        get
        {
            SelectionRules selectionRules = base.SelectionRules;
            if (Control is XTextBox { Multiline: false })
            {
                selectionRules &= ~(SelectionRules.TopSizeable | SelectionRules.BottomSizeable);
            }

            return selectionRules;
        }
    }

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component));
}
