using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Ribbon;

namespace XUI.Design;

public partial class XRibbonDesigner
{
    private sealed class List(IComponent c, XRibbonDesigner d) : XActionList(c)
    {
        public RibbonTabStyle TabStyle
        {
            get => Get<RibbonTabStyle>(nameof(TabStyle));
            set => Set(nameof(TabStyle), value);
        }

        public bool ShowApplicationButton
        {
            get => Get<bool>(nameof(ShowApplicationButton));
            set => Set(nameof(ShowApplicationButton), value);
        }

        public string ApplicationButtonText
        {
            get => Get<string>(nameof(ApplicationButtonText));
            set => Set(nameof(ApplicationButtonText), value);
        }

        public bool Minimized
        {
            get => Get<bool>(nameof(Minimized));
            set => Set(nameof(Minimized), value);
        }

        public bool ShowSearch
        {
            get => Get<bool>(nameof(ShowSearch));
            set => Set(nameof(ShowSearch), value);
        }

        public bool ShowCollapseButton
        {
            get => Get<bool>(nameof(ShowCollapseButton));
            set => Set(nameof(ShowCollapseButton), value);
        }

        public bool AllowCustomization
        {
            get => Get<bool>(nameof(AllowCustomization));
            set => Set(nameof(AllowCustomization), value);
        }

        public void AddPage()
        {
            d.AddPage();
        }

        public void AddGroup()
        {
            d.AddGroup();
        }

        public void AddLargeButton()
        {
            d.AddItem(null, null, RibbonItemSize.Large, RibbonItemStyle.Button);
        }

        public void AddSmallButton()
        {
            d.AddItem(null, null, RibbonItemSize.Small, RibbonItemStyle.Button);
        }

        public void AddToggle()
        {
            d.AddItem(null, null, RibbonItemSize.Large, RibbonItemStyle.Toggle);
        }

        public void AddDropDown()
        {
            d.AddItem(null, null, RibbonItemSize.Large, RibbonItemStyle.DropDown);
        }

        public void AddCheckBox()
        {
            d.AddItem(null, null, RibbonItemSize.Small, RibbonItemStyle.CheckBox);
        }

        public void AddSeparator()
        {
            d.AddItem(null, null, RibbonItemSize.Large, RibbonItemStyle.Separator);
        }

        public void AddGallery()
        {
            d.AddGallery();
        }

        public void AddSplitButton()
        {
            d.AddItem(null, null, RibbonItemSize.Large, RibbonItemStyle.SplitButton);
        }

        public void AddComboBox()
        {
            d.AddSpecial("Font", (XRibbonComboBox c) =>
            {
                string[] array = new string[4] { "Segoe UI", "Calibri", "Consolas", "Georgia" };
                foreach (string value in array)
                {
                    c.Items.Add(value);
                }

                DesignerHelpers.SetProp(c, "Value", "Segoe UI");
            });
        }

        public void AddTextBox()
        {
            d.AddSpecial<XRibbonTextBox>("Find");
        }

        public void AddSpinner()
        {
            d.AddSpecial("Size", (XRibbonSpinner s) =>
            {
                DesignerHelpers.SetProp(s, "Minimum", 1m);
                DesignerHelpers.SetProp(s, "Value", 11m);
            });
        }

        public void AddColorItem()
        {
            d.AddSpecial<XRibbonColorItem>("Font color");
        }

        public void RemovePage()
        {
            d.RemoveSelectedPage();
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            return new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("Structure"),
                M("AddPage", "Add page", "Structure"),
                M("AddGroup", "Add group to selected page", "Structure"),
                M("RemovePage", "Remove selected page", "Structure"),
                new DesignerActionHeaderItem("Items (added to the last group of the selected page)"),
                M("AddLargeButton", "Add large button", "Items (added to the last group of the selected page)"),
                M("AddSmallButton", "Add small button", "Items (added to the last group of the selected page)"),
                M("AddToggle", "Add toggle button", "Items (added to the last group of the selected page)"),
                M("AddDropDown", "Add drop-down button", "Items (added to the last group of the selected page)"),
                M("AddCheckBox", "Add check box", "Items (added to the last group of the selected page)"),
                M("AddSeparator", "Add separator", "Items (added to the last group of the selected page)"),
                M("AddGallery", "Add gallery", "Items (added to the last group of the selected page)"),
                M("AddSplitButton", "Add split button", "Items (added to the last group of the selected page)"),
                M("AddComboBox", "Add combo box", "Items (added to the last group of the selected page)"),
                M("AddTextBox", "Add text box", "Items (added to the last group of the selected page)"),
                M("AddSpinner", "Add spinner", "Items (added to the last group of the selected page)"),
                M("AddColorItem", "Add color picker", "Items (added to the last group of the selected page)"),
                new DesignerActionHeaderItem("Appearance"),
                P(nameof(TabStyle), "Tab style"),
                P(nameof(ShowApplicationButton), "Application button"),
                P(nameof(ApplicationButtonText), "Application button text"),
                P(nameof(Minimized), "Minimized", "Behavior"),
                P(nameof(ShowSearch), "Tell me search box", "Behavior"),
                P(nameof(ShowCollapseButton), "Collapse button", "Behavior"),
                P(nameof(AllowCustomization), "Users can customize", "Behavior")
            };
        }
    }
}
