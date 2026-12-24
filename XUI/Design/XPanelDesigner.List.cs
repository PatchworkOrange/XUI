using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XPanelDesigner
{
    private sealed class List : XActionList
    {
        public XUI.Drawing.CornerShape CornerShape
        {
            get => Get<XUI.Drawing.CornerShape>(nameof(CornerShape));
            set => Set(nameof(CornerShape), value);
        }

        public int CornerRadius
        {
            get => Get<int>(nameof(CornerRadius));
            set => Set(nameof(CornerRadius), value);
        }

        public int BorderWidth
        {
            get => Get<int>(nameof(BorderWidth));
            set => Set(nameof(BorderWidth), value);
        }

        public Color FillColor
        {
            get => Get<Color>(nameof(FillColor));
            set => Set(nameof(FillColor), value);
        }

        public Color FillColorEnd
        {
            get => Get<Color>(nameof(FillColorEnd));
            set => Set(nameof(FillColorEnd), value);
        }

        public Color BorderColor
        {
            get => Get<Color>(nameof(BorderColor));
            set => Set(nameof(BorderColor), value);
        }

        public Padding Padding
        {
            get => Get<Padding>(nameof(Padding));
            set => Set(nameof(Padding), value);
        }

        public string Text
        {
            get => Get<string>(nameof(Text));
            set => Set(nameof(Text), value);
        }

        public GroupHeaderStyle HeaderStyle
        {
            get => Get<GroupHeaderStyle>(nameof(HeaderStyle));
            set => Set(nameof(HeaderStyle), value);
        }

        public bool ShowAccentStripe
        {
            get => Get<bool>(nameof(ShowAccentStripe));
            set => Set(nameof(ShowAccentStripe), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            DesignerActionItemCollection designerActionItemCollection = new DesignerActionItemCollection
            {
                P(nameof(CornerShape), "Corner shape"),
                P(nameof(CornerRadius), "Corner radius"),
                P(nameof(BorderWidth), "Border width"),
                P(nameof(FillColor), "Fill", "Colors"),
                P(nameof(FillColorEnd), "Gradient end", "Colors"),
                P(nameof(BorderColor), "Border", "Colors"),
                P(nameof(Padding), "Padding", "Layout")
            };
            if (Component is XGroupBox)
            {
                designerActionItemCollection.Add(new DesignerActionPropertyItem("Text", "Header text", "Header"));
                designerActionItemCollection.Add(new DesignerActionPropertyItem("HeaderStyle", "Header style", "Header"));
                designerActionItemCollection.Add(new DesignerActionPropertyItem("ShowAccentStripe", "Accent stripe", "Header"));
            }

            return designerActionItemCollection;
        }
    }
}
