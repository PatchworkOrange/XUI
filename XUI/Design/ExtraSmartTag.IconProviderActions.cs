using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using XUI.Icons;

namespace XUI.Design;

internal sealed partial class ExtraSmartTag
{
    internal sealed class IconProviderActions : DesignerActionList
    {
        public IconProviderActions(IComponent component)
            : base(component)
        {
        }

        public void AddIconProvider()
        {
            if (!(GetService(typeof(IDesignerHost)) is IDesignerHost designerHost))
            {
                return;
            }

            XIconProvider? xIconProvider = designerHost.Container.Components.OfType<XIconProvider>().FirstOrDefault();
            if (xIconProvider == null)
            {
                using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Add icon provider");
                string name = ((GetService(typeof(INameCreationService)) is INameCreationService nameCreationService)
                    ? nameCreationService.CreateName(designerHost.Container, typeof(XIconProvider))
                    : Free(designerHost, "iconProvider"));
                xIconProvider = (XIconProvider)designerHost.CreateComponent(typeof(XIconProvider), name);
                designerTransaction.Commit();
            }

            (GetService(typeof(ISelectionService)) as ISelectionService)?.SetSelectedComponents(new XIconProvider[1] { xIconProvider });
        }

        private static string Free(IDesignerHost host, string stem)
        {
            int num = 1;
            while (host.Container.Components[stem + num] != null)
            {
                num++;
            }

            return stem + num;
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("XUI"),
                new DesignerActionMethodItem(
                    this,
                    "AddIconProvider",
                    "Add icon provider (glyph icons on every item)",
                    "XUI",
                    "Drops an XIconProvider on the form; each item then has an IconGlyph property with the icon picker.",
                    includeAsDesignerVerb: true)
            };
        }
    }
}
