using System.Collections;
using System.ComponentModel;
using System.Drawing.Design;
using System.Globalization;

namespace XUI.Boards;

public partial class XKanban
{
    #region Data binding

    private const string MemberEditor = "System.Windows.Forms.Design.DataMemberFieldEditor, System.Design";

    private object? _dataSource;
    private string _dataMember = string.Empty;
    private IList? _list;
    private IBindingList? _bindingList;
    private PropertyDescriptorCollection? _props;
    private bool _readingData;
    private bool _writingData;
    private bool _autoColumns = true;
    private readonly Dictionary<string, string> _members = new(StringComparer.Ordinal);

    /// <summary>
    /// A bound row refused a value (wrong type, read-only column…). The card keeps the new value.
    /// </summary>
    public event EventHandler<KanbanDataErrorEventArgs>? DataError;

    /// <summary>
    /// The rows to show as cards: a DataTable / DataSet, BindingSource, BindingList, List of your objects, any IList.
    /// Map the fields with the *Member properties. Moves and edits on the board are written back to the rows.
    /// </summary>
    [Category("Data"),
        DefaultValue(null),
        AttributeProvider(typeof(IListSource)),
        RefreshProperties(RefreshProperties.Repaint)]
    [Description("The rows to show as cards (DataTable, BindingSource, BindingList, List of objects…).")]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            if (ReferenceEquals(_dataSource, value))
            {
                return;
            }

            _dataSource = value;
            Rebind();
        }
    }

    [Category("Data"),
        DefaultValue(""),
        Description("The table or list inside DataSource (for a DataSet, say).")]
    [Editor("System.Windows.Forms.Design.DataMemberListEditor, System.Design",
        typeof(UITypeEditor))]
    public string DataMember
    {
        get => _dataMember;
        set
        {
            _dataMember = value ?? string.Empty;
            Rebind();
        }
    }

    private string M(string key) => _members.GetValueOrDefault(key, "");

    private void SetM(string key, string? value)
    {
        _members[key] = value ?? "";
        Rebind();
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor)),
        Description("Field with the card title.")]
    public string TitleMember
    {
        get => M("Title");
        set => SetM("Title", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor)),
        Description("Field with the column key (moving a card writes the new key back).")]
    public string ColumnMember
    {
        get => M("Column");
        set => SetM("Column", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor)),
        Description("Field with the swimlane key.")]
    public string SwimlaneMember
    {
        get => M("Lane");
        set => SetM("Lane", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor))]
    public string IdMember
    {
        get => M("Id");
        set => SetM("Id", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor))]
    public string DescriptionMember
    {
        get => M("Description");
        set => SetM("Description", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor))]
    public string AssigneeMember
    {
        get => M("Assignee");
        set => SetM("Assignee", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor))]
    public string DueDateMember
    {
        get => M("Due");
        set => SetM("Due", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor)),
        Description("Field with the priority (the enum, its number 0-4 or its name).")]
    public string PriorityMember
    {
        get => M("Priority");
        set => SetM("Priority", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,

        typeof(UITypeEditor)), Description("Field with the tags (comma-separated text or a string array).")]
    public string TagsMember
    {
        get => M("Tags");
        set => SetM("Tags", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor)),
        Description("Field with the stripe color slot (0-7, -1 none).")]
    public string ColorMember
    {
        get => M("Color");
        set => SetM("Color", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor))]
    public string ChecklistDoneMember
    {
        get => M("Done");
        set => SetM("Done", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor))]
    public string ChecklistTotalMember
    {
        get => M("Total");
        set => SetM("Total", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor))]
    public string CommentsMember
    {
        get => M("Comments");
        set => SetM("Comments", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor)),
        Description("Number field that keeps the card order; the board renumbers it after moves.")]
    public string OrderMember
    {
        get => M("Order");
        set => SetM("Order", value);
    }

    [Category("Data"),
        DefaultValue(""),
        Editor(MemberEditor,
        typeof(UITypeEditor)),
        Description("Date the card was created (its age).")]
    public string CreatedMember
    {
        get => M("Created");
        set => SetM("Created", value);
    }

    /// <summary>
    /// When bound and no columns are defined, makes a column for each distinct column value.
    /// </summary>
    [Category("Data"), DefaultValue(true), Description("When bound and no columns are defined, make a column for each distinct column value.")]
    public bool AutoCreateColumns
    {
        get => _autoColumns;
        set
        {
            _autoColumns = value;
            Rebind();
        }
    }

    [Browsable(false)]
    public bool IsBound => _list != null;

    /// <summary>
    /// Reloads every card from the data source (call it after changing a list that sends no notifications).
    /// </summary>
    public void Rebind()
    {
        _bindingList?.ListChanged -= OnListChanged;

        _bindingList = null;
        _list = null;
        _props = null;

        if (_dataSource == null || DesignMode && _dataSource is not IList)
        {
            if (_dataSource == null && _wasBound)
            {
                Cards.Clear();
                _wasBound = false;
            }

            return;
        }

        object? listObj;
        try
        {
            listObj = ListBindingHelper.GetList(_dataSource, _dataMember);
        }
        catch (ArgumentException)
        {
            return;
        }

        if (listObj is not IList list)
        {
            return;
        }

        _list = list;
        _props = ListBindingHelper.GetListItemProperties(_dataSource, _dataMember, null);
        _bindingList = list as IBindingList;
        _bindingList?.ListChanged += OnListChanged;
        _wasBound = true;

        ReloadCards();
    }

    private bool _wasBound;

    private PropertyDescriptor? Prop(string key) => M(key) is { Length: > 0 } name
        ? _props?.Find(name, true)
        : null;

    private void ReloadCards()
    {
        if (_list == null)
        {
            return;
        }

        _readingData = true;

        try
        {
            var keep = SelectedCards.Select(c => c.DataItem).ToHashSet();
            var cards = new List<(KanbanCard Card, double Order, int Index)>();

            for (int i = 0; i < _list.Count; i++)
            {
                var row = _list[i];
                if (row == null)
                {
                    continue;
                }

                var card = new KanbanCard { DataItem = row };
                ReadRow(card, row);

                double order = Prop("Order")
                    is { } op
                    && ToDouble(op.GetValue(row))
                    is double o ? o : i;

                cards.Add((card, order, i));
            }

            var ordered = cards
                .OrderBy(x => x.Order)
                .ThenBy(x => x.Index)
                .Select(x => x.Card)
                .ToList();

            if (_autoColumns && Columns.Count == 0)
            {
                foreach (var key in ordered.Select(c => c.ColumnKey).Where(k => k.Length > 0).Distinct())
                {
                    Columns.Add(new KanbanColumn(key, key));
                }
            }

            Cards.Clear();
            Cards.AddRange(ordered);

            foreach (var c in Cards.Where(c => keep.Contains(c.DataItem)))
            {
                _selection.Add(c);
            }
        }

        finally
        {
            _readingData = false;
        }

        OnLayoutChanged();
    }

    /// <summary>
    /// Copies a row into a card (no notifications).
    /// </summary>
    private void ReadRow(KanbanCard card, object row)
    {
        object? V(string key) => Prop(key) is { } p ?
            p.GetValue(row) is var v && v is not DBNull ? v : null : null;

        string S(string key) =>
            Convert.ToString(V(key),
            CultureInfo.CurrentCulture) ?? string.Empty;

        var was = card.Owner;
        card.Owner = null;

        try
        {
            if (Prop("Title") != null)
            {
                card.Title = S("Title");
            }

            if (Prop("Column") != null)
            {
                card.ColumnKey = S("Column");
            }

            if (Prop("Lane") != null)
            {
                card.SwimlaneKey = S("Lane");
            }

            if (Prop("Id") != null)
            {
                card.Id = V("Id");
            }

            if (Prop("Description") != null)
            {
                card.Description = S("Description");
            }

            if (Prop("Assignee") != null)
            {
                card.Assignee = S("Assignee");
            }

            if (Prop("Due") != null)
            {
                card.DueDate = V("Due") is DateTime d
                                    ? d
                                    : DateTime.TryParse(S("Due"), CultureInfo.CurrentCulture,
                                        DateTimeStyles.None, out var pd) ? pd : null;
            }

            if (Prop("Priority") != null)
            {
                card.Priority = ToPriority(V("Priority"));
            }

            if (Prop("Tags") != null)
            {
                card.Tags = V("Tags")
                                    is IEnumerable<string> ts ? [.. ts] : S("Tags").Split([',', ';'],
                                        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }

            if (Prop("Color") != null)
            {
                card.ColorSlot = ToInt(V("Color"), -1);
            }

            if (Prop("Done") != null)
            {
                card.ChecklistDone = ToInt(V("Done"), 0);
            }

            if (Prop("Total") != null)
            {
                card.ChecklistTotal = ToInt(V("Total"), 0);
            }

            if (Prop("Comments") != null)
            {
                card.Comments = ToInt(V("Comments"), 0);
            }

            if (Prop("Created") != null && V("Created") is DateTime cr)
            {
                card.Created = cr;
            }

#pragma warning disable IDE0042 // Deconstruct variable declaration
            foreach (var f in ParsedFields)
            {
                if (_props?.Find(f.Field, true) is { } fp)
                {
                    card.SetFieldSilently(f.Field, fp.GetValue(row));
                }
            }
#pragma warning restore IDE0042 // Deconstruct variable declaration
        }

        finally
        {
            card.Owner = was;
        }
    }

    /// <summary>
    /// Writes a card's values to its row (only the mapped fields that changed).
    /// </summary>
    private void WriteRow(KanbanCard card)
    {
        if (_list == null || card.DataItem is not { } row || _readingData)
        {
            return;
        }

        _writingData = true;

        try
        {
            void W(string key, object? value)
            {
                if (Prop(key) is not { } p)
                {
                    return;
                }

                try
                {
                    var current = p.GetValue(row);
                    // data rows store "no value" as DBNull, not as a default date / number
                    var v = value == null && (row is System.Data.DataRowView || current is DBNull)
                        ? DBNull.Value
                        : ConvertFor(value, p.PropertyType);

                    if (Equals(current is DBNull ? null : current, v is DBNull ? null : v))
                    {
                        return;
                    }

                    if (p.IsReadOnly)
                    {
                        throw new InvalidOperationException($"{p.Name} is read-only.");
                    }

                    p.SetValue(row, v);
                }
                catch (Exception ex)
                    when (ex is FormatException
                    or InvalidCastException
                    or ArgumentException
                    or NotSupportedException
                    or InvalidOperationException)
                {
                    DataError?.Invoke(this, new KanbanDataErrorEventArgs(card, M(key), ex));
                }
            }

            W("Title", card.Title);
            W("Column", card.ColumnKey);
            W("Lane", card.SwimlaneKey);
            W("Description", card.Description);
            W("Assignee", card.Assignee);

            W("Due", card.DueDate);
            W("Priority", card.Priority);
            W("Tags", card.Tags);
            W("Color", card.ColorSlot);
            W("Done", card.ChecklistDone);

            W("Total", card.ChecklistTotal);
            W("Comments", card.Comments);

            (row as IEditableObject)?.EndEdit();
        }
        finally
        {
            _writingData = false;
        }
    }

    /// <summary>
    /// OrderMember: renumbers every row 0, 1, 2… in board order.
    /// </summary>
    private void WriteOrder()
    {
        if (_list == null || Prop("Order") is not { IsReadOnly: false } p)
        {
            return;
        }

        _writingData = true;

        try
        {
            for (int i = 0; i < Cards.Count; i++)
            {
                if (Cards[i].DataItem is { } row && ToDouble(p.GetValue(row)) != i)
                {
                    try
                    {
                        p.SetValue(row, ConvertFor(i, p.PropertyType));
                        (row as IEditableObject)?.EndEdit();
                    }
                    catch (Exception ex)
                        when (ex is FormatException
                        or InvalidCastException
                        or ArgumentException)
                    {
                        DataError?.Invoke(this, new KanbanDataErrorEventArgs(Cards[i], OrderMember, ex));
                    }
                }
            }
        }

        finally
        {
            _writingData = false;
        }
    }

    /// <summary>
    /// A card added on the board becomes a new row.
    /// </summary>
    private void AddRow(KanbanCard card)
    {
        if (_list == null || card.DataItem != null || _readingData)
        {
            return;
        }

        _writingData = true;
        try
        {
            object? row = null;
            if (_bindingList is { AllowNew: true })
            {
                row = _bindingList.AddNew();
            }
            else if (!_list.IsFixedSize && !_list.IsReadOnly
                && ListBindingHelper.GetListItemType(_list) is { } t
                && t.GetConstructor(Type.EmptyTypes) != null)
            {
                row = Activator.CreateInstance(t);
                _list.Add(row);
            }

            if (row == null)
            {
                return;
            }

            card.DataItem = row;
        }
        catch (Exception ex)
            when (ex is InvalidOperationException
            or NotSupportedException
            or ArgumentException)
        {
            DataError?.Invoke(this, new KanbanDataErrorEventArgs(card, "", ex));
            return;
        }
        finally
        {
            _writingData = false;
        }

        WriteRow(card);
        WriteOrder();
    }

    private void RemoveRow(KanbanCard card)
    {
        if (_list == null || card.DataItem is not { } row)
        {
            return;
        }

        _writingData = true;

        try
        {
            if (!_list.IsFixedSize && !_list.IsReadOnly)
            {
                _list.Remove(row);
            }
        }
        catch (Exception ex)
            when (ex is InvalidOperationException
            or NotSupportedException
            or ArgumentException)
        {
            DataError?.Invoke(this, new KanbanDataErrorEventArgs(card, "", ex));
        }
        finally
        {
            _writingData = false;
        }
    }

    /// <summary>
    /// After undo / redo: rows follow the cards (re-adding or removing rows as needed).
    /// </summary>
    private void SyncAllToData()
    {
        if (_list == null)
        {
            return;
        }

        foreach (var c in Cards.ToList())
        {
            if (c.DataItem != null && !_list.Contains(c.DataItem))
            {
                c.DataItem = null;
            }

            if (c.DataItem == null)
            {
                AddRow(c);
            }
            else
            {
                WriteRow(c);
            }
        }

        var alive = Cards.Select(c => c.DataItem).ToHashSet();
        _writingData = true;

        try
        {
            foreach (var row in _list
                .Cast<object>()
                .Where(r => !alive.Contains(r))
                .ToList())
            {
                if (!_list.IsFixedSize && !_list.IsReadOnly)
                {
                    _list.Remove(row);
                }
            }
        }
        finally
        {
            _writingData = false;
        }

        WriteOrder();
    }

    private void OnListChanged(object? sender, ListChangedEventArgs e)
    {
        if (_writingData || _list == null)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => OnListChanged(sender, e));
            return;
        }

        switch (e.ListChangedType)
        {
            case ListChangedType.ItemChanged when e.NewIndex >= 0 && e.NewIndex < _list.Count:
                {
                    var row = _list[e.NewIndex];
                    var card = Cards.FirstOrDefault(c => ReferenceEquals(c.DataItem, row));
                    if (card == null)
                    {
                        ReloadCards();
                        return;
                    }

                    _readingData = true;

                    try
                    {
                        ReadRow(card, row!);
                    }
                    finally
                    {
                        _readingData = false;
                    }

                    OnLayoutChanged();
                    break;
                }

            case ListChangedType.ItemAdded when e.NewIndex >= 0 && e.NewIndex < _list.Count:
                {
                    var row = _list[e.NewIndex];
                    if (row == null || Cards.Any(c => ReferenceEquals(c.DataItem, row)))
                    {
                        return;
                    }

                    var card = new KanbanCard { DataItem = row };
                    _readingData = true;

                    try
                    {
                        ReadRow(card, row);
                        Cards.Add(card);
                    }
                    finally
                    {
                        _readingData = false;
                    }

                    OnLayoutChanged();
                    break;
                }

            case ListChangedType.ItemDeleted:
                {
                    var alive = _list.Cast<object>().ToHashSet();
                    _readingData = true;
                    try
                    {
                        foreach (var c in Cards.Where(c => c.DataItem != null
                        && !alive.Contains(c.DataItem)).ToList())
                        {
                            Cards.Remove(c);
                        }
                    }

                    finally
                    {
                        _readingData = false;
                    }

                    break;
                }

            default:
                ReloadCards();
                break;
        }
    }

    // ---- conversions ----

    private static KanbanPriority ToPriority(object? v) => v switch
    {
        KanbanPriority p => p,
        null => KanbanPriority.None,
        string s when Enum.TryParse<KanbanPriority>(s, true, out var p) => p,
        string s when int.TryParse(s, out int n) => (KanbanPriority)Math.Clamp(n, 0, 4),
        string => KanbanPriority.None,
        IConvertible c => (KanbanPriority)Math.Clamp(c.ToInt32(CultureInfo.InvariantCulture), 0, 4),
        _ => KanbanPriority.None,
    };

    private static int ToInt(object? v, int fallback) => v switch
    {
        null => fallback,
        int i => i,

        string s => int.TryParse(s, NumberStyles.Integer, CultureInfo.CurrentCulture, out int n)
        ? n
        : fallback,

        IConvertible c => c.ToInt32(CultureInfo.InvariantCulture),
        _ => fallback,
    };

    private static double? ToDouble(object? v) => v switch
    {
        null or DBNull => null,
        IConvertible c => c.ToDouble(CultureInfo.InvariantCulture),
        _ => null,
    };

    /// <summary>
    /// A board value in the row field's type (enum, number, text, nullable date, string array…).
    /// </summary>
    internal static object? ConvertFor(object? value, Type target)
    {
        var t = Nullable.GetUnderlyingType(target) ?? target;
        bool nullable = !target.IsValueType || Nullable.GetUnderlyingType(target) != null;
        if (value == null)
        {
            return target == typeof(string)
                ? string.Empty : nullable
                ? null : Activator.CreateInstance(t);
        }

        if (t.IsInstanceOfType(value))
        {
            return value;
        }

        if (value is string[] arr)
        {
            return t == typeof(string)
                ? string.Join(", ", arr)
                : t.IsAssignableFrom(typeof(List<string>))
                    ? arr.ToList()
                    : string.Join(", ", arr);
        }

        if (value is KanbanPriority pr)
        {
            if (t == typeof(string))
            {
                return pr.ToString();
            }

            if (t.IsEnum)
            {
                return Enum.ToObject(t, (int)pr);
            }

            return Convert.ChangeType((int)pr, t, CultureInfo.InvariantCulture);
        }

        if (t.IsEnum)
        {
            return value is string es ? Enum.Parse(t, es, true) : Enum.ToObject(t, value);
        }

        if (t == typeof(string))
        {
            return Convert.ToString(value, CultureInfo.CurrentCulture);
        }

        if (t == typeof(object))
        {
            return value;
        }

        var conv = TypeDescriptor.GetConverter(t);

        if (value is string s2 && conv.CanConvertFrom(typeof(string)))
        {
            return conv.ConvertFromString(null, CultureInfo.CurrentCulture, s2);
        }

        return Convert.ChangeType(value, t, CultureInfo.InvariantCulture);
    }

    #endregion
}
