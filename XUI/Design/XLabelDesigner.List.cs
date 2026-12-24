using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XLabelDesigner
{
    private sealed class List : XActionList
    {
        public string Text
        {
            get => Get<string>(nameof(Text));
            set => Set(nameof(Text), value);
        }

        public LabelStyle Style
        {
            get => Get<LabelStyle>(nameof(Style));
            set => Set(nameof(Style), value);
        }

        public bool AutoSize
        {
            get => Get<bool>(nameof(AutoSize));
            set => Set(nameof(AutoSize), value);
        }

        public ContentAlignment TextAlign
        {
            get => Get<ContentAlignment>(nameof(TextAlign));
            set => Set(nameof(TextAlign), value);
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
                P(nameof(Style), "Style"),
                P(nameof(TextAlign), "Alignment"),
                P(nameof(AutoSize), "Auto size", "Layout")
            };
        }
    }
}
