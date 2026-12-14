namespace XUI.Layout;

/// <summary>
/// A control with an optional label.
/// </summary>
public sealed class LayoutItem : LayoutElement
{
    private LayoutLabelPosition _labelPos = LayoutLabelPosition.Left;
    private LayoutSizeMode _sizeMode;
    private int _height;
    private int _minWidth;
    private bool _required;

    public LayoutItem(Control control, string text = "")
    {
        Control = control;
        Name = control.Name;
        base.Text = text;
        _height = 0;
    }

    public Control Control
 { get; }

    public LayoutLabelPosition LabelPosition
    {
        get => _labelPos;
        set
        {
            _labelPos = value;
            Changed();
        }
    }

    public LayoutSizeMode SizeMode
    {
        get => _sizeMode;
        set
        {
            _sizeMode = value;
            Changed();
        }
    }

    /// <summary>
    /// Height of the control (96-DPI pixels); 0 = the height the control had when it was added.
    /// </summary>
    public int Height
    {
        get => _height;
        set
        {
            _height = Math.Max(0, value);
            Changed();
        }
    }

    /// <summary>
    /// Smallest width of the control part (96-DPI pixels; 0 = 60).
    /// </summary>
    public int MinWidth
    {
        get => _minWidth;
        set
        {
            _minWidth = Math.Max(0, value);
            Changed();
        }
    }

    /// <summary>
    /// Marks the label with a red asterisk.
    /// </summary>
    public bool Required
    {
        get => _required;
        set
        {
            _required = value;
            Changed();
        }
    }

    /// <summary>
    /// The control's designed height (logical), remembered when the item was made.
    /// </summary>
    internal int DesignHeight
 { get; set; }
}
