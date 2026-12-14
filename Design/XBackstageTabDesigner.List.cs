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

        public BackstageItemKind Kind
        {
            get
            {
                return Get<BackstageItemKind>("Kind");
            }
            set
            {
                Set("Kind", value);
            }
        }

        public bool IsFooter
        {
            get
            {
                return Get<bool>("IsFooter");
            }
            set
            {
                Set("IsFooter", value);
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
                XActionList.P("Text", "Text", "Item"),
                XActionList.P("Glyph", "Glyph (e.g. E713)", "Item"),
                XActionList.P("Kind", "Kind", "Item"),
                XActionList.P("IsFooter", "In the footer", "Item")
            };
        }
    }
}
