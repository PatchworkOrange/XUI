using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Controls;

namespace XUI.Design;

public partial class XTabControlDesigner
{
    private sealed class List(IComponent c, XTabControlDesigner d) : XActionList(c)
    {
        public XTabStyle TabStyle
        {
            get => Get<XTabStyle>(nameof(TabStyle));
            set => Set(nameof(TabStyle), value);
        }

        public XTabAlignment Alignment
        {
            get => Get<XTabAlignment>(nameof(Alignment));
            set => Set(nameof(Alignment), value);
        }

        public XTabSizeMode SizeMode
        {
            get => Get<XTabSizeMode>(nameof(SizeMode));
            set => Set(nameof(SizeMode), value);
        }

        public bool ShowCloseButtons
        {
            get => Get<bool>(nameof(ShowCloseButtons));
            set => Set(nameof(ShowCloseButtons), value);
        }

        public int HeaderSize
        {
            get => Get<int>(nameof(HeaderSize));
            set => Set(nameof(HeaderSize), value);
        }

        public void AddTab()
        {
            d.AddTab();
        }

        public void RemoveTab()
        {
            d.RemoveTab();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                M("AddTab", "Add tab"),
                M("RemoveTab", "Remove selected tab"),
                P(nameof(TabStyle), "Style"),
                P(nameof(Alignment), "Tab position"),
                P(nameof(SizeMode), "Tab sizing", "Layout"),
                P(nameof(HeaderSize), "Header size", "Layout"),
                P(nameof(ShowCloseButtons), "Close buttons", "Behavior")
            };
        }
    }
}
