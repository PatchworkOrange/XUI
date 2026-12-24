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
            get => Get<string>(nameof(Text));
            set => Set(nameof(Text), value);
        }

        public Image? Image
        {
            get => Get<Image>(nameof(Image));
            set => Set(nameof(Image), value);
        }

        public TitleBarItemStyle Style
        {
            get => Get<TitleBarItemStyle>(nameof(Style));
            set => Set(nameof(Style), value);
        }

        public TitleBarItemAlignment Alignment
        {
            get => Get<TitleBarItemAlignment>(nameof(Alignment));
            set => Set(nameof(Alignment), value);
        }

        public TitleBarItemDisplay DisplayStyle
        {
            get => Get<TitleBarItemDisplay>(nameof(DisplayStyle));
            set => Set(nameof(DisplayStyle), value);
        }

        public string ToolTipText
        {
            get => Get<string>(nameof(ToolTipText));
            set => Set(nameof(ToolTipText), value);
        }

        [TypeConverter(typeof(GlyphNameConverter))]
        public string Glyph
        {
            get => Get<string>(nameof(Glyph));
            set => Set(nameof(Glyph), value);
        }

        public int Order
        {
            get => Get<int>(nameof(Order));
            set => Set(nameof(Order), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(Text), "Text"),
                P(nameof(Glyph), "Glyph (icon)"),
                P(nameof(Image), "Image"),
                P(nameof(DisplayStyle), "Display"),
                P(nameof(Style), "Style", "Behavior"),
                P(nameof(Alignment), "Alignment", "Behavior"),
                P(nameof(Order), "Order", "Behavior"),
                P(nameof(ToolTipText), "Tooltip", "Behavior")
            };
        }
    }
}
