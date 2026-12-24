using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XTextBoxDesigner
{
    private sealed class List : XActionList
    {
        public string PlaceholderText
        {
            get => Get<string>(nameof(PlaceholderText));
            set => Set(nameof(PlaceholderText), value);
        }

        public bool Multiline
        {
            get => Get<bool>(nameof(Multiline));
            set => Set(nameof(Multiline), value);
        }

        public bool UseSystemPasswordChar
        {
            get => Get<bool>(nameof(UseSystemPasswordChar));
            set => Set(nameof(UseSystemPasswordChar), value);
        }

        public bool ShowClearButton
        {
            get => Get<bool>(nameof(ShowClearButton));
            set => Set(nameof(ShowClearButton), value);
        }

        public Image? Icon
        {
            get => Get<Image>(nameof(Icon));
            set => Set(nameof(Icon), value);
        }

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

        public InputBorderStyle BorderMode
        {
            get => Get<InputBorderStyle>(nameof(BorderMode));
            set => Set(nameof(BorderMode), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(PlaceholderText), "Placeholder"),
                P(nameof(Icon), "Icon"),
                P(nameof(BorderMode), "Border"),
                P(nameof(CornerShape), "Corner shape"),
                P(nameof(CornerRadius), "Corner radius"),
                P(nameof(Multiline), "Multiline", "Behavior"),
                P(nameof(UseSystemPasswordChar), "Password", "Behavior"),
                P(nameof(ShowClearButton), "Clear button", "Behavior")
            };
        }
    }
}
