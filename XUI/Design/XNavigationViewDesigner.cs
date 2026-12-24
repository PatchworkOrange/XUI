using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Navigation;

namespace XUI.Design;

public partial class XNavigationViewDesigner : ParentControlDesigner
{
    private XNavigationView Nav => (XNavigationView)Control;

    public override AssociatedComponentCollection AssociatedComponents => Nav.Pages.Cast<IComponent>().ToList();

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    protected override bool GetHitTest(Point point)
    {
        return Nav.HitElement(Nav.PointToClient(point)) != null;
    }

    public override bool CanParent(Control control)
    {
        return control is XNavPage;
    }

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        AddPage("Home", "E80F", footer: false);
        AddPage("Documents", "E8A5", footer: false);
        AddPage("Settings", "E713", footer: true);
    }

    internal void AddPage(string? text, string glyph, bool footer)
    {
        DesignerHelpers.CreateComponent(Component.Site, "Add navigation page", (IDesignerHost host) =>
        {
            XNavPage page = (XNavPage)host.CreateComponent(typeof(XNavPage));
            DesignerHelpers.ChangeControls(Component.Site, Nav, () =>
            {
                Nav.Controls.Add(page);
                Nav.Controls.SetChildIndex(page, 0);
            });
            DesignerHelpers.SetProp(page, "Text", text ?? page.Name);
            DesignerHelpers.SetProp(page, "Glyph", glyph);
            if (footer)
            {
                DesignerHelpers.SetProp(page, "IsFooter", true);
            }

            Nav.SelectPage(page);
            return page;
        });
    }

    internal void RemoveSelected()
    {
        XNavPage? selectedPage = Nav.SelectedPage;
        if (selectedPage == null)
        {
            return;
        }

        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Remove navigation page");
        designerHost.DestroyComponent(selectedPage);
        designerTransaction.Commit();
    }
}
