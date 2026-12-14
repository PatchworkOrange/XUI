using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Docking;

namespace XUI.Design;

public partial class XDockPanelDesigner
{
    private sealed class List(IComponent c, XDockPanelDesigner d) : XActionList(c)
    {
        public int LeftSize
        {
            get
            {
                return Get<int>("LeftSize");
            }
            set
            {
                Set("LeftSize", value);
            }
        }

        public int RightSize
        {
            get
            {
                return Get<int>("RightSize");
            }
            set
            {
                Set("RightSize", value);
            }
        }

        public int BottomSize
        {
            get
            {
                return Get<int>("BottomSize");
            }
            set
            {
                Set("BottomSize", value);
            }
        }

        public void AddLeft()
        {
            d.AddPane(null, DockState.DockLeft, "E8B7");
        }

        public void AddRight()
        {
            d.AddPane(null, DockState.DockRight, "E713");
        }

        public void AddBottom()
        {
            d.AddPane(null, DockState.DockBottom, "E756");
        }

        public void AddDocument()
        {
            d.AddPane(null, DockState.Document, "E8A5");
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                M("AddDocument", "Add document"),
                M("AddLeft", "Add tool window (left)"),
                M("AddRight", "Add tool window (right)"),
                M("AddBottom", "Add tool window (bottom)"),
                new DesignerActionTextItem("Click a tab or caption to select a pane; drag splitters to size regions.", "Actions"),
                XActionList.P("LeftSize", "Left width", "Layout"),
                XActionList.P("RightSize", "Right width", "Layout"),
                XActionList.P("BottomSize", "Bottom height", "Layout")
            };
        }
    }
}
