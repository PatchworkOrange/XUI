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
            get => Get<NavPaneMode>(nameof(PaneMode));
            set => Set(nameof(PaneMode), value);
        }

        public string PaneTitle
        {
            get => Get<string>(nameof(PaneTitle));
            set => Set(nameof(PaneTitle), value);
        }

        public bool ShowSearch
        {
            get => Get<bool>(nameof(ShowSearch));
            set => Set(nameof(ShowSearch), value);
        }

        public bool ShowBackButton
        {
            get => Get<bool>(nameof(ShowBackButton));
            set => Set(nameof(ShowBackButton), value);
        }

        public bool ShowPageHeader
        {
            get => Get<bool>(nameof(ShowPageHeader));
            set => Set(nameof(ShowPageHeader), value);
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
                P(nameof(PaneMode), "Pane mode", "Layout"),
                P(nameof(PaneTitle), "Pane title"),
                P(nameof(ShowSearch), "Search box", "Behavior"),
                P(nameof(ShowBackButton), "Back button", "Behavior"),
                P(nameof(ShowPageHeader), "Page header")
            };
        }
    }
}
