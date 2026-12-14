using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// A person, room or piece of equipment appointments are booked against.
/// </summary>
public class XResource
{
    private string _name = "";
    private int _color = -1;
    private bool _visible = true;

    public XResource()
    {
    }

    public XResource(object id, string name, int colorSlot = -1)
    {
        Id = id;
        _name = name ?? "";
        _color = colorSlot;
    }

    internal XScheduler? Owner
 { get; set; }

    public object Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name
    {
        get => _name;
        set
        {
            _name = value ?? "";
            Owner?.OnResourcesChanged();
        }
    }

    /// <summary>
    /// Palette slot (0-7) used for this resource's header stripe; -1 uses its position.
    /// </summary>
    public int ColorSlot
    {
        get => _color;
        set
        {
            _color = Math.Clamp(value, -1, 7);
            Owner?.OnResourcesChanged();
        }
    }

    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            Owner?.OnResourcesChanged();
        }
    }

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph { get; set; } = "";

    public object? Tag
 { get; set; }

    public override string ToString() => _name;
}
