using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Layout;

namespace XUI.Design;

public partial class XLayoutDesigner
{
    private sealed class List(IComponent c, XLayoutDesigner d) : XActionList(c)
    {
        public int ItemSpacing
        {
            get => Get<int>(nameof(ItemSpacing));
            set => Set(nameof(ItemSpacing), value);
        }

        public int LabelWidth
        {
            get => Get<int>(nameof(LabelWidth));
            set => Set(nameof(LabelWidth), value);
        }

        public string LabelSuffix
        {
            get => Get<string>(nameof(LabelSuffix));
            set => Set(nameof(LabelSuffix), value);
        }

        public LayoutLabelPosition DefaultLabelPosition
        {
            get => Get<LayoutLabelPosition>(nameof(DefaultLabelPosition));
            set => Set(nameof(DefaultLabelPosition), value);
        }

        public bool AutoTabOrder
        {
            get => Get<bool>(nameof(AutoTabOrder));
            set => Set(nameof(AutoTabOrder), value);
        }

        public bool AllowCustomization
        {
            get => Get<bool>(nameof(AllowCustomization));
            set => Set(nameof(AllowCustomization), value);
        }

        public void Customize()
        {
            d.Layout.CustomizationMode = !d.Layout.CustomizationMode;
            RefreshPanel();
        }

        public void AddGroup()
        {
            Change("LayoutXml", () =>
            {
                d.Layout.AddGroup("Group");
            });
        }

        public void AddTabs()
        {
            Change("LayoutXml", () =>
            {
                LayoutTabbedGroup layoutTabbedGroup = d.Layout.Root.AddTabbedGroup();
                layoutTabbedGroup.AddPage("Page 1");
                layoutTabbedGroup.AddPage("Page 2");
            });
        }

        public void ResetLayout()
        {
            Change("LayoutXml", () =>
            {
                List<Control> list = d.Layout.Items.Select((LayoutItem i) => i.Control).ToList();
                d.Layout.RestoreLayout("<Layout><Group Direction=\"Vertical\"/></Layout>");
            });
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Layout"),
                M("Customize", d.Layout.CustomizationMode ? "Done customizing" : "Customize layout…", "Layout"),
                M("AddGroup", "Add group", "Layout"),
                M("AddTabs", "Add tabbed group", "Layout"),
                M("ResetLayout", "Reset to a single column", "Layout"),
                P(nameof(ItemSpacing), "Item spacing", "Layout"),
                P(nameof(LabelWidth), "Label width (0 = auto)", "Layout"),
                P(nameof(DefaultLabelPosition), "Label position for new items", "Layout"),
                P(nameof(LabelSuffix), "Label suffix"),
                P(nameof(AutoTabOrder), "Tab order follows the layout", "Behavior"),
                P(nameof(AllowCustomization), "Users can customize", "Behavior")
            };
        }
    }
}
