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

        public bool LabelEdit
        {
            get
            {
                return Get<bool>("LabelEdit");
            }
            set
            {
                Set("LabelEdit", value);
            }
        }

        public bool AllowDrag
        {
            get
            {
                return Get<bool>("AllowDrag");
            }
            set
            {
                Set("AllowDrag", value);
            }
        }

        public bool ShowIndentGuides
        {
            get
            {
                return Get<bool>("ShowIndentGuides");
            }
            set
            {
                Set("ShowIndentGuides", value);
            }
        }

        public bool FullRowSelect
        {
            get
            {
                return Get<bool>("FullRowSelect");
            }
            set
            {
                Set("FullRowSelect", value);
            }
        }

        public int RowHeight
        {
            get
            {
                return Get<int>("RowHeight");
            }
            set
            {
                Set("RowHeight", value);
            }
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
                XActionList.P("CheckBoxes", "Check boxes", "Behavior"),
                XActionList.P("MultiSelect", "Multi-select", "Behavior"),
                XActionList.P("LabelEdit", "Rename (F2)", "Behavior"),
                XActionList.P("AllowDrag", "Drag to reorder", "Behavior"),
                XActionList.P("ShowIndentGuides", "Indent guides"),
                XActionList.P("FullRowSelect", "Full-row select"),
                XActionList.P("RowHeight", "Row height")
            };
        }
    }
}
