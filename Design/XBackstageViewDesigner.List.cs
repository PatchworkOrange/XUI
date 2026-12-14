using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Ribbon;

namespace XUI.Design;

public partial class XBackstageViewDesigner
{
    private sealed class List(IComponent c, XBackstageViewDesigner d) : XActionList(c)
    {
        public int PaneWidth
        {
            get
            {
                return Get<int>("PaneWidth");
            }
            set
            {
                Set("PaneWidth", value);
            }
        }

        public string BackText
        {
            get
            {
                return Get<string>("BackText");
            }
            set
            {
                Set("BackText", value);
            }
        }

        public void AddTab()
        {
            d.Add(null, "", BackstageItemKind.Tab, footer: false);
        }

        public void AddCommand()
        {
            d.Add(null, "", BackstageItemKind.Command, footer: false);
        }

        public void AddSeparator()
        {
            d.Add("Separator", "", BackstageItemKind.Separator, footer: false);
        }

        public void RemoveTab()
        {
            d.RemoveSelected();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                M("AddTab", "Add tab"),
                M("AddCommand", "Add command"),
                M("AddSeparator", "Add separator"),
                M("RemoveTab", "Remove selected tab"),
                new DesignerActionTextItem(
                    "Click an entry in the pane to select it. At run time the view fills the window when the ribbon's File button opens it.",
                    "Actions"),
                XActionList.P("PaneWidth", "Pane width", "Layout"),
                XActionList.P("BackText", "Back button text", "Layout")
            };
        }
    }
}
