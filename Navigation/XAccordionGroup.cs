using System.ComponentModel;
using XUI.Drawing;

namespace XUI.Navigation;

public class XAccordionGroup(string text = "", string glyph = "")
{
    internal readonly AnimatedValue Progress = new(1f);
    private bool _expanded = true;
    internal XAccordion? _owner;

    public string Text { get; set; } = text;

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph { get; set; } = glyph;

    public Image? Image
 { get; set; }

    public bool Visible { get; set; } = true;

    public object? Tag
 { get; set; }

    public List<XAccordionItem> Items { get; } = [];

    public bool Expanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
            {
                return;
            }

            _expanded = value;
            _owner?.OnGroupToggled(this);
        }
    }

    public XAccordionItem AddItem(string text, string glyph = "", string badge = "")
    {
        var i = new XAccordionItem(text, glyph)
        {
            Badge = badge,
            _group = this
        };
        Items.Add(i);
        _owner?.Invalidate();
        return i;
    }

    public override string ToString() => Text;
}
