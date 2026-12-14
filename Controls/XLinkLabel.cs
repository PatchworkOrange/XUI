using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Flat themed hyperlink label: accent link color, hover underline, no focus rectangle.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(LinkColor), nameof(ActiveLinkColor), nameof(VisitedLinkColor), nameof(LinkBehavior), nameof(Text))]
[Description("Flat themed hyperlink label.")]
public class XLinkLabel : LinkLabel
{
    public XLinkLabel()
    {
        var t = ThemeManager.Current;
        LinkColor = t.Accent.IsEmpty ? SystemColors.HotTrack : t.Accent;
        ActiveLinkColor = LinkColor;
        VisitedLinkColor = t.TextMuted.IsEmpty ? SystemColors.GrayText : t.TextMuted;
        LinkBehavior = LinkBehavior.HoverUnderline;
        TabStop = false;
    }

    /// <summary>
    /// No focus rectangles anywhere (matches XControl).
    /// </summary>
    protected override bool ShowFocusCues => false;

    protected override bool ShowKeyboardCues => false;
}
