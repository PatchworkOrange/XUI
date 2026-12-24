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
            get => Get<int>(nameof(Minimum));
            set => Set(nameof(Minimum), value);
        }

        public int Maximum
        {
            get => Get<int>(nameof(Maximum));
            set => Set(nameof(Maximum), value);
        }

        public int Value
        {
            get => Get<int>(nameof(Value));
            set => Set(nameof(Value), value);
        }

        public Orientation Orientation
        {
            get => Get<Orientation>(nameof(Orientation));
            set => Set(nameof(Orientation), value);
        }

        public bool ShowTicks
        {
            get => Get<bool>(nameof(ShowTicks));
            set => Set(nameof(ShowTicks), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(Minimum), "Minimum", "Behavior"),
                P(nameof(Maximum), "Maximum", "Behavior"),
                P(nameof(Value), "Value", "Behavior"),
                P(nameof(Orientation), "Orientation"),
                P(nameof(ShowTicks), "Show ticks")
            };
        }
    }
}
