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
        private XWizardPage Page => (XWizardPage)Component;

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

        public string Description
        {
            get
            {
                return Get<string>("Description");
            }
            set
            {
                Set("Description", value);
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

        public bool Skippable
        {
            get
            {
                return Get<bool>("Skippable");
            }
            set
            {
                Set("Skippable", value);
            }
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
            Control parent = Page.Parent;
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
                XActionList.P("Text", "Title", "Page"),
                XActionList.P("Description", "Description", "Page"),
                XActionList.P("Glyph", "Step glyph (e.g. E713)", "Page"),
                XActionList.P("Skippable", "Skippable", "Page"),
                M("SelectThisPage", "Select this page"),
                M("MoveEarlier", "Move earlier"),
                M("MoveLater", "Move later")
            };
        }
    }
}
