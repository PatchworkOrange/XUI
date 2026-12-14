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
            get
            {
                return Get<int>("ItemSpacing");
            }
            set
            {
                Set("ItemSpacing", value);
            }
        }

        public int LabelWidth
        {
            get
            {
                return Get<int>("LabelWidth");
            }
            set
            {
                Set("LabelWidth", value);
            }
        }

        public string LabelSuffix
        {
            get
            {
                return Get<string>("LabelSuffix");
            }
            set
            {
                Set("LabelSuffix", value);
            }
        }

        public LayoutLabelPosition DefaultLabelPosition
        {
            get
            {
                return Get<LayoutLabelPosition>("DefaultLabelPosition");
            }
            set
            {
                Set("DefaultLabelPosition", value);
            }
        }

        public bool AutoTabOrder
        {
            get
            {
                return Get<bool>("AutoTabOrder");
            }
            set
            {
                Set("AutoTabOrder", value);
            }
        }

        public bool AllowCustomization
        {
            get
            {
                return Get<bool>("AllowCustomization");
            }
            set
            {
                Set("AllowCustomization", value);
            }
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
                XActionList.P("ItemSpacing", "Item spacing", "Layout"),
                XActionList.P("LabelWidth", "Label width (0 = auto)", "Layout"),
                XActionList.P("DefaultLabelPosition", "Label position for new items", "Layout"),
                XActionList.P("LabelSuffix", "Label suffix"),
                XActionList.P("AutoTabOrder", "Tab order follows the layout", "Behavior"),
                XActionList.P("AllowCustomization", "Users can customize", "Behavior")
            };
        }
    }
}
