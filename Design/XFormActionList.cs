using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Forms;
using XUI.Theming;

namespace XUI.Design;

internal sealed class XFormActionList(XForm form, XFormDesignSupport support) : XActionList(form)
{
    [TypeConverter(typeof(ThemeNameConverter))]
    public string ThemeName
    {
        get
        {
            return Get<string>("ThemeName");
        }
        set
        {
            Set("ThemeName", value);
        }
    }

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

    public int TitleBarHeight
    {
        get
        {
            return form.TitleBar.Height;
        }
        set
        {
            Change("TitleBar", () =>
            {
                form.TitleBar.Height = value;
            });
        }
    }

    public TitleTextAlignment TitleTextAlign
    {
        get
        {
            return form.TitleBar.TextAlign;
        }
        set
        {
            Change("TitleBar", () =>
            {
                form.TitleBar.TextAlign = value;
            });
        }
    }

    public bool ShowTitleIcon
    {
        get
        {
            return form.TitleBar.ShowIcon;
        }
        set
        {
            Change("TitleBar", () =>
            {
                form.TitleBar.ShowIcon = value;
            });
        }
    }

    public bool DropShadow
    {
        get
        {
            return Get<bool>("DropShadow");
        }
        set
        {
            Set("DropShadow", value);
        }
    }

    public FormCornerStyle CornerStyle
    {
        get
        {
            return Get<FormCornerStyle>("CornerStyle");
        }
        set
        {
            Set("CornerStyle", value);
        }
    }

    public bool ThemeScrollBars
    {
        get
        {
            return Get<bool>("ThemeScrollBars");
        }
        set
        {
            Set("ThemeScrollBars", value);
        }
    }

    public void EditTitleBarItems()
    {
        support.EditItems();
    }

    public void AddButton()
    {
        support.AddItem(TitleBarItemStyle.Button);
    }

    public void AddToggle()
    {
        support.AddItem(TitleBarItemStyle.Toggle);
    }

    public void AddDropDown()
    {
        support.AddItem(TitleBarItemStyle.DropDown);
    }

    public void AddSeparator()
    {
        support.AddItem(TitleBarItemStyle.Separator);
    }

    public override DesignerActionItemCollection GetSortedActionItems()
    {
        return new DesignerActionItemCollection
        {
            new DesignerActionHeaderItem("Appearance"),
            XActionList.P("ThemeName", "Theme", "Appearance", "Applied when the form is created, and shown here in the designer."),
            XActionList.P("Text", "Caption"),
            XActionList.P("DropShadow", "Drop shadow"),
            XActionList.P("CornerStyle", "Corners"),
            XActionList.P("ThemeScrollBars", "Themed scroll bars"),
            new DesignerActionHeaderItem("Title bar"),
            XActionList.P("TitleBarHeight", "Height", "Title bar"),
            XActionList.P("TitleTextAlign", "Caption alignment", "Title bar"),
            XActionList.P("ShowTitleIcon", "Show icon", "Title bar"),
            M("EditTitleBarItems", "Edit title bar items…", "Title bar", verb: false),
            M("AddButton", "Add button", "Title bar", verb: false),
            M("AddToggle", "Add toggle", "Title bar", verb: false),
            M("AddDropDown", "Add drop-down", "Title bar", verb: false),
            M("AddSeparator", "Add separator", "Title bar", verb: false)
        };
    }
}
