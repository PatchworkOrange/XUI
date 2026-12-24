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
            get => Get<bool>(nameof(Compact));
            set => Set(nameof(Compact), value);
        }

        public bool ShowSearch
        {
            get => Get<bool>(nameof(ShowSearch));
            set => Set(nameof(ShowSearch), value);
        }

        public bool ShowHamburger
        {
            get => Get<bool>(nameof(ShowHamburger));
            set => Set(nameof(ShowHamburger), value);
        }

        public bool AllowMultipleExpanded
        {
            get => Get<bool>(nameof(AllowMultipleExpanded));
            set => Set(nameof(AllowMultipleExpanded), value);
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
                P(nameof(Compact), "Compact (icons only)", "Behavior"),
                P(nameof(ShowSearch), "Search box", "Behavior"),
                P(nameof(ShowHamburger), "Hamburger button", "Behavior"),
                P(nameof(AllowMultipleExpanded), "Allow multiple expanded", "Behavior")
            };
        }
    }
}
