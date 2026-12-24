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
        private XNavPage Page => Target<XNavPage>();

        public string Text
        {
            get => Get<string>(nameof(Text));
            set => Set(nameof(Text), value);
        }

        [TypeConverter(typeof(GlyphNameConverter))]
        public string Glyph
        {
            get => Get<string>(nameof(Glyph));
            set => Set(nameof(Glyph), value);
        }

        public string Badge
        {
            get => Get<string>(nameof(Badge));
            set => Set(nameof(Badge), value);
        }

        public bool IsFooter
        {
            get => Get<bool>(nameof(IsFooter));
            set => Set(nameof(IsFooter), value);
        }

        public string HeaderText
        {
            get => Get<string>(nameof(HeaderText));
            set => Set(nameof(HeaderText), value);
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
            Control? parent = Page.Parent;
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
                P(nameof(Text), "Text", "Page"),
                P(nameof(Glyph), "Glyph (e.g. E713)", "Page"),
                P(nameof(Badge), "Badge", "Page"),
                P(nameof(HeaderText), "Header", "Page"),
                P(nameof(IsFooter), "Footer item", "Page"),
                M("SelectThisPage", "Select this page"),
                M("MoveUp", "Move up"),
                M("MoveDown", "Move down")
            };
        }
    }
}
