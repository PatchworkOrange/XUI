using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XComboBoxDesigner
{
    private sealed class List : XActionList
    {
        public int CornerRadius
        {
            get
            {
                return Get<int>("CornerRadius");
            }
            set
            {
                Set("CornerRadius", value);
            }
        }

        public int ItemHeight
        {
            get
            {
                return Get<int>("ItemHeight");
            }
            set
            {
                Set("ItemHeight", value);
            }
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                XActionList.P("CornerRadius", "Corner radius"),
                XActionList.P("ItemHeight", "Item height")
            };
        }
    }
}
