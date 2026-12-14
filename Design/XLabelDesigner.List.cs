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
            get
            {
                return Get<string>("Text");
            }
            set
            {
                Set("Text", value);
            }
        }

        public LabelStyle Style
        {
            get
            {
                return Get<LabelStyle>("Style");
            }
            set
            {
                Set("Style", value);
            }
        }

        public bool AutoSize
        {
            get
            {
                return Get<bool>("AutoSize");
            }
            set
            {
                Set("AutoSize", value);
            }
        }

        public ContentAlignment TextAlign
        {
            get
            {
                return Get<ContentAlignment>("TextAlign");
            }
            set
            {
                Set("TextAlign", value);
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
                XActionList.P("Text", "Text"),
                XActionList.P("Style", "Style"),
                XActionList.P("TextAlign", "Alignment"),
                XActionList.P("AutoSize", "Auto size", "Layout")
            };
        }
    }
}
