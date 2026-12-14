using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XCheckControlDesigner : ControlDesigner
{
    public override SelectionRules SelectionRules => (Control.GetType().GetProperty("AutoSize")?.GetValue(Control) as bool? == true)
        ? (SelectionRules.Moveable | SelectionRules.Visible)
        : base.SelectionRules;

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component));
}
