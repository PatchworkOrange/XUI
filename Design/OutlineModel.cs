using System.ComponentModel;
using System.Drawing.Design;

namespace XUI.Design;

internal abstract class OutlineModel
{
    [Category("Appearance")]
    [Description("The text displayed in the label.")]
    public string Text { get; set; } = "";

    [Category("Appearance")]
    [Description("Icon-font glyph — pick from the drop-down (stored as a hex code like E8B7).")]
    [Editor(typeof(GlyphEditor), typeof(UITypeEditor))]
    public string Glyph { get; set; } = "";

    public override string ToString()
    {
        return Text;
    }
}
