using System.ComponentModel;
using XUI.Ribbon;

namespace XUI.Forms;

/// <summary>
/// A form designed to host an <see cref="XRibbon"/>: the ribbon docks under the title bar and its
/// Quick Access Toolbar items (ShowInQuickAccessToolbar) appear in the title bar.
/// </summary>
[ToolboxItem(false)]
public class XRibbonForm : XForm
{
    private XRibbon? _ribbon;

    [Category("Ribbon"), DefaultValue(null), Description("The ribbon shown on this form. Set automatically when a ribbon is added.")]
    public XRibbon? Ribbon
    {
        get => _ribbon;
        set
        {
            if (_ribbon == value)
            {
                return;
            }

            if (_ribbon != null)
            {
                _ribbon.QuickAccessChanged -= OnQuickAccessChanged;
            }

            _ribbon = value;
            if (_ribbon != null)
            {
                _ribbon.QuickAccessChanged += OnQuickAccessChanged;
            }

            RefreshTitleBar();
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is XRibbon r && _ribbon == null)
        {
            r.Dock = DockStyle.Top;
            Ribbon = r;
        }
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control == _ribbon)
        {
            Ribbon = null;
        }
    }

    private void OnQuickAccessChanged(object? sender, EventArgs e) => RefreshTitleBar();

    protected override void CollectTitleBarButtons(List<TitleBarButtonInfo> buttons)
    {
        if (_ribbon == null)
        {
            return;
        }

        bool any = false;
        foreach (var item in _ribbon.QuickAccessItems)
        {
            any = true;
            buttons.Add(new TitleBarButtonInfo
            {
                Text = item.Text,
                Image = item.Image ?? item.LargeImage,
                Display = (item.Image ?? item.LargeImage) != null ? TitleBarItemDisplay.Image : TitleBarItemDisplay.Text,
                ToolTip = string.IsNullOrEmpty(item.ToolTipText) ? item.Text : item.ToolTipText,
                Enabled = item.Enabled,
                Checked = item.Checked && item.Style == RibbonItemStyle.Toggle,
                Alignment = TitleBarItemAlignment.Left,
                Source = item,
                Click = bounds =>
                {
                    if (item.Style == RibbonItemStyle.DropDown && item.DropDownMenu != null)
                    {
                        item.DropDownMenu.Show(this, new Point(bounds.Left, bounds.Bottom));
                    }

                    item.PerformClick();
                },
            });
        }

        if (any)
        {
            buttons.Add(new TitleBarButtonInfo
            {
                Style = TitleBarItemStyle.Separator,
                Alignment = TitleBarItemAlignment.Left
            });
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Ribbon = null;
        }

        base.Dispose(disposing);
    }
}
