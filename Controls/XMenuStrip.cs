using System.ComponentModel;

namespace XUI.Controls;

[ToolboxItem(true), Description("Themed menu bar.")]
public class XMenuStrip : MenuStrip
{
    private bool _tearOff;

    public XMenuStrip()
    {
        StripTheming.Attach(this);
        Padding = new Padding(4, 2, 0, 2);
    }

    /// <summary>
    /// How this strip's drop-down menus are outlined (Theme / Accent follow theme changes).
    /// </summary>
    [Category("Appearance"), DefaultValue(MenuBorderStyle.Theme), Description("How drop-down menus are outlined: the theme's menu border, its accent, its subtle border, a custom color, or none.")]
    public MenuBorderStyle DropDownBorder
    {
        get => StripTheming.RendererOf(this)?.DropDownBorder ?? MenuBorderStyle.Theme;
        set
        {
            if (StripTheming.RendererOf(this) is { } r)
            {
                r.DropDownBorder = value;
            }
        }
    }

    /// <summary>
    /// Outline color of drop-down menus (setting it switches DropDownBorder to Custom).
    /// </summary>
    [Category("Appearance"), Description("Outline color of drop-down menus (setting it switches DropDownBorder to Custom).")]
    public Color DropDownBorderColor
    {
        get => StripTheming.RendererOf(this)?.DropDownBorderColor ?? Color.Empty;
        set
        {
            if (StripTheming.RendererOf(this) is { } r)
            {
                r.DropDownBorderColor = value;
                if (!value.IsEmpty)
                {
                    r.DropDownBorder = MenuBorderStyle.Custom;
                }
            }
        }
    }

    private bool ShouldSerializeDropDownBorderColor() => !DropDownBorderColor.IsEmpty;
    private void ResetDropDownBorderColor() => DropDownBorderColor = Color.Empty;

    [Category("Appearance"), DefaultValue(1), Description("Outline width of drop-down menus (1-4).")]
    public int DropDownBorderWidth
    {
        get => StripTheming.RendererOf(this)?.DropDownBorderWidth ?? 1;
        set
        {
            if (StripTheming.RendererOf(this) is { } r)
            {
                r.DropDownBorderWidth = Math.Clamp(value, 1, 4);
            }
        }
    }

    private Design.ExtraSmartTag? _extraTag;

    public override ISite? Site
    {
        get => base.Site;
        set
        {
            base.Site = value;
            _extraTag = Design.ExtraSmartTag.Update(
                _extraTag,
                this,
                value,
                "AllowTearOff",
                "Font",
                "ShowItemToolTips",
                "Stretch",
                "DropDownBorder",
                "DropDownBorderColor");
        }
    }

    /// <summary>
    /// Every drop-down menu (and submenu) gets a dashed strip that tears it off into a floating palette.
    /// </summary>
    [Category("Behavior"), DefaultValue(false), Description("Drop-down menus get a dashed strip that tears them off into a floating palette.")]
    public bool AllowTearOff
    {
        get => _tearOff;
        set
        {
            _tearOff = value;
            foreach (var item in Items.OfType<ToolStripDropDownItem>())
            {
                Apply(item);
            }
        }
    }

    private void Apply(ToolStripDropDownItem item)
    {
        if (Site is { DesignMode: true })
        {
            return;
        }

        if (_tearOff)
        {
            TearOffMenus.Attach(item);
        }
        else if (item.HasDropDownItems)
        {
            TearOffMenus.Detach(item.DropDown);
        }
    }

    protected override void OnItemAdded(ToolStripItemEventArgs e)
    {
        base.OnItemAdded(e);
        if (_tearOff && e.Item is ToolStripDropDownItem dd)
        {
            Apply(dd);
        }
    }
}
