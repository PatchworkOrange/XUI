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
            get => Get<ListViewMode>(nameof(View));
            set => Set(nameof(View), value);
        }

        public bool ShowGroups
        {
            get => Get<bool>(nameof(ShowGroups));
            set => Set(nameof(ShowGroups), value);
        }

        public bool CheckBoxes
        {
            get => Get<bool>(nameof(CheckBoxes));
            set => Set(nameof(CheckBoxes), value);
        }

        public bool MultiSelect
        {
            get => Get<bool>(nameof(MultiSelect));
            set => Set(nameof(MultiSelect), value);
        }

        public int TileWidth
        {
            get => Get<int>(nameof(TileWidth));
            set => Set(nameof(TileWidth), value);
        }

        public int IconSize
        {
            get => Get<int>(nameof(IconSize));
            set => Set(nameof(IconSize), value);
        }

        [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(UITypeEditor))]
        public XListColumnCollection Columns => Target<XListView>().Columns;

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
                P(nameof(View), "View"),
                P(nameof(ShowGroups), "Show groups"),
                P(nameof(IconSize), "Icon size"),
                P(nameof(TileWidth), "Tile width"),
                new DesignerActionHeaderItem("Behavior"),
                P(nameof(CheckBoxes), "Check boxes", "Behavior"),
                P(nameof(MultiSelect), "Multi-select", "Behavior")
            };
        }
    }
}
