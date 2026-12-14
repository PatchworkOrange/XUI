using System.ComponentModel;

namespace XUI.Navigation;

public class XAccordionItem(string text = "", string glyph = "")
{
    internal XAccordionGroup? _group;

    public string Text { get; set; } = text;

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph { get; set; } = glyph;

    public Image? Image
 { get; set; }

    /// <summary>
    /// Small count/label shown at the right ("12", "New").
    /// </summary>
    public string Badge { get; set; } = "";

    public string ToolTipText { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public bool Visible { get; set; } = true;

    public object? Tag
 { get; set; }

    public XAccordionGroup? Group => _group;

    public override string ToString() => Text;
}
