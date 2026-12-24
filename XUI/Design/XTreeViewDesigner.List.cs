using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XTreeViewDesigner
{
    private sealed class List(IComponent c, XTreeViewDesigner d) : XActionList(c)
    {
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

        public bool LabelEdit
        {
            get => Get<bool>(nameof(LabelEdit));
            set => Set(nameof(LabelEdit), value);
        }

        public bool AllowDrag
        {
            get => Get<bool>(nameof(AllowDrag));
            set => Set(nameof(AllowDrag), value);
        }

        public bool ShowIndentGuides
        {
            get => Get<bool>(nameof(ShowIndentGuides));
            set => Set(nameof(ShowIndentGuides), value);
        }

        public bool FullRowSelect
        {
            get => Get<bool>(nameof(FullRowSelect));
            set => Set(nameof(FullRowSelect), value);
        }

        public int RowHeight
        {
            get => Get<int>(nameof(RowHeight));
            set => Set(nameof(RowHeight), value);
        }

        public void EditNodes()
        {
            d.EditNodes();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Nodes"),
                M("EditNodes", "Edit nodes…", "Nodes"),
                new DesignerActionHeaderItem("Behavior"),
                P(nameof(CheckBoxes), "Check boxes", "Behavior"),
                P(nameof(MultiSelect), "Multi-select", "Behavior"),
                P(nameof(LabelEdit), "Rename (F2)", "Behavior"),
                P(nameof(AllowDrag), "Drag to reorder", "Behavior"),
                P(nameof(ShowIndentGuides), "Indent guides"),
                P(nameof(FullRowSelect), "Full-row select"),
                P(nameof(RowHeight), "Row height")
            };
        }
    }
}
