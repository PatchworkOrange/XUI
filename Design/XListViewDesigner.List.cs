using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Design;
using System.Windows.Forms.Design;
using XUI.Navigation;

namespace XUI.Design;

public partial class XListViewDesigner
{
    private sealed class List(IComponent c, XListViewDesigner d) : XActionList(c)
    {
        public ListViewMode View
        {
            get
            {
                return Get<ListViewMode>("View");
            }
            set
            {
                Set("View", value);
            }
        }

        public bool ShowGroups
        {
            get
            {
                return Get<bool>("ShowGroups");
            }
            set
            {
                Set("ShowGroups", value);
            }
        }

        public bool CheckBoxes
        {
            get
            {
                return Get<bool>("CheckBoxes");
            }
            set
            {
                Set("CheckBoxes", value);
            }
        }

        public bool MultiSelect
        {
            get
            {
                return Get<bool>("MultiSelect");
            }
            set
            {
                Set("MultiSelect", value);
            }
        }

        public int TileWidth
        {
            get
            {
                return Get<int>("TileWidth");
            }
            set
            {
                Set("TileWidth", value);
            }
        }

        public int IconSize
        {
            get
            {
                return Get<int>("IconSize");
            }
            set
            {
                Set("IconSize", value);
            }
        }

        [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(UITypeEditor))]
        public XListColumnCollection Columns => ((XListView)Component).Columns;

        public void EditItems()
        {
            d.EditItems();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Items"),
                M("EditItems", "Edit items…", "Items"),
                XActionList.P("Columns", "Columns (Details view)", "Items"),
                new DesignerActionHeaderItem("Appearance"),
                XActionList.P("View", "View"),
                XActionList.P("ShowGroups", "Show groups"),
                XActionList.P("IconSize", "Icon size"),
                XActionList.P("TileWidth", "Tile width"),
                new DesignerActionHeaderItem("Behavior"),
                XActionList.P("CheckBoxes", "Check boxes", "Behavior"),
                XActionList.P("MultiSelect", "Multi-select", "Behavior")
            };
        }
    }
}
