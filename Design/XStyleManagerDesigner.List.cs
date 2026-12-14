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
            get
            {
                return Get<XThemeKind>("Theme");
            }
            set
            {
                Set("Theme", value);
            }
        }

        public Color AccentColor
        {
            get
            {
                return Get<Color>("AccentColor");
            }
            set
            {
                Set("AccentColor", value);
            }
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
                XActionList.P("Theme", "Theme", "Theme", "Light, Dark, Visual Studio 2026, Midnight, Sister Christian..."),
                XActionList.P("AccentColor", "Accent override", "Theme"),
                M("ResetAccent", "Use theme accent", "Theme")
            };
        }
    }
}
