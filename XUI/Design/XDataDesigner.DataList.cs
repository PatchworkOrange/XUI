using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public abstract partial class XDataDesigner
{
    private sealed class DataList(IComponent c, XDataDesigner d) : XActionList(c)
    {
        public void EditData()
        {
            d.Edit();
        }

        public void LoadData()
        {
            d.Load();
        }

        public void ClearData()
        {
            d.Clear();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                M("EditData", d.EditVerb, "Content"),
                M("LoadData", "Load from file…", "Content"),
                M("ClearData", "Clear content", "Content", verb: false)
            };
        }
    }
}
