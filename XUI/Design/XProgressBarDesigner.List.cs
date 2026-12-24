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
            get => Get<int>(nameof(Value));
            set => Set(nameof(Value), value);
        }

        public int Maximum
        {
            get => Get<int>(nameof(Maximum));
            set => Set(nameof(Maximum), value);
        }

        public ProgressStyle Style
        {
            get => Get<ProgressStyle>(nameof(Style));
            set => Set(nameof(Style), value);
        }

        public bool ShowText
        {
            get => Get<bool>(nameof(ShowText));
            set => Set(nameof(ShowText), value);
        }

        public Color BarColor
        {
            get => Get<Color>(nameof(BarColor));
            set => Set(nameof(BarColor), value);
        }

        public Color BarColorEnd
        {
            get => Get<Color>(nameof(BarColorEnd));
            set => Set(nameof(BarColorEnd), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(Value), "Value", "Behavior"),
                P(nameof(Maximum), "Maximum", "Behavior"),
                P(nameof(Style), "Style"),
                P(nameof(ShowText), "Show text"),
                P(nameof(BarColor), "Bar color", "Colors"),
                P(nameof(BarColorEnd), "Gradient end", "Colors")
            };
        }
    }
}
