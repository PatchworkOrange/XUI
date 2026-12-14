using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XTabPageDesigner
{
    private sealed class List(IComponent c, XTabPageDesigner designer) : XActionList(c)
    {
        private XTabPage Page => (XTabPage)Component;

        public string Text
        {
            get
            {
                return Get<string>("Text");
            }
            set
            {
                Set("Text", value);
            }
        }

        public Image? Image
        {
            get
            {
                return Get<Image>("Image");
            }
            set
            {
                Set("Image", value);
            }
        }

        public bool ShowCloseButton
        {
            get
            {
                return Get<bool>("ShowCloseButton");
            }
            set
            {
                Set("ShowCloseButton", value);
            }
        }

        public Color TabAccentColor
        {
            get
            {
                return Get<Color>("TabAccentColor");
            }
            set
            {
                Set("TabAccentColor", value);
            }
        }

        public void SelectThisPage()
        {
            Page.SelectTab();
        }

        public void AddPage()
        {
            Control parent = Page.Parent;
            if (parent == null)
            {
                return;
            }

            DesignerHelpers.CreateComponent(designer.Component.Site, "Add page", (IDesignerHost host) =>
            {
                XTabPage page = (XTabPage)host.CreateComponent(typeof(XTabPage));
                page.Text = page.Name;
                DesignerHelpers.ChangeControls(designer.Component.Site, parent, () =>
                {
                    parent.Controls.Add(page);
                    parent.Controls.SetChildIndex(page, 0);
                });
                Page.SelectTab();
                return page;
            });
        }

        public void MoveLeft()
        {
            Move(1);
        }

        public void MoveRight()
        {
            Move(-1);
        }

        private void Move(int delta)
        {
            Control parent = Page.Parent;
            if (parent == null)
            {
                return;
            }

            int childIndex = parent.Controls.GetChildIndex(Page);
            int target = childIndex + delta;
            if (target >= 0 && target < parent.Controls.Count && parent.Controls[target] is XTabPage)
            {
                DesignerHelpers.ChangeControls(designer.Component.Site, parent, () =>
                {
                    parent.Controls.SetChildIndex(Page, target);
                });
                (parent as IXTabHost)?.OnPageChanged(Page);
            }
        }

        public void RemovePage()
        {
            IDesignerHost designerHost = (IDesignerHost)designer.Component.Site.GetService(typeof(IDesignerHost));
            using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Remove page");
            designerHost.DestroyComponent(Page);
            designerTransaction.Commit();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Page"),
                XActionList.P("Text", "Tab text", "Page"),
                XActionList.P("Image", "Tab image", "Page"),
                XActionList.P("ShowCloseButton", "Close button", "Page"),
                XActionList.P("TabAccentColor", "Accent color", "Page"),
                new DesignerActionHeaderItem("Actions"),
                M("SelectThisPage", "Select this page"),
                M("AddPage", "Add page"),
                M("MoveLeft", "Move left"),
                M("MoveRight", "Move right"),
                M("RemovePage", "Remove this page")
            };
        }
    }
}
