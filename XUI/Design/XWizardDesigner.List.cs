using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Navigation;

namespace XUI.Design;

public partial class XWizardDesigner
{
    private sealed class List(IComponent c, XWizardDesigner d) : XActionList(c)
    {
        public WizardStyle Style
        {
            get => Get<WizardStyle>(nameof(Style));
            set => Set(nameof(Style), value);
        }

        public bool ShowPageHeader
        {
            get => Get<bool>(nameof(ShowPageHeader));
            set => Set(nameof(ShowPageHeader), value);
        }

        public bool ShowCancelButton
        {
            get => Get<bool>(nameof(ShowCancelButton));
            set => Set(nameof(ShowCancelButton), value);
        }

        public bool CloseFormOnFinish
        {
            get => Get<bool>(nameof(CloseFormOnFinish));
            set => Set(nameof(CloseFormOnFinish), value);
        }

        public void AddPage()
        {
            d.AddPage(null, "");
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
                M("RemovePage", "Remove current page"),
                new DesignerActionTextItem("Click a step or Back / Next to switch pages.", "Actions"),
                P(nameof(Style), "Style", "Layout"),
                P(nameof(ShowPageHeader), "Page header", "Layout"),
                P(nameof(ShowCancelButton), "Cancel button", "Behavior"),
                P(nameof(CloseFormOnFinish), "Close form on Finish / Cancel", "Behavior")
            };
        }
    }
}
