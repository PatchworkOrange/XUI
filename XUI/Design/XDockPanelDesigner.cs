using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Docking;

namespace XUI.Design;

public partial class XDockPanelDesigner : ParentControlDesigner
{
    private XDockPanel Dock => (XDockPanel)Control;

    public override AssociatedComponentCollection AssociatedComponents => Dock.Panes.Cast<IComponent>().ToList();

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    protected override bool GetHitTest(Point point)
    {
        return Dock.IsDesignerHit(Dock.PointToClient(point));
    }

    public override bool CanParent(Control control)
    {
        return control is XDockPane;
    }

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        AddPane("Solution Explorer", DockState.DockLeft, "E8B7");
        AddPane("Properties", DockState.DockRight, "E713");
        AddPane("Output", DockState.DockBottom, "E756");
        AddPane("Document1", DockState.Document, "E8A5");
    }

    internal void AddPane(string? text, DockState state, string glyph)
    {
        DesignerHelpers.CreateComponent(Component.Site, "Add dock pane", (IDesignerHost host) =>
        {
            XDockPane pane = (XDockPane)host.CreateComponent(typeof(XDockPane));
            DesignerHelpers.ChangeControls(Component.Site, Dock, () =>
            {
                Dock.Controls.Add(pane);
            });
            DesignerHelpers.SetProp(pane, "Text", text ?? pane.Name);
            DesignerHelpers.SetProp(pane, "Glyph", glyph);
            DesignerHelpers.SetProp(pane, "DockOrder", Enumerable.Count(Dock.Panes, (XDockPane p) => p.DockState == state));
            DesignerHelpers.SetProp(pane, "DockState", state);
            return pane;
        });
    }
}
