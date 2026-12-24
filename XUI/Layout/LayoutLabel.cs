namespace XUI.Layout;

/// <summary>
/// Text on its own (a hint, or a section heading with IsHeader).
/// </summary>
public sealed class LayoutLabel : LayoutElement
{
    private bool _header;

    public LayoutLabel(string text = "")
    {
        base.Text = text;
    }

    public bool IsHeader
    {
        get => _header;
        set
        {
            _header = value;
            Changed();
        }
    }
}
