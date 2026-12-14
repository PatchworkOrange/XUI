using System.ComponentModel;

namespace XUI.Boards;

/// <summary>
/// A card on an <see cref="XKanban"/> board. 
/// Its place is <see cref="ColumnKey"/> (+ <see cref="SwimlaneKey"/>); the order of
/// <see cref="XKanban.Cards"/> is the order inside a column.
/// </summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public partial class KanbanCard
{
    private string _title = string.Empty;
    private string _description = string.Empty;
    private string _column = string.Empty;
    private string _lane = string.Empty;
    private string _assignee = string.Empty;

    private DateTime? _due;
    private KanbanPriority _priority;
    private string[] _tags = [];
    private int _color = -1;
    private int _done;
    private int _total;
    private int _comments;

    public KanbanCard()
    {
    }

    public KanbanCard(string title, string columnKey, string swimlaneKey = "")
    {
        _title = title ?? string.Empty;
        _column = columnKey ?? string.Empty;
        _lane = swimlaneKey ?? string.Empty;
    }

    internal XKanban? Owner
 { get; set; }

    private void Changed(bool layout = true) => Owner?.OnCardChanged(this, layout);

    /// <summary>
    /// Identifier (a database key, say). Not used by the board.
    /// </summary>
    public object? Id
 { get; set; }

    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? string.Empty;
            Changed();
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            _description = value ?? string.Empty;
            Changed();
        }
    }

    public string ColumnKey
    {
        get => _column;
        set
        {
            _column = value ?? string.Empty;
            Changed();
        }
    }

    public string SwimlaneKey
    {
        get => _lane;
        set
        {
            _lane = value ?? string.Empty;
            Changed();
        }
    }

    /// <summary>
    /// Person's name; the card shows their initials in a colored circle.
    /// </summary> 
    public string Assignee
    {
        get => _assignee;
        set
        {
            _assignee = value ?? string.Empty;
            Changed();
        }
    }

    public DateTime? DueDate
    {
        get => _due;
        set
        {
            _due = value?.Date;
            Changed();
        }
    }

    public KanbanPriority Priority
    {
        get => _priority;
        set
        {
            _priority = value;
            Changed(false);
        }
    }

    /// <summary>
    /// Labels drawn as chips (each word keeps its color).
    /// </summary>
    public string[] Tags
    {
        get => _tags;
        set
        {
            _tags = value?.Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim())
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .ToArray() ?? [];
            Changed();
        }
    }

    /// <summary>
    /// Chart palette slot (0-7) for the stripe on the left; -1 = none.
    /// </summary>
    public int ColorSlot
    {
        get => _color;
        set
        {
            _color = Math.Clamp(value, -1, 7);
            Changed(false);
        }
    }

    public int ChecklistDone
    {
        get => _done;
        set
        {
            _done = Math.Max(0, value);
            Changed(false);
        }
    }

    public int ChecklistTotal
    {
        get => _total;
        set
        {
            _total = Math.Max(0, value);
            Changed();
        }
    }

    public int Comments
    {
        get => _comments;
        set
        {
            _comments = Math.Max(0, value);
            Changed();
        }
    }

    public object? Tag
 { get; set; }

    [Browsable(false)]
    public bool IsOverdue => _due is DateTime d && d < DateTime.Today && !IsComplete;

    [Browsable(false)]
    public bool IsComplete => _total > 0 && _done >= _total;

    internal KanbanCard CloneValues()
    {
        var c = (KanbanCard)MemberwiseClone();
        c._fields = new Dictionary<string, object?>(_fields, StringComparer.OrdinalIgnoreCase);
        return c;
    }

    internal void CopyValues(KanbanCard s)
    {
        _title = s._title;
        _description = s._description;
        _column = s._column;
        _lane = s._lane;
        _assignee = s._assignee;
        _due = s._due;
        _priority = s._priority;
        _tags = s._tags;
        _color = s._color;
        _done = s._done;
        _total = s._total;
        _comments = s._comments;

        _fields = new Dictionary<string, object?>(s._fields, StringComparer.OrdinalIgnoreCase);
        Created = s.Created;
    }

    public override string ToString() => _title;
}
