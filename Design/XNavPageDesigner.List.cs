using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Icons;
using XUI.Navigation;

namespace XUI.Design;

public partial class XNavPageDesigner
{
    private sealed class List : XActionList
    {
        private XNavPage Page => (XNavPage)Component;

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

        [TypeConverter(typeof(GlyphNameConverter))]
        public string Glyph
        {
            get
            {
                return Get<string>("Glyph");
            }
            set
            {
                Set("Glyph", value);
            }
        }

        public string Badge
        {
            get
            {
                return Get<string>("Badge");
            }
            set
            {
                Set("Badge", value);
            }
        }

        public bool IsFooter
        {
            get
            {
                return Get<bool>("IsFooter");
            }
            set
            {
                Set("IsFooter", value);
            }
        }

        public string HeaderText
        {
            get
            {
                return Get<string>("HeaderText");
            }
            set
            {
                Set("HeaderText", value);
            }
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public void SelectThisPage()
        {
            Page.SelectPage();
        }

        public void MoveUp()
        {
            Move(1);
        }

        public void MoveDown()
        {
            Move(-1);
        }

        private void Move(int delta)
        {
            Control parent = Page.Parent;
            if (parent == null)
            {
                return;
            }

            int target = parent.Controls.GetChildIndex(Page) + delta;
            if (target >= 0 && target < parent.Controls.Count && parent.Controls[target] is XNavPage)
            {
                DesignerHelpers.ChangeControls(Page.Site, parent, () =>
                {
                    parent.Controls.SetChildIndex(Page, target);
                });
                parent.Invalidate();
                parent.PerformLayout();
            }
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                XActionList.P("Text", "Text", "Page"),
                XActionList.P("Glyph", "Glyph (e.g. E713)", "Page"),
                XActionList.P("Badge", "Badge", "Page"),
                XActionList.P("HeaderText", "Header", "Page"),
                XActionList.P("IsFooter", "Footer item", "Page"),
                M("SelectThisPage", "Select this page"),
                M("MoveUp", "Move up"),
                M("MoveDown", "Move down")
            };
        }
    }
}
