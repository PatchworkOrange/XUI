using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// One step of an <see cref="XStepper"/>.
/// </summary>
public class XStep
{
    private string _title;
    private string _description;
    private string _glyph = "";
    private StepState _state;

    internal XStepper? Owner
 { get; set; }

    public XStep(string title = "", string description = "")
    {
        _title = title;
        _description = description;
    }

    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? "";
            Owner?.Invalidate();
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            _description = value ?? "";
            Owner?.Invalidate();
        }
    }

    /// <summary>
    /// Icon-font glyph shown instead of the number.
    /// </summary>
    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Owner?.Invalidate();
        }
    }

    /// <summary>
    /// Auto = completed before the current step, pending after it.
    /// </summary>
    public StepState State
    {
        get => _state;
        set
        {
            _state = value;
            Owner?.Invalidate();
        }
    }

    public object? Tag
 { get; set; }

    public override string ToString() => _title;
}
