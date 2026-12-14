using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XProgressBarDesigner
{
    private sealed class List : XActionList
    {
        public int Value
        {
            get
            {
                return Get<int>("Value");
            }
            set
            {
                Set("Value", value);
            }
        }

        public int Maximum
        {
            get
            {
                return Get<int>("Maximum");
            }
            set
            {
                Set("Maximum", value);
            }
        }

        public ProgressStyle Style
        {
            get
            {
                return Get<ProgressStyle>("Style");
            }
            set
            {
                Set("Style", value);
            }
        }

        public bool ShowText
        {
            get
            {
                return Get<bool>("ShowText");
            }
            set
            {
                Set("ShowText", value);
            }
        }

        public Color BarColor
        {
            get
            {
                return Get<Color>("BarColor");
            }
            set
            {
                Set("BarColor", value);
            }
        }

        public Color BarColorEnd
        {
            get
            {
                return Get<Color>("BarColorEnd");
            }
            set
            {
                Set("BarColorEnd", value);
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
                XActionList.P("Value", "Value", "Behavior"),
                XActionList.P("Maximum", "Maximum", "Behavior"),
                XActionList.P("Style", "Style"),
                XActionList.P("ShowText", "Show text"),
                XActionList.P("BarColor", "Bar color", "Colors"),
                XActionList.P("BarColorEnd", "Gradient end", "Colors")
            };
        }
    }
}
