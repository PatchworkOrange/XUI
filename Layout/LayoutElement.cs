using System.ComponentModel;

namespace XUI.Layout;

/// <summary>
/// Anything placed by an <see cref="XLayoutControl"/>.
/// </summary>
public abstract class LayoutElement
{
    private string _text = "";
    private float _weight = 1f;
    private int _fixedW;
    private int _fixedH;

    internal XLayoutControl? Owner
 { get; set; }

    /// <summary>
    /// The group (or tab page) holding this element; null for the root or a hidden element.
    /// </summary>
    [Browsable(false)]
    public LayoutGroup? Parent
 { get; internal set; }

    protected void Changed() => Owner?.OnLayoutChanged();

    /// <summary>
    /// Identifies the element in saved layouts (items use their control's Name).
    /// </summary>
    public string Name { get; set; } = "";

    public virtual string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Changed();
        }
    }

    /// <summary>
    /// Share of the spare space (width in a horizontal group, height for stretching items in a vertical one).
    /// </summary>
    public float Weight
    {
        get => _weight;
        set
        {
            _weight = Math.Clamp(value, 0.05f, 100f);
            Changed();
        }
    }

    /// <summary>
    /// Fixed width in a horizontal group (96-DPI pixels, 0 = by weight). Splitters set this.
    /// </summary>
    public int FixedWidth
    {
        get => _fixedW;
        set
        {
            _fixedW = Math.Max(0, value);
            Changed();
        }
    }

    /// <summary>
    /// Fixed height in a vertical group (96-DPI pixels, 0 = automatic). Splitters set this.
    /// </summary>
    public int FixedHeight
    {
        get => _fixedH;
        set
        {
            _fixedH = Math.Max(0, value);
            Changed();
        }
    }

    public object? Tag
 { get; set; }

    /// <summary>
    /// Where the element was last placed (client coordinates, scroll applied).
    /// </summary>
    [Browsable(false)]
    public Rectangle Bounds
 { get; internal set; }

    [Browsable(false)]
    public bool IsHidden => Owner?.HiddenElements.Contains(this) == true;

    public IEnumerable<LayoutElement> Ancestors()
    {
        for (var p = Parent; p != null; p = p.Parent)
        {
            yield return p;
        }
    }

    public bool IsDescendantOf(LayoutElement e) => Ancestors().Contains(e);

    public override string ToString() => $"{GetType().Name} {(Text.Length > 0 ? Text : Name)}";
}
