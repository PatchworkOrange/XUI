using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XAccordionDesigner
{
    private sealed class List(IComponent c, XAccordionDesigner d) : XActionList(c)
    {
        public bool Compact
        {
            get
            {
                return Get<bool>("Compact");
            }
            set
            {
                Set("Compact", value);
            }
        }

        public bool ShowSearch
        {
            get
            {
                return Get<bool>("ShowSearch");
            }
            set
            {
                Set("ShowSearch", value);
            }
        }

        public bool ShowHamburger
        {
            get
            {
                return Get<bool>("ShowHamburger");
            }
            set
            {
                Set("ShowHamburger", value);
            }
        }

        public bool AllowMultipleExpanded
        {
            get
            {
                return Get<bool>("AllowMultipleExpanded");
            }
            set
            {
                Set("AllowMultipleExpanded", value);
            }
        }

        public void EditItems()
        {
            d.EditItems();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Groups & items"),
                M("EditItems", "Edit items…", "Groups & items"),
                new DesignerActionHeaderItem("Behavior"),
                XActionList.P("Compact", "Compact (icons only)", "Behavior"),
                XActionList.P("ShowSearch", "Search box", "Behavior"),
                XActionList.P("ShowHamburger", "Hamburger button", "Behavior"),
                XActionList.P("AllowMultipleExpanded", "Allow multiple expanded", "Behavior")
            };
        }
    }
}
