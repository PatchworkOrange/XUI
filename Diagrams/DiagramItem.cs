using System.ComponentModel;

namespace XUI.Diagrams;

/// <summary>
/// Base of shapes and connectors.
/// </summary>
public abstract class DiagramItem
{
    internal XDiagram? Owner;
    private string _text = "";
    private Color _color = Color.Empty;

    /// <summary>
    /// Unique within the diagram (assigned when added if empty); connectors refer to shapes by it in XML.
    /// </summary>
    public string Id { get; set; } = "";

    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Changed();
        }
    }

    /// <summary>
    /// Line / outline color (empty = theme).
    /// </summary>
    public Color StrokeColor
    {
        get => _color;
        set
        {
            _color = value;
            Changed();
        }
    }

    [Browsable(false)]
    public object? Tag
 { get; set; }

    protected void Changed() => Owner?.OnItemChanged(this);
    internal void SetTextQuiet(string t) => _text = t;
    internal void SetStrokeQuiet(Color c) => _color = c;
    public override string ToString() => _text.Length > 0 ? _text : GetType().Name;
}
