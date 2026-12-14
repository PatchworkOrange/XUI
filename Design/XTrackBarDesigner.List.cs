using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XTrackBarDesigner
{
    private sealed class List : XActionList
    {
        public int Minimum
        {
            get
            {
                return Get<int>("Minimum");
            }
            set
            {
                Set("Minimum", value);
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

        public Orientation Orientation
        {
            get
            {
                return Get<Orientation>("Orientation");
            }
            set
            {
                Set("Orientation", value);
            }
        }

        public bool ShowTicks
        {
            get
            {
                return Get<bool>("ShowTicks");
            }
            set
            {
                Set("ShowTicks", value);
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
                XActionList.P("Minimum", "Minimum", "Behavior"),
                XActionList.P("Maximum", "Maximum", "Behavior"),
                XActionList.P("Value", "Value", "Behavior"),
                XActionList.P("Orientation", "Orientation"),
                XActionList.P("ShowTicks", "Show ticks")
            };
        }
    }
}
