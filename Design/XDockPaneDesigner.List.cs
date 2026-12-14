using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Docking;
using XUI.Icons;

namespace XUI.Design;

public partial class XDockPaneDesigner
{
    private sealed class List : XActionList
    {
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

        [TypeConverter(typeof(GlyphNameConverter))]
        public string Glyph
        {
            get
            {
                return Get<string>("Glyph");
            }
            set
            {
                Set("Glyph", value);
            }
        }

        public DockState DockState
        {
            get
            {
                return Get<DockState>("DockState");
            }
            set
            {
                Set("DockState", value);
            }
        }

        public int DockGroup
        {
            get
            {
                return Get<int>("DockGroup");
            }
            set
            {
                Set("DockGroup", value);
            }
        }

        public bool AllowClose
        {
            get
            {
                return Get<bool>("AllowClose");
            }
            set
            {
                Set("AllowClose", value);
            }
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                XActionList.P("Text", "Text", "Pane"),
                XActionList.P("Glyph", "Glyph (e.g. E8B7)", "Pane"),
                XActionList.P("DockState", "Dock state", "Docking"),
                XActionList.P("DockGroup", "Group (same number = tabs)", "Docking"),
                XActionList.P("AllowClose", "Allow close", "Behavior")
            };
        }
    }
}
