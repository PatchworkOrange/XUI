using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Ribbon;

namespace XUI.Design;

public partial class XRibbonDesigner : ControlDesigner
{
    private XRibbon Ribbon => (XRibbon)Control;

    public override SelectionRules SelectionRules => SelectionRules.Locked | SelectionRules.Visible;

    public override AssociatedComponentCollection AssociatedComponents
    {
        get
        {
            List<IComponent> list = [];
            foreach (XRibbonPage page in Ribbon.Pages)
            {
                list.Add(page);
                foreach (XRibbonGroup group in page.Groups)
                {
                    list.Add(group);
                    list.AddRange(group.Items);
                }
            }

            return list;
        }
    }

    private IDesignerHost RibbonHost => GetService(typeof(IDesignerHost)) as IDesignerHost
        ?? throw new InvalidOperationException("The ribbon must be attached to a designer host.");

    public override DesignerActionListCollection ActionLists => new DesignerActionListCollection
    {
        new List(Component, this)
    };

    protected override bool GetHitTest(Point point)
    {
        return Ribbon.HitTestElement(Ribbon.PointToClient(point)) != null;
    }

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        XRibbonPage page = AddPage("Home");
        XRibbonGroup xRibbonGroup = AddGroup(page, "Clipboard");
        AddItem(xRibbonGroup, "Paste", RibbonItemSize.Large, RibbonItemStyle.Button);
        AddItem(xRibbonGroup, "Cut", RibbonItemSize.Small, RibbonItemStyle.Button);
        AddItem(xRibbonGroup, "Copy", RibbonItemSize.Small, RibbonItemStyle.Button);
    }

    internal XRibbonPage AddPage(string? text = null)
    {
        return DesignerHelpers.CreateComponent(Component.Site, "Add ribbon page", (IDesignerHost host) =>
        {
            XRibbonPage xRibbonPage = (XRibbonPage)host.CreateComponent(typeof(XRibbonPage));
            DesignerHelpers.SetProp(xRibbonPage, "Text", text ?? xRibbonPage.Site?.Name ?? "Page");
            DesignerHelpers.SetProp(xRibbonPage, "Ribbon", Ribbon);
            DesignerHelpers.SetProp(Ribbon, "SelectedPage", xRibbonPage);
            return xRibbonPage;
        });
    }

    internal XRibbonGroup AddGroup(XRibbonPage? page = null, string? text = null)
    {
        if (page == null)
        {
            page = Ribbon.SelectedPage ?? AddPage();
        }

        return DesignerHelpers.CreateComponent(Component.Site, "Add ribbon group", (IDesignerHost host) =>
        {
            XRibbonGroup xRibbonGroup = (XRibbonGroup)host.CreateComponent(typeof(XRibbonGroup));
            DesignerHelpers.SetProp(xRibbonGroup, "Text", text ?? xRibbonGroup.Site?.Name ?? "Group");
            DesignerHelpers.SetProp(xRibbonGroup, "Page", page);
            return xRibbonGroup;
        });
    }

    internal XRibbonItem AddItem(XRibbonGroup? group, string? text, RibbonItemSize size, RibbonItemStyle style)
    {
        if (group == null)
        {
            group = Ribbon.SelectedPage?.Groups.LastOrDefault() ?? AddGroup();
        }

        XRibbonItem xRibbonItem = DesignerHelpers.CreateComponent(Component.Site, "Add ribbon item", (IDesignerHost host) =>
        {
            XRibbonItem xRibbonItem2 = (XRibbonItem)host.CreateComponent(typeof(XRibbonItem));
            if (style != RibbonItemStyle.Separator)
            {
                DesignerHelpers.SetProp(xRibbonItem2, "Text", text ?? xRibbonItem2.Site?.Name ?? "Item");
            }

            DesignerHelpers.SetProp(xRibbonItem2, "Size", size);
            DesignerHelpers.SetProp(xRibbonItem2, "Style", style);
            DesignerHelpers.SetProp(xRibbonItem2, "Group", group);
            return xRibbonItem2;
        });
        if (GetService(typeof(ISelectionService)) is ISelectionService selectionService)
        {
            selectionService.SetSelectedComponents(new XRibbonItem[1] { xRibbonItem });
        }

        return xRibbonItem;
    }

    internal XRibbonGallery AddGallery()
    {
        XRibbonGroup group = Ribbon.SelectedPage?.Groups.LastOrDefault() ?? AddGroup();
        XRibbonGallery xRibbonGallery = DesignerHelpers.CreateComponent(Component.Site, "Add ribbon gallery", (IDesignerHost host) =>
        {
            XRibbonGallery xRibbonGallery2 = (XRibbonGallery)host.CreateComponent(typeof(XRibbonGallery));
            DesignerHelpers.SetProp(xRibbonGallery2, "Text", xRibbonGallery2.Site?.Name ?? "Gallery");
            (string, string)[] array = new (string, string)[4]
            {
                ("Style 1", "\ue790"),
                ("Style 2", "\ue771"),
                ("Style 3", "\ue8d2"),
                ("Style 4", "\ue734")
            };
            for (int i = 0; i < array.Length; i++)
            {
                var (caption, glyph) = array[i];
                xRibbonGallery2.Items.Add(new RibbonGalleryItem(caption)
                {
                    Glyph = glyph
                });
            }

            DesignerHelpers.SetProp(xRibbonGallery2, "Group", group);
            return xRibbonGallery2;
        });
        if (GetService(typeof(ISelectionService)) is ISelectionService selectionService)
        {
            selectionService.SetSelectedComponents(new XRibbonGallery[1] { xRibbonGallery });
        }

        return xRibbonGallery;
    }

    internal T AddSpecial<T>(string label, Action<T>? setup = null) where T : XRibbonItem
    {
        XRibbonGroup group = Ribbon.SelectedPage?.Groups.LastOrDefault() ?? AddGroup();
        T val = DesignerHelpers.CreateComponent(Component.Site, "Add " + label, (IDesignerHost host) =>
        {
            T val2 = (T)host.CreateComponent(typeof(T));
            DesignerHelpers.SetProp(val2, "Text", label);
            setup?.Invoke(val2);
            DesignerHelpers.SetProp(val2, "Group", group);
            return val2;
        });
        if (GetService(typeof(ISelectionService)) is ISelectionService selectionService)
        {
            selectionService.SetSelectedComponents(new T[1] { val });
        }

        return val;
    }

    internal void RemoveSelectedPage()
    {
        XRibbonPage? selectedPage = Ribbon.SelectedPage;
        if (selectedPage == null)
        {
            return;
        }

        using DesignerTransaction designerTransaction = RibbonHost.CreateTransaction("Remove ribbon page");
        foreach (XRibbonGroup item in selectedPage.Groups.ToList())
        {
            foreach (XRibbonItem item2 in item.Items.ToList())
            {
                RibbonHost.DestroyComponent(item2);
            }

            RibbonHost.DestroyComponent(item);
        }

        RibbonHost.DestroyComponent(selectedPage);
        designerTransaction.Commit();
    }
}
