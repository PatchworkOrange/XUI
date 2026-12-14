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
            get
            {
                return Get<string>("Text");
            }
            set
            {
                Set("Text", value);
            }
        }

        public bool Checked
        {
            get
            {
                return Get<bool>("Checked");
            }
            set
            {
                Set("Checked", value);
            }
        }

        public CheckPosition CheckAlign
        {
            get
            {
                return Get<CheckPosition>("CheckAlign");
            }
            set
            {
                Set("CheckAlign", value);
            }
        }

        public int BoxSize
        {
            get
            {
                return Get<int>("BoxSize");
            }
            set
            {
                Set("BoxSize", value);
            }
        }

        public Color CheckedColor
        {
            get
            {
                return Get<Color>("CheckedColor");
            }
            set
            {
                Set("CheckedColor", value);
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

        public bool ThreeState
        {
            get
            {
                return Get<bool>("ThreeState");
            }
            set
            {
                Set("ThreeState", value);
            }
        }

        public string OnText
        {
            get
            {
                return Get<string>("OnText");
            }
            set
            {
                Set("OnText", value);
            }
        }

        public string OffText
        {
            get
            {
                return Get<string>("OffText");
            }
            set
            {
                Set("OffText", value);
            }
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            DesignerActionItemCollection designerActionItemCollection = new DesignerActionItemCollection
            {
                XActionList.P("Text", "Text"),
                XActionList.P("Checked", "Checked", "Behavior"),
                XActionList.P("CheckAlign", "Check position"),
                XActionList.P("BoxSize", "Size"),
                XActionList.P("CheckedColor", "Checked color", "Colors"),
                XActionList.P("AutoSize", "Auto size", "Layout")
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
