using System.ComponentModel;

namespace XUI.Boards;

/// <summary>
/// A horizontal band across all columns (a team, a project, a priority class…).
/// </summary>
[TypeConverter(typeof(Design.NewObjectConverter<KanbanSwimlane>))]
public class KanbanSwimlane
{
    private string _key = string.Empty;
    private string _title = string.Empty;

    private bool _collapsed;

    public KanbanSwimlane()
    {
    }

    public KanbanSwimlane(string key, string title)
    {
        _key = key ?? string.Empty;
        _title = title ?? string.Empty;
    }

    internal XKanban? Owner
 { get; set; }

    [DefaultValue("")]
    public string Key
    {
        get => _key;
        set
        {
            _key = value ?? string.Empty;
            Owner?.OnLayoutChanged();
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
            Owner?.OnLayoutChanged();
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
            Owner?.OnLayoutChanged();
        }
    }

    [Browsable(false),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Tag
 { get; set; }

    public override string ToString() => _title;
}
