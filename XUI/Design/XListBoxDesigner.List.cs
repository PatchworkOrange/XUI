using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XListBoxDesigner
{
    private sealed class List : XActionList
    {
        [Editor(typeof(XListItemsEditor), typeof(UITypeEditor))]
        public XListBoxItemCollection Items => Target<XListBox>().Items;

        public ListSelectionMode SelectionMode
        {
            get => Get<ListSelectionMode>(nameof(SelectionMode));
            set => Set(nameof(SelectionMode), value);
        }

        public int ItemHeight
        {
            get => Get<int>(nameof(ItemHeight));
            set => Set(nameof(ItemHeight), value);
        }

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

        public bool HotTracking
        {
            get => Get<bool>(nameof(HotTracking));
            set => Set(nameof(HotTracking), value);
        }

        public DrawMode DrawMode
        {
            get => Get<DrawMode>(nameof(DrawMode));
            set => Set(nameof(DrawMode), value);
        }

        public string DisplayMember
        {
            get => Get<string>(nameof(DisplayMember));
            set => Set(nameof(DisplayMember), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Items"),
                XActionList.P("Items", "Edit items…", "Items"),
                P(nameof(DisplayMember), "Display member", "Items"),
                new DesignerActionHeaderItem("Appearance"),
                P(nameof(SelectionMode), "Selection mode"),
                P(nameof(ItemHeight), "Item height"),
                P(nameof(CornerShape), "Corner shape"),
                P(nameof(CornerRadius), "Corner radius"),
                P(nameof(HotTracking), "Hot tracking"),
                P(nameof(DrawMode), "Draw mode")
            };
        }
    }
}
