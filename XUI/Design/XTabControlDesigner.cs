using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XTabControlDesigner : ParentControlDesigner
{
    private XTabControl Tabs => (XTabControl)Control;

    public override AssociatedComponentCollection AssociatedComponents => Tabs.TabPages.Cast<IComponent>().ToList();

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        AddTab();
        AddTab();
    }

    protected override bool GetHitTest(Point point)
    {
        return Tabs.IsOverHeaderItem(Tabs.PointToClient(point));
    }

    public override bool CanParent(Control control)
    {
        return control is XTabPage;
    }

    internal void AddTab()
    {
        DesignerHelpers.CreateComponent(Component.Site, "Add tab", (IDesignerHost host) =>
        {
            XTabPage page = (XTabPage)host.CreateComponent(typeof(XTabPage));
            page.Text = page.Name;
            DesignerHelpers.ChangeControls(Component.Site, Tabs, () =>
            {
                Tabs.Controls.Add(page);
                Tabs.Controls.SetChildIndex(page, 0);
            });
            Tabs.SelectPage(page);
            return page;
        });
    }

    internal void RemoveTab()
    {
        XTabPage? selectedTab = Tabs.SelectedTab;
        if (selectedTab == null)
        {
            return;
        }

        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Remove tab");
        designerHost.DestroyComponent(selectedTab);
        designerTransaction.Commit();
    }
}
