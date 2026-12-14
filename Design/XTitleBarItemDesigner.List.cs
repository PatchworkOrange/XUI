using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Forms;
using XUI.Icons;

namespace XUI.Design;

public partial class XTitleBarItemDesigner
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

        public Image? Image
        {
            get
            {
                return Get<Image>("Image");
            }
            set
            {
                Set("Image", value);
            }
        }

        public TitleBarItemStyle Style
        {
            get
            {
                return Get<TitleBarItemStyle>("Style");
            }
            set
            {
                Set("Style", value);
            }
        }

        public TitleBarItemAlignment Alignment
        {
            get
            {
                return Get<TitleBarItemAlignment>("Alignment");
            }
            set
            {
                Set("Alignment", value);
            }
        }

        public TitleBarItemDisplay DisplayStyle
        {
            get
            {
                return Get<TitleBarItemDisplay>("DisplayStyle");
            }
            set
            {
                Set("DisplayStyle", value);
            }
        }

        public string ToolTipText
        {
            get
            {
                return Get<string>("ToolTipText");
            }
            set
            {
                Set("ToolTipText", value);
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

        public int Order
        {
            get
            {
                return Get<int>("Order");
            }
            set
            {
                Set("Order", value);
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
                XActionList.P("Text", "Text"),
                XActionList.P("Glyph", "Glyph (icon)"),
                XActionList.P("Image", "Image"),
                XActionList.P("DisplayStyle", "Display"),
                XActionList.P("Style", "Style", "Behavior"),
                XActionList.P("Alignment", "Alignment", "Behavior"),
                XActionList.P("Order", "Order", "Behavior"),
                XActionList.P("ToolTipText", "Tooltip", "Behavior")
            };
        }
    }
}
