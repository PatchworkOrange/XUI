using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Icons;
using XUI.Ribbon;

namespace XUI.Design;

public partial class XBackstageTabDesigner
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

        public BackstageItemKind Kind
        {
            get => Get<BackstageItemKind>(nameof(Kind));
            set => Set(nameof(Kind), value);
        }

        public bool IsFooter
        {
            get => Get<bool>(nameof(IsFooter));
            set => Set(nameof(IsFooter), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(Text), "Text", "Item"),
                P(nameof(Glyph), "Glyph (e.g. E713)", "Item"),
                P(nameof(Kind), "Kind", "Item"),
                P(nameof(IsFooter), "In the footer", "Item")
            };
        }
    }
}
