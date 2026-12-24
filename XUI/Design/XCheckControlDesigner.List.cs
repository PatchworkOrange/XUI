using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XCheckControlDesigner
{
    private sealed class List : XActionList
    {
        public string Text
        {
            get => Get<string>(nameof(Text));
            set => Set(nameof(Text), value);
        }

        public bool Checked
        {
            get => Get<bool>(nameof(Checked));
            set => Set(nameof(Checked), value);
        }

        public CheckPosition CheckAlign
        {
            get => Get<CheckPosition>(nameof(CheckAlign));
            set => Set(nameof(CheckAlign), value);
        }

        public int BoxSize
        {
            get => Get<int>(nameof(BoxSize));
            set => Set(nameof(BoxSize), value);
        }

        public Color CheckedColor
        {
            get => Get<Color>(nameof(CheckedColor));
            set => Set(nameof(CheckedColor), value);
        }

        public bool AutoSize
        {
            get => Get<bool>(nameof(AutoSize));
            set => Set(nameof(AutoSize), value);
        }

        public bool ThreeState
        {
            get => Get<bool>(nameof(ThreeState));
            set => Set(nameof(ThreeState), value);
        }

        public string OnText
        {
            get => Get<string>(nameof(OnText));
            set => Set(nameof(OnText), value);
        }

        public string OffText
        {
            get => Get<string>(nameof(OffText));
            set => Set(nameof(OffText), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            DesignerActionItemCollection designerActionItemCollection = new DesignerActionItemCollection
            {
                P(nameof(Text), "Text"),
                P(nameof(Checked), "Checked", "Behavior"),
                P(nameof(CheckAlign), "Check position"),
                P(nameof(BoxSize), "Size"),
                P(nameof(CheckedColor), "Checked color", "Colors"),
                P(nameof(AutoSize), "Auto size", "Layout")
            };
            if (Component is XCheckBox)
            {
                designerActionItemCollection.Add(new DesignerActionPropertyItem("ThreeState", "Three state", "Behavior"));
            }

            if (Component is XToggleSwitch)
            {
                designerActionItemCollection.Add(new DesignerActionPropertyItem("OnText", "On text", "Appearance"));
                designerActionItemCollection.Add(new DesignerActionPropertyItem("OffText", "Off text", "Appearance"));
            }

            return designerActionItemCollection;
        }
    }
}
