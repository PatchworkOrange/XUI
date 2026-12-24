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
            get => Get<string>(nameof(Text));
            set => Set(nameof(Text), value);
        }

        [TypeConverter(typeof(GlyphNameConverter))]
        public string Glyph
        {
            get => Get<string>(nameof(Glyph));
            set => Set(nameof(Glyph), value);
        }

        public DockState DockState
        {
            get => Get<DockState>(nameof(DockState));
            set => Set(nameof(DockState), value);
        }

        public int DockGroup
        {
            get => Get<int>(nameof(DockGroup));
            set => Set(nameof(DockGroup), value);
        }

        public bool AllowClose
        {
            get => Get<bool>(nameof(AllowClose));
            set => Set(nameof(AllowClose), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(Text), "Text", "Pane"),
                P(nameof(Glyph), "Glyph (e.g. E8B7)", "Pane"),
                P(nameof(DockState), "Dock state", "Docking"),
                P(nameof(DockGroup), "Group (same number = tabs)", "Docking"),
                P(nameof(AllowClose), "Allow close", "Behavior")
            };
        }
    }
}
