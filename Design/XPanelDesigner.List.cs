using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XPanelDesigner
{
    private sealed class List : XActionList
    {
        public int CornerRadius
        {
            get
            {
                return Get<int>("CornerRadius");
            }
            set
            {
                Set("CornerRadius", value);
            }
        }

        public int BorderWidth
        {
            get
            {
                return Get<int>("BorderWidth");
            }
            set
            {
                Set("BorderWidth", value);
            }
        }

        public Color FillColor
        {
            get
            {
                return Get<Color>("FillColor");
            }
            set
            {
                Set("FillColor", value);
            }
        }

        public Color FillColorEnd
        {
            get
            {
                return Get<Color>("FillColorEnd");
            }
            set
            {
                Set("FillColorEnd", value);
            }
        }

        public Color BorderColor
        {
            get
            {
                return Get<Color>("BorderColor");
            }
            set
            {
                Set("BorderColor", value);
            }
        }

        public Padding Padding
        {
            get
            {
                return Get<Padding>("Padding");
            }
            set
            {
                Set("Padding", value);
            }
        }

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

        public GroupHeaderStyle HeaderStyle
        {
            get
            {
                return Get<GroupHeaderStyle>("HeaderStyle");
            }
            set
            {
                Set("HeaderStyle", value);
            }
        }

        public bool ShowAccentStripe
        {
            get
            {
                return Get<bool>("ShowAccentStripe");
            }
            set
            {
                Set("ShowAccentStripe", value);
            }
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            DesignerActionItemCollection designerActionItemCollection = new DesignerActionItemCollection
            {
                XActionList.P("CornerRadius", "Corner radius"),
                XActionList.P("BorderWidth", "Border width"),
                XActionList.P("FillColor", "Fill", "Colors"),
                XActionList.P("FillColorEnd", "Gradient end", "Colors"),
                XActionList.P("BorderColor", "Border", "Colors"),
                XActionList.P("Padding", "Padding", "Layout")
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
