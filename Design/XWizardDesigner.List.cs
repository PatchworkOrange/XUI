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
            get
            {
                return Get<WizardStyle>("Style");
            }
            set
            {
                Set("Style", value);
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

        public bool ShowCancelButton
        {
            get
            {
                return Get<bool>("ShowCancelButton");
            }
            set
            {
                Set("ShowCancelButton", value);
            }
        }

        public bool CloseFormOnFinish
        {
            get
            {
                return Get<bool>("CloseFormOnFinish");
            }
            set
            {
                Set("CloseFormOnFinish", value);
            }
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
                XActionList.P("Style", "Style", "Layout"),
                XActionList.P("ShowPageHeader", "Page header", "Layout"),
                XActionList.P("ShowCancelButton", "Cancel button", "Behavior"),
                XActionList.P("CloseFormOnFinish", "Close form on Finish / Cancel", "Behavior")
            };
        }
    }
}
