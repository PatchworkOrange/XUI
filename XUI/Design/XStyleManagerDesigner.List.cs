using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Theming;

namespace XUI.Design;

public partial class XStyleManagerDesigner
{
    private sealed class List : XActionList
    {
        public XThemeKind Theme
        {
            get => Get<XThemeKind>(nameof(Theme));
            set => Set(nameof(Theme), value);
        }

        public Color AccentColor
        {
            get => Get<Color>(nameof(AccentColor));
            set => Set(nameof(AccentColor), value);
        }

        public List(IComponent c)
            : base(c)
        {
        }

        public void ResetAccent()
        {
            Set("AccentColor", Color.Empty);
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Theme"),
                P(nameof(Theme), "Theme", "Theme", "Light, Dark, Visual Studio 2026, Midnight, Sister Christian..."),
                P(nameof(AccentColor), "Accent override", "Theme"),
                M("ResetAccent", "Use theme accent", "Theme")
            };
        }
    }
}
