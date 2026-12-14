using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Navigation;

namespace XUI.Design;

public partial class XNavigationViewDesigner
{
    private sealed class List(IComponent c, XNavigationViewDesigner d) : XActionList(c)
    {
        public NavPaneMode PaneMode
        {
            get
            {
                return Get<NavPaneMode>("PaneMode");
            }
            set
            {
                Set("PaneMode", value);
            }
        }

        public string PaneTitle
        {
            get
            {
                return Get<string>("PaneTitle");
            }
            set
            {
                Set("PaneTitle", value);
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

        public bool ShowBackButton
        {
            get
            {
                return Get<bool>("ShowBackButton");
            }
            set
            {
                Set("ShowBackButton", value);
            }
        }

        public bool ShowPageHeader
        {
            get
            {
                return Get<bool>("ShowPageHeader");
            }
            set
            {
                Set("ShowPageHeader", value);
            }
        }

        public void AddPage()
        {
            d.AddPage(null, "E80F", footer: false);
        }

        public void AddFooterPage()
        {
            d.AddPage(null, "E713", footer: true);
        }

        public void RemovePage()
        {
            d.RemoveSelected();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                M("AddPage", "Add page"),
                M("AddFooterPage", "Add footer page"),
                M("RemovePage", "Remove selected page"),
                new DesignerActionTextItem("Click an item in the pane to select its page.", "Actions"),
                XActionList.P("PaneMode", "Pane mode", "Layout"),
                XActionList.P("PaneTitle", "Pane title"),
                XActionList.P("ShowSearch", "Search box", "Behavior"),
                XActionList.P("ShowBackButton", "Back button", "Behavior"),
                XActionList.P("ShowPageHeader", "Page header")
            };
        }
    }
}
