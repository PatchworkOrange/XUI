using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using XUI.Forms;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// An XForm with a docked <see cref="XNavigationView"/>: drop <see cref="XNavPage"/>s onto it.
/// The title bar takes the pane color for the Windows 11 Settings look.
/// </summary>
[ToolboxItem(false)]
public partial class XNavigationForm : XForm
{
    public XNavigationForm()
    {
        InitializeComponent();
    }

    [Browsable(false)]
    public XNavigationView Navigation => navigationView;

    protected override int DefaultTitleBarHeight => 40;

    /// <summary>
    /// Title bar matches the navigation pane unless TitleBar.BackColor is set.
    /// </summary>
    protected override Color TitleBackColor => TitleBar.BackColor.IsEmpty && IsActiveWindow
        ? navigationView.PaneBackColor.Or(Theme.IsDark ? ColorUtil.Darken(Theme.Window, 0.18f) : ColorUtil.Darken(Theme.Window, 0.03f))
        : base.TitleBackColor;

    protected override Color TitleBackColorEnd => TitleBar.BackColorEnd;
}
