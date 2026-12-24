using System.Collections;
using XUI.Editors;

namespace XUI.Navigation;

public partial class XTreeView
{
    private Control? _cellHost;
    private Func<object?>? _cellRead;

    /// <summary>
    /// The editor kind a cell uses (the column's EditorKind, or worked out from the value's type).
    /// </summary>
    public CellEditorKind ResolveEditor(XTreeNode node, XListColumn column)
    {
        if (column.EditorKind != CellEditorKind.Auto)
        {
            return column.EditorKind;
        }

        if (column.HasLookup)
        {
            return CellEditorKind.Lookup;
        }

        var type = CellType(node, column);
        if (type == typeof(bool))
        {
            return CellEditorKind.CheckBox;
        }

        if (type == typeof(DateTime) || type == typeof(DateOnly))
        {
            return CellEditorKind.Date;
        }

        if (type == typeof(TimeSpan) || type == typeof(TimeOnly))
        {
            return CellEditorKind.Time;
        }

        if (type == typeof(Color))
        {
            return CellEditorKind.Color;
        }

        if (IsNumericType(type) && !type.IsEnum)
        {
            return CellEditorKind.Number;
        }

        return CellEditorKind.TextBox;
    }

    /// <summary>
    /// Opens a typed editor (date, time, color, number, lookup) over a cell.
    /// </summary>
    private bool BeginTemplateEdit(XTreeNode node, XListColumn column, CellEditorKind kind, object? value, Type type)
    {
        Control editor;
        Func<object?> read;
        switch (kind)
        {
            case CellEditorKind.Date:
                {
                    var d = new XDatePicker
                    {
                        Value = value switch
                        {
                            DateTime dt => dt,
                            DateOnly od => od.ToDateTime(TimeOnly.MinValue),
                            _ => null
                        }
                    };
                    editor = d;
                    read = () => type == typeof(DateOnly) ? d.Value is DateTime v ? DateOnly.FromDateTime(v) : null : d.Value;
                    break;
                }

            case CellEditorKind.Time:
                {
                    var t = new XTimePicker
                    {
                        Value = value switch
                        {
                            TimeSpan ts => ts,
                            TimeOnly to => to.ToTimeSpan(),
                            DateTime dt => dt.TimeOfDay,
                            _ => TimeSpan.Zero
                        }
                    };
                    editor = t;
                    read = () => type == typeof(TimeOnly) ? TimeOnly.FromTimeSpan(t.Value) : t.Value;
                    break;
                }

            case CellEditorKind.Color:
                {
                    var c = new XColorPicker { Color = value is Color col ? col : Color.Empty };
                    editor = c;
                    read = () => c.Color;
                    break;
                }

            case CellEditorKind.Number:
                {
                    var n = new XNumericUpDown
                    {
                        Minimum = column.Minimum,
                        Maximum = column.Maximum,
                        DecimalPlaces = column.DecimalPlaces
                    };
                    try
                    {
                        n.Value = Math.Clamp(
                            Convert.ToDecimal(value ?? 0, System.Globalization.CultureInfo.CurrentCulture),
                            column.Minimum,
                            column.Maximum);
                    }
                    catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
                    {
                    }

                    editor = n;
                    read = () => n.Value;
                    break;
                }

            case CellEditorKind.Lookup:
                {
                    var l = new XLookupEdit
                    {
                        DisplayMember = column.LookupDisplayMember,
                        ValueMember = column.LookupValueMember
                    };
                    if (column.LookupDataSource == null)
                    {
                        // plain string choices: list them as values (a string's own properties would be the columns)
                        l.DisplayMember = l.ValueMember = nameof(LookupChoice.Text);
                        l.DataSource = column.LookupItems.Select(s => new LookupChoice(s)).ToList();
                    }
                    else
                    {
                        l.DataSource = column.LookupDataSource;
                    }

                    l.SelectedValue = value;
                    editor = l;
                    read = () => l.SelectedValue;
                    break;
                }

            default:
                return false;
        }

        _cellNode = node;
        _cellColumn = column;
        _cellType = type;
        _cellHost = editor;
        _cellRead = read;
        editor.Font = Font;
        editor.Leave += (_, _) => BeginInvoke(() =>
        {
            // a drop-down (calendar, palette, lookup list) takes focus without ending the edit
            if (_cellHost == editor && !editor.ContainsFocus && editor is not XEditBase { IsDropDownOpen: true })
            {
                CommitCellEdit();
            }
        });
        Controls.Add(editor);
        _editStartedAt = Environment.TickCount64;
        PositionCellEditor();
        editor.Focus();
        // lists and calendars open straight away: one click to pick
        if (editor is XLookupEdit or XColorPicker && editor is XEditBase eb)
        {
            BeginInvoke(eb.ShowDropDown);
        }

        Invalidate();
        return true;
    }

    /// <summary>
    /// Enter / Esc / Tab while a typed editor has focus.
    /// </summary>
    private bool TemplateKey(Keys keyData)
    {
        if (_cellHost == null || !_cellHost.ContainsFocus)
        {
            return false;
        }

        switch (keyData)
        {
            case Keys.Enter:
                if (CommitCellEdit())
                {
                    Focus();
                }

                return true;
            case Keys.Escape:
                CancelCellEdit();
                Focus();
                return true;
            case Keys.Tab or (Keys.Shift | Keys.Tab):
                if (CommitCellEdit())
                {
                    Focus();
                    MoveFocusColumn(keyData.HasFlag(Keys.Shift) ? -1 : 1, edit: true);
                }

                return true;
        }

        return false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) => TemplateKey(keyData) || base.ProcessCmdKey(ref msg, keyData);

    /// <summary>
    /// Text shown for a value: lookups show the item's display text, everything else the column format.
    /// </summary>
    public string CellText(XListColumn column, object? value)
    {
        if (column.HasLookup
            && column.LookupDisplayMember.Length > 0
            && column.LookupValueMember.Length > 0
            && value != null
            && column.LookupSource is IEnumerable items)
        {
            foreach (var item in items)
            {
                if (Equals(ColumnHeaderStrip.ReadField(item, column.LookupValueMember), value))
                {
                    return Convert.ToString(
                        ColumnHeaderStrip.ReadField(item, column.LookupDisplayMember),
                        System.Globalization.CultureInfo.CurrentCulture) ?? "";
                }
            }
        }

        if (value is Color c)
        {
            return c.IsEmpty ? "" : c.IsNamedColor ? c.Name : $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        }

        return column.Format(value);
    }
}
