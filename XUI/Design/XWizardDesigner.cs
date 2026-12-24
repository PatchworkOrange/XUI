using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Navigation;

namespace XUI.Design;

public partial class XWizardDesigner : ParentControlDesigner
{
    private XWizard Wizard => (XWizard)Control;

    public override AssociatedComponentCollection AssociatedComponents => Wizard.Pages.Cast<IComponent>().ToList();

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    protected override bool GetHitTest(Point point)
    {
        return Wizard.IsDesignInteractive(point);
    }

    public override bool CanParent(Control control)
    {
        return control is XWizardPage;
    }

    public override void Initialize(IComponent component)
    {
        base.Initialize(component);
        Wizard.SelectedPageChanged += (object? _, EventArgs _) =>
        {
            XWizardPage? selectedPage = Wizard.SelectedPage;
            if (selectedPage != null && GetService(typeof(ISelectionService)) is ISelectionService selectionService)
            {
                selectionService.SetSelectedComponents(new XWizardPage[1] { selectedPage });
            }
        };
    }

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        AddPage("Welcome", "Start here");
        AddPage("Options", "Choose what to install");
        AddPage("Finish", "Review and confirm");
        if (Wizard.Pages.Count > 0)
        {
            Wizard.SelectPage(Wizard.Pages[0]);
        }
    }

    internal void AddPage(string? title, string description)
    {
        DesignerHelpers.CreateComponent(Component.Site, "Add wizard page", (IDesignerHost host) =>
        {
            XWizardPage page = (XWizardPage)host.CreateComponent(typeof(XWizardPage));
            DesignerHelpers.ChangeControls(Component.Site, Wizard, () =>
            {
                Wizard.Controls.Add(page);
                Wizard.Controls.SetChildIndex(page, 0);
            });
            DesignerHelpers.SetProp(page, "Text", title ?? page.Name);
            if (description.Length > 0)
            {
                DesignerHelpers.SetProp(page, "Description", description);
            }

            Wizard.SelectPage(page);
            return page;
        });
    }

    internal void RemoveSelected()
    {
        XWizardPage? selectedPage = Wizard.SelectedPage;
        if (selectedPage == null)
        {
            return;
        }

        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Remove wizard page");
        designerHost.DestroyComponent(selectedPage);
        designerTransaction.Commit();
    }
}
