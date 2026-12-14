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
        public XListBoxItemCollection Items => ((XListBox)Component).Items;

        public ListSelectionMode SelectionMode
        {
            get
            {
                return Get<ListSelectionMode>("SelectionMode");
            }
            set
            {
                Set("SelectionMode", value);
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

        public bool HotTracking
        {
            get
            {
                return Get<bool>("HotTracking");
            }
            set
            {
                Set("HotTracking", value);
            }
        }

        public DrawMode DrawMode
        {
            get
            {
                return Get<DrawMode>("DrawMode");
            }
            set
            {
                Set("DrawMode", value);
            }
        }

        public string DisplayMember
        {
            get
            {
                return Get<string>("DisplayMember");
            }
            set
            {
                Set("DisplayMember", value);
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
                new DesignerActionHeaderItem("Items"),
                XActionList.P("Items", "Edit items…", "Items"),
                XActionList.P("DisplayMember", "Display member", "Items"),
                new DesignerActionHeaderItem("Appearance"),
                XActionList.P("SelectionMode", "Selection mode"),
                XActionList.P("ItemHeight", "Item height"),
                XActionList.P("CornerRadius", "Corner radius"),
                XActionList.P("HotTracking", "Hot tracking"),
                XActionList.P("DrawMode", "Draw mode")
            };
        }
    }
}
