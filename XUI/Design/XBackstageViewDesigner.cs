using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Ribbon;

namespace XUI.Design;

public partial class XBackstageViewDesigner : ParentControlDesigner
{
    private XBackstageView View => (XBackstageView)Control;

    public override AssociatedComponentCollection AssociatedComponents => View.Tabs.Cast<IComponent>().ToList();

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    protected override bool GetHitTest(Point point)
    {
        return View.RowAt(View.PointToClient(point)) >= 0;
    }

    public override bool CanParent(Control control)
    {
        return control is XBackstageTab;
    }

    public override void Initialize(IComponent component)
    {
        base.Initialize(component);
        View.SelectedTabChanged += (object? _, EventArgs _) =>
        {
            XBackstageTab? selectedTab = View.SelectedTab;
            if (selectedTab != null && GetService(typeof(ISelectionService)) is ISelectionService selectionService)
            {
                selectionService.SetSelectedComponents(new XBackstageTab[1] { selectedTab });
            }
        };
    }

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        Add("Info", "E946", BackstageItemKind.Tab, footer: false);
        Add("New", "E8A5", BackstageItemKind.Tab, footer: false);
        Add("Open", "E8E5", BackstageItemKind.Tab, footer: false);
        Add("Save", "E74E", BackstageItemKind.Command, footer: false);
        Add("Options", "E713", BackstageItemKind.Tab, footer: true);
        Add("Exit", "E7E8", BackstageItemKind.Command, footer: true);
        if (View.Tabs.Count > 0)
        {
            View.SelectedTab = View.Tabs[0];
        }
    }

    internal void Add(string? text, string glyph, BackstageItemKind kind, bool footer)
    {
        DesignerHelpers.CreateComponent(Component.Site, "Add backstage item", (IDesignerHost host) =>
        {
            XBackstageTab tab = (XBackstageTab)host.CreateComponent(typeof(XBackstageTab));
            DesignerHelpers.ChangeControls(Component.Site, View, () =>
            {
                View.Controls.Add(tab);
                View.Controls.SetChildIndex(tab, 0);
            });
            DesignerHelpers.SetProp(tab, "Text", text ?? tab.Name);
            if (glyph.Length > 0)
            {
                DesignerHelpers.SetProp(tab, "Glyph", glyph);
            }

            if (kind != BackstageItemKind.Tab)
            {
                DesignerHelpers.SetProp(tab, "Kind", kind);
            }

            if (footer)
            {
                DesignerHelpers.SetProp(tab, "IsFooter", true);
            }

            if (kind == BackstageItemKind.Tab)
            {
                View.SelectedTab = tab;
            }

            return tab;
        });
    }

    internal void RemoveSelected()
    {
        XBackstageTab? selectedTab = View.SelectedTab;
        if (selectedTab == null)
        {
            return;
        }

        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Remove backstage item");
        designerHost.DestroyComponent(selectedTab);
        designerTransaction.Commit();
    }
}
