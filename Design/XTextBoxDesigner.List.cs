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
            get
            {
                return Get<string>("PlaceholderText");
            }
            set
            {
                Set("PlaceholderText", value);
            }
        }

        public bool Multiline
        {
            get
            {
                return Get<bool>("Multiline");
            }
            set
            {
                Set("Multiline", value);
            }
        }

        public bool UseSystemPasswordChar
        {
            get
            {
                return Get<bool>("UseSystemPasswordChar");
            }
            set
            {
                Set("UseSystemPasswordChar", value);
            }
        }

        public bool ShowClearButton
        {
            get
            {
                return Get<bool>("ShowClearButton");
            }
            set
            {
                Set("ShowClearButton", value);
            }
        }

        public Image? Icon
        {
            get
            {
                return Get<Image>("Icon");
            }
            set
            {
                Set("Icon", value);
            }
        }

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

        public InputBorderStyle BorderMode
        {
            get
            {
                return Get<InputBorderStyle>("BorderMode");
            }
            set
            {
                Set("BorderMode", value);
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
                XActionList.P("PlaceholderText", "Placeholder"),
                XActionList.P("Icon", "Icon"),
                XActionList.P("BorderMode", "Border"),
                XActionList.P("CornerRadius", "Corner radius"),
                XActionList.P("Multiline", "Multiline", "Behavior"),
                XActionList.P("UseSystemPasswordChar", "Password", "Behavior"),
                XActionList.P("ShowClearButton", "Clear button", "Behavior")
            };
        }
    }
}
