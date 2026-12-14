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
            get
            {
                return Get<RibbonTabStyle>("TabStyle");
            }
            set
            {
                Set("TabStyle", value);
            }
        }

        public bool ShowApplicationButton
        {
            get
            {
                return Get<bool>("ShowApplicationButton");
            }
            set
            {
                Set("ShowApplicationButton", value);
            }
        }

        public string ApplicationButtonText
        {
            get
            {
                return Get<string>("ApplicationButtonText");
            }
            set
            {
                Set("ApplicationButtonText", value);
            }
        }

        public bool Minimized
        {
            get
            {
                return Get<bool>("Minimized");
            }
            set
            {
                Set("Minimized", value);
            }
        }

        public bool ShowSearch
        {
            get
            {
                return Get<bool>("ShowSearch");
            }
            set
            {
                Set("ShowSearch", value);
            }
        }

        public bool ShowCollapseButton
        {
            get
            {
                return Get<bool>("ShowCollapseButton");
            }
            set
            {
                Set("ShowCollapseButton", value);
            }
        }

        public bool AllowCustomization
        {
            get
            {
                return Get<bool>("AllowCustomization");
            }
            set
            {
                Set("AllowCustomization", value);
            }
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
                XActionList.P("TabStyle", "Tab style"),
                XActionList.P("ShowApplicationButton", "Application button"),
                XActionList.P("ApplicationButtonText", "Application button text"),
                XActionList.P("Minimized", "Minimized", "Behavior"),
                XActionList.P("ShowSearch", "Tell me search box", "Behavior"),
                XActionList.P("ShowCollapseButton", "Collapse button", "Behavior"),
                XActionList.P("AllowCustomization", "Users can customize", "Behavior")
            };
        }
    }
}
