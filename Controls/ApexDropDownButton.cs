using System.ComponentModel;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// A button that drops a menu when clicked: assign <see cref="DropDownMenu"/>, or handle <see cref="DropDownOpening"/>
/// to build the menu on demand. A chevron is drawn at the right edge.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Text)), DefaultEvent(nameof(DropDownOpening))]
[Description("A button that opens a drop-down menu when clicked.")]
public class XDropDownButton : XButton
{
    public XDropDownButton()
    {
        Padding = new Padding(Padding.Left, Padding.Top, Padding.Right + 16, Padding.Bottom);
    }

    [Category("Behavior"), DefaultValue(null), Description("Menu shown when the button is clicked.")]
    public ContextMenuStrip? DropDownMenu
 { get; set; }

    [Category("Action")]
    public event EventHandler? DropDownOpening;

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        ShowDropDown();
    }

    /// <summary>
    /// Opens the drop-down (raises <see cref="DropDownOpening"/> first).
    /// </summary>
    public void ShowDropDown()
    {
        DropDownOpening?.Invoke(this, EventArgs.Empty);
        DropDownMenu?.Show(this, new Point(0, Height));
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        base.PaintControl(e);
        var color = Style == ButtonStyle.Primary || Style == ButtonStyle.Danger || Style == ButtonStyle.Success
            ? Theme.AccentText
            : Theme.Text;
        var r = new Rectangle(Width - S(18), 0, S(14), Height);
        GlyphPainter.Draw(e.Graphics, "E70D", r, color, S(10)); // ChevronDown
    }
}
