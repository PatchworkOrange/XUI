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
            get
            {
                return Get<XTabStyle>("TabStyle");
            }
            set
            {
                Set("TabStyle", value);
            }
        }

        public XTabAlignment Alignment
        {
            get
            {
                return Get<XTabAlignment>("Alignment");
            }
            set
            {
                Set("Alignment", value);
            }
        }

        public XTabSizeMode SizeMode
        {
            get
            {
                return Get<XTabSizeMode>("SizeMode");
            }
            set
            {
                Set("SizeMode", value);
            }
        }

        public bool ShowCloseButtons
        {
            get
            {
                return Get<bool>("ShowCloseButtons");
            }
            set
            {
                Set("ShowCloseButtons", value);
            }
        }

        public int HeaderSize
        {
            get
            {
                return Get<int>("HeaderSize");
            }
            set
            {
                Set("HeaderSize", value);
            }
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
                XActionList.P("TabStyle", "Style"),
                XActionList.P("Alignment", "Tab position"),
                XActionList.P("SizeMode", "Tab sizing", "Layout"),
                XActionList.P("HeaderSize", "Header size", "Layout"),
                XActionList.P("ShowCloseButtons", "Close buttons", "Behavior")
            };
        }
    }
}
