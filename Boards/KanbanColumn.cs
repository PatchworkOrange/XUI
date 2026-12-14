using System.ComponentModel;

namespace XUI.Boards;

/// <summary>
/// A column (workflow stage) of the board.
/// </summary>
[TypeConverter(typeof(Design.NewObjectConverter<KanbanColumn>))]
public class KanbanColumn
{
    private string _key = string.Empty;
    private string _title = string.Empty;

    private int _wip;
    private int _color = -1;
    private bool _collapsed;
    private bool _allowDrop = true;
    private bool _visible = true;

    public KanbanColumn()
    {
    }

    public KanbanColumn(string key, string title, int wipLimit = 0)
    {
        _key = key ?? string.Empty;
        _title = title ?? string.Empty;
        _wip = Math.Max(0, wipLimit);
    }

    internal XKanban? Owner
 { get; set; }

    private void Changed() => Owner?.OnLayoutChanged();

    [DefaultValue("")]
    public string Key
    {
        get => _key;
        set
        {
            _key = value ?? string.Empty;
            Changed();
        }
    }

    [DefaultValue(""),
        Localizable(true)]
    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? string.Empty;
            Changed();
        }
    }

    /// <summary>
    /// Work-in-progress limit (0 = none).
    /// Over the limit the header turns amber; with EnforceWipLimits drops are refused.
    /// </summary>
    [DefaultValue(0)]
    public int WipLimit
    {
        get => _wip;
        set
        {
            _wip = Math.Max(0, value);
            Changed();
        }
    }

    /// <summary>
    /// Chart palette slot for the header accent; -1 = none.
    /// </summary>
    [DefaultValue(-1)]
    public int ColorSlot
    {
        get => _color;
        set
        {
            _color = Math.Clamp(value, -1, 7);
            Changed();
        }
    }

    [DefaultValue(false)]
    public bool Collapsed
    {
        get => _collapsed;
        set
        {
            if (_collapsed == value)
            {
                return;
            }

            _collapsed = value;
            Changed();
        }
    }

    [DefaultValue(true)]
    public bool AllowDrop
    {
        get => _allowDrop;
        set => _allowDrop = value;
    }

    /// <summary>
    /// Cards here are finished: their due dates are no longer flagged (a "Done" column).
    /// </summary>
    [DefaultValue(false)]
    public bool MarksComplete
    {
        get => _complete;
        set
        {
            _complete = value;
            Changed();
        }
    }

    private bool _complete;

    [DefaultValue(true)]
    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            Changed();
        }
    }

    [Browsable(false),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Tag
 { get; set; }

    public override string ToString() => _title;
}
