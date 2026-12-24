using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Icons;
using XUI.Navigation;

namespace XUI.Design;

public partial class XWizardPageDesigner
{
    private sealed class List : XActionList
    {
        private XWizardPage Page => Target<XWizardPage>();

        public string Text
        {
            get => Get<string>(nameof(Text));
            set => Set(nameof(Text), value);
        }

        public string Description
        {
            get => Get<string>(nameof(Description));
            set => Set(nameof(Description), value);
        }

        [TypeConverter(typeof(GlyphNameConverter))]
        public string Glyph
        {
            get => Get<string>(nameof(Glyph));
            set => Set(nameof(Glyph), value);
        }

        public bool Skippable
        {
            get => Get<bool>(nameof(Skippable));
            set => Set(nameof(Skippable), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public void SelectThisPage()
        {
            Page.SelectThisPage();
        }

        public void MoveEarlier()
        {
            Move(1);
        }

        public void MoveLater()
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
            if (target >= 0 && target < parent.Controls.Count && parent.Controls[target] is XWizardPage)
            {
                DesignerHelpers.ChangeControls(Page.Site, parent, () =>
                {
                    parent.Controls.SetChildIndex(Page, target);
                });
                parent.PerformLayout();
                parent.Invalidate(invalidateChildren: true);
            }
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                P(nameof(Text), "Title", "Page"),
                P(nameof(Description), "Description", "Page"),
                P(nameof(Glyph), "Step glyph (e.g. E713)", "Page"),
                P(nameof(Skippable), "Skippable", "Page"),
                M("SelectThisPage", "Select this page"),
                M("MoveEarlier", "Move earlier"),
                M("MoveLater", "Move later")
            };
        }
    }
}
