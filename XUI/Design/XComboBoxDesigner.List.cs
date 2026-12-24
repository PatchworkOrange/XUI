using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XComboBoxDesigner
{
    private sealed class List : XActionList
    {
        public XUI.Drawing.CornerShape CornerShape
        {
            get => Get<XUI.Drawing.CornerShape>(nameof(CornerShape));
            set => Set(nameof(CornerShape), value);
        }

        public int CornerRadius
        {
            get => Get<int>(nameof(CornerRadius));
            set => Set(nameof(CornerRadius), value);
        }

        public int ItemHeight
        {
            get => Get<int>(nameof(ItemHeight));
            set => Set(nameof(ItemHeight), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(CornerShape), "Corner shape"),
                P(nameof(CornerRadius), "Corner radius"),
                P(nameof(ItemHeight), "Item height")
            };
        }
    }
}
