using System.Collections;
using System.ComponentModel;
using System.Globalization;
using XUI.Controls;
using XUI.Drawing;

namespace XUI.Navigation;

public partial class XTreeView
{
    private bool _allowCellEdit;
    private bool _renameArmed;
    private long _editStartedAt;
    private XListColumn? _focusColumn;
    private XListColumn? _renameColumn;
    private XListColumn? _cellColumn;
    private XTreeNode? _cellNode;
    private TextBox? _cellEditor;
    private Type? _cellType;
    private ToolTip? _cellTip;

    /// <summary>
    /// Tree-list cell editing: double-click (or slow-click / F2 on the focused cell) edits a value column; check-box
    /// columns toggle on click or Space; enum columns pick from a menu. Tab / Shift+Tab move between editable cells,
    /// Enter commits and Esc cancels. Values are written back to node[field], the bound item's property, or Values.
    /// </summary>
    [Category("Behavior"), DefaultValue(false), Description("Edit value columns in place (double-click, F2, Tab between cells).")]
    public bool AllowCellEdit
    {
        get => _allowCellEdit;
        set
        {
            _allowCellEdit = value;
            if (!value)
            {
                CancelCellEdit();
            }

            Invalidate();
        }
    }

    /// <summary>
    /// The column that F2, Space and Tab act on (the focused cell is outlined while cell editing is on).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XListColumn? FocusedColumn
    {
        get => _focusColumn;
        set
        {
            _focusColumn = value;
            Invalidate();
        }
    }

    /// <summary>
    /// True while a cell editor is open.
    /// </summary>
    [Browsable(false)]
    public bool IsEditingCell => _cellEditor != null || _cellHost != null;

    /// <summary>
    /// Raised before a cell value is written; cancel to reject it.
    /// </summary>
    public event EventHandler<TreeCellValueEventArgs>? CellValueChanging;

    /// <summary>
    /// Raised after a cell value was written.
    /// </summary>
    public event EventHandler<TreeCellValueEventArgs>? CellValueChanged;

    private XListColumn? TreeColumn => _columns?.FirstOrDefault(c => c.Visible);

    private XListColumn? ColumnAtX(int x)
    {
        if (!HasColumns)
        {
            return null;
        }

        Header.Layout(-_scrollX, 0, HeaderH, Width - (_vbar.Visible ? S(14) : 0));
        foreach (var (c, r) in Header.Rects)
        {
            if (x >= r.Left && x < r.Right)
            {
                return c;
            }
        }

        return null;
    }

    private Rectangle CellRect(XTreeNode n, XListColumn c)
    {
        int i = _rows.IndexOf(n);
        if (i < 0)
        {
            return Rectangle.Empty;
        }

        Header.Layout(-_scrollX, 0, HeaderH, Width - (_vbar.Visible ? S(14) : 0));
        var hr = Header.BoundsOf(c);
        var rr = RowRect(i);
        return Rectangle.FromLTRB(hr.Left, rr.Top, hr.Right, rr.Bottom);
    }

    /// <summary>
    /// Whether a value cell can be edited (cell editing on, column not read-only, node enabled, writable target).
    /// </summary>
    public bool CanEditCell(XTreeNode node, XListColumn column)
    {
        if (!_allowCellEdit || column.ReadOnly || !node.Enabled || !column.Visible || column == TreeColumn)
        {
            return false;
        }

        if (column.FieldName.Length > 0 && !node.TryGetField(column.FieldName, out _) && node.Tag != null && node.Tag is not IDictionary)
        {
            var pd = TypeDescriptor.GetProperties(node.Tag).Find(column.FieldName, true);
            return pd != null && !pd.IsReadOnly;
        }

        return true;
    }

    /// <summary>
    /// The type a cell edits as: the bound property's type, else the current value's type, else string.
    /// </summary>
    private Type CellType(XTreeNode node, XListColumn column)
    {
        if (column.FieldName.Length > 0 && !node.TryGetField(column.FieldName, out _) && node.Tag != null && node.Tag is not IDictionary
            && TypeDescriptor.GetProperties(node.Tag).Find(column.FieldName, true) is { } pd)
        {
            return Nullable.GetUnderlyingType(pd.PropertyType) ?? pd.PropertyType;
        }

        return GetValue(node, column)?.GetType() ?? typeof(string);
    }

    /// <summary>
    /// Writes a cell value (raising CellValueChanging / CellValueChanged): to node[field] when the node holds that field,
    /// else to the bound item's property (converted to its type), else Text for the tree column, else Values by position.
    /// Returns false when a handler rejected it or the conversion failed.
    /// </summary>
    public bool SetValue(XTreeNode node, XListColumn column, object? value) => SetValue(node, column, value, out _);

    private bool SetValue(XTreeNode node, XListColumn column, object? value, out string? error)
    {
        error = null;
        var old = GetValue(node, column);
        var args = new TreeCellValueEventArgs(node, column, old, value);
        CellValueChanging?.Invoke(this, args);
        if (args.Cancel)
        {
            error = args.ErrorText ?? "The value was rejected.";
            return false;
        }

        value = args.NewValue;
        var vis = Columns.Where(c => c.Visible).ToList();
        int index = vis.IndexOf(column);
        try
        {
            if (column.FieldName.Length > 0 && node.TryGetField(column.FieldName, out _))
            {
                node[column.FieldName] = value;
            }
            else if (column.FieldName.Length > 0 && node.Tag is IDictionary d)
            {
                d[column.FieldName] = value;
            }
            else if (column.FieldName.Length > 0
                && node.Tag != null
                && TypeDescriptor.GetProperties(node.Tag).Find(column.FieldName, true) is { } pd)
            {
                if (pd.IsReadOnly)
                {
                    error = "This value is read-only.";
                    return false;
                }

                pd.SetValue(node.Tag, ConvertTo(value, pd.PropertyType));
            }
            else if (index == 0)
            {
                node.Text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
            }
            else if (index > 0)
            {
                while (node.Values.Count < index)
                {
                    node.Values.Add(null);
                }

                node.Values[index - 1] = value;
            }
            else
            {
                return false;
            }
        }
        catch (Exception ex) when (ex is FormatException
            or InvalidCastException
            or ArgumentException
            or NotSupportedException
            or OverflowException
            or System.Reflection.TargetInvocationException)
        {
            error = (ex.InnerException ?? ex).Message;
            return false;
        }

        if (_sortColumn == column)
        {
            OnStructureChanged();
        }

        Invalidate();
        CellValueChanged?.Invoke(this, new TreeCellValueEventArgs(node, column, old, value));
        return true;
    }

    private static object? ConvertTo(object? value, Type type)
    {
        var u = Nullable.GetUnderlyingType(type);
        if (value == null || value is string { Length: 0 } && (u != null || !type.IsValueType && type != typeof(string)))
        {
            return u != null || !type.IsValueType ? null : Activator.CreateInstance(type);
        }

        var target = u ?? type;
        if (target.IsInstanceOfType(value))
        {
            return value;
        }

        if (value is string s)
        {
            var conv = TypeDescriptor.GetConverter(target);
            if (conv.CanConvertFrom(typeof(string)))
            {
                return conv.ConvertFromString(null, CultureInfo.CurrentCulture, s.Trim());
            }
        }

        return target.IsEnum ? Enum.ToObject(target, value) : System.Convert.ChangeType(value, target, CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Opens the editor for a value cell (a text box, or a menu for enums; check-box cells just toggle).
    /// </summary>
    public bool BeginCellEdit(XTreeNode node, XListColumn column)
    {
        if (!CanEditCell(node, column))
        {
            return false;
        }

        CommitEdit();
        CommitCellEdit();
        ScrollIntoView(node);
        _focusColumn = column;
        if (_focused != node)
        {
            Select(node, false, false);
        }

        EnsureColumnVisible(column);
        var value = GetValue(node, column);
        var type = CellType(node, column);
        if (value is bool b || type == typeof(bool))
        {
            SetValue(node, column, !(value is bool bv && bv));
            return true;
        }

        if (type.IsEnum && !type.IsDefined(typeof(FlagsAttribute), false) && column.EditorKind is CellEditorKind.Auto && !column.HasLookup)
        {
            ShowEnumMenu(node, column, type, value);
            return true;
        }

        var kind = ResolveEditor(node, column);
        if (kind == CellEditorKind.CheckBox)
        {
            SetValue(node, column, !(value is bool cv && cv));
            return true;
        }

        if (kind != CellEditorKind.TextBox && kind != CellEditorKind.Auto)
        {
            return BeginTemplateEdit(node, column, kind, value, type);
        }

        _cellNode = node;
        _cellColumn = column;
        _cellType = type;
        string text = value switch
        {
            null => "",
            IFormattable f when column.FormatString.Length > 0 && IsNumericType(type) => f.ToString(null, CultureInfo.CurrentCulture),
            IFormattable f => f.ToString(null, CultureInfo.CurrentCulture),
            _ => TypeDescriptor.GetConverter(value).ConvertToString(null, CultureInfo.CurrentCulture, value) ?? "",
        };
        _cellEditor = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Text = text,
            Font = Font,
            BackColor = Theme.InputBack,
            ForeColor = Theme.Text,
            TextAlign = column.Alignment,
        };
        _cellEditor.KeyDown += (_, e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.Enter:
                    e.SuppressKeyPress = true;
                    if (CommitCellEdit())
                    {
                        Focus();
                    }

                    break;
                case Keys.Escape:
                    e.SuppressKeyPress = true;
                    CancelCellEdit();
                    Focus();
                    break;
                case Keys.Tab:
                    e.SuppressKeyPress = true;
                    if (CommitCellEdit())
                    {
                        Focus();
                        MoveFocusColumn(e.Shift ? -1 : 1, edit: true);
                    }

                    break;
                case Keys.Up or Keys.Down when !e.Alt:
                    e.SuppressKeyPress = true;
                    if (CommitCellEdit())
                    {
                        Focus();
                        MoveRowAndEdit(e.KeyCode == Keys.Up ? -1 : 1);
                    }

                    break;
            }
        };
        _cellEditor.PreviewKeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Tab or Keys.Up or Keys.Down)
            {
                e.IsInputKey = true;
            }
        };
        _cellEditor.LostFocus += (_, _) => BeginInvoke(() =>
        {
            if (_cellEditor != null && !_cellEditor.Focused)
            {
                CommitCellEdit();
            }
        });
        Controls.Add(_cellEditor);
        _editStartedAt = Environment.TickCount64;
        PositionCellEditor();
        _cellEditor.Focus();
        _cellEditor.SelectAll();
        Invalidate();
        return true;
    }

    private static bool IsNumericType(Type t) => Type.GetTypeCode(t) is >= TypeCode.SByte and <= TypeCode.Decimal;

    private void ShowEnumMenu(XTreeNode node, XListColumn column, Type type, object? value)
    {
        var menu = new XContextMenuStrip();
        foreach (var v in Enum.GetValues(type))
        {
            var item = new ToolStripMenuItem(column.Format(v)) { Checked = Equals(v, value) };
            var captured = v;
            item.Click += (_, _) => SetValue(node, column, captured);
            menu.Items.Add(item);
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        var r = CellRect(node, column);
        menu.Show(this, new Point(r.Left, r.Bottom));
    }

    private void PositionCellEditor()
    {
        if (_cellHost != null && _cellNode != null && _cellColumn != null)
        {
            int hi = _rows.IndexOf(_cellNode);
            if (hi < _top || hi >= _top + Capacity)
            {
                _cellHost.Visible = false;
                return;
            }

            var hr = CellRect(_cellNode, _cellColumn);
            int hh = Math.Max(hr.Height - S(2), S(26));
            _cellHost.Visible = true;
            _cellHost.SetBounds(hr.Left + S(1), hr.Top + (hr.Height - hh) / 2, Math.Max(S(90), hr.Width - S(2)), hh);
            return;
        }

        if (_cellEditor == null || _cellNode == null || _cellColumn == null)
        {
            return;
        }

        int i = _rows.IndexOf(_cellNode);
        if (i < _top || i >= _top + Capacity)
        {
            _cellEditor.Visible = false;
            return;
        }

        var r = CellRect(_cellNode, _cellColumn);
        int h = _cellEditor.PreferredHeight;
        _cellEditor.Visible = true;
        _cellEditor.SetBounds(r.Left + S(3), r.Top + Math.Max(0, (r.Height - h) / 2), Math.Max(S(40), r.Width - S(6)), h);
    }

    /// <summary>
    /// Converts and writes the editor's text; keeps the editor open (with a tip) when the value is invalid.
    /// </summary>
    private bool CommitCellEdit()
    {
        if (_cellHost != null && _cellNode != null && _cellColumn != null && _cellRead != null)
        {
            // focus leaving the editor makes it parse what was typed; then read its value
            if (_cellHost.ContainsFocus)
            {
                Focus();
            }

            if (_cellHost == null)
            {
                return true;
            }

            var hnode = _cellNode;
            var hcol = _cellColumn;
            object? hv = _cellRead();
            if (Equals(hv, GetValue(hnode, hcol)))
            {
                CloseCellEditor();
                return true;
            }

            var host = _cellHost;
            _cellHost = null;
            bool hok = SetValue(hnode, hcol, hv, out var herr);
            _cellHost = host;
            CloseCellEditor();
            if (!hok)
            {
                _cellTip ??= new ToolTip
                {
                    ToolTipIcon = ToolTipIcon.Warning,
                    ToolTipTitle = "Invalid value"
                };
                var r = CellRect(hnode, hcol);
                _cellTip.Show(herr ?? "Invalid value.", this, r.Left, r.Bottom + S(2), 3000);
            }

            return hok;
        }

        if (_cellEditor == null || _cellNode == null || _cellColumn == null)
        {
            return true;
        }

        var node = _cellNode;
        var col = _cellColumn;
        var text = _cellEditor.Text;
        object? value;
        try
        {
            value = _cellType == null || _cellType == typeof(string) || _cellType == typeof(object) ? text : ConvertTo(text, _cellType);
        }
        catch (Exception ex)
        {
            return ShowCellError((ex.InnerException ?? ex).Message);
        }

        if (Equals(value, GetValue(node, col)))
        {
            CloseCellEditor();
            return true;
        }

        var ed = _cellEditor;
        _cellEditor = null; // re-entrancy guard: handlers may move focus
        bool ok = SetValue(node, col, value, out var error);
        _cellEditor = ed;
        if (!ok)
        {
            return ShowCellError(error ?? "Invalid value.");
        }

        CloseCellEditor();
        return true;
    }

    private bool ShowCellError(string message)
    {
        if (_cellEditor == null)
        {
            return false;
        }

        _cellTip ??= new ToolTip
        {
            ToolTipIcon = ToolTipIcon.Warning,
            ToolTipTitle = "Invalid value"
        };
        _cellTip.Show(message, _cellEditor, 0, _cellEditor.Height + S(2), 3000);
        _cellEditor.Focus();
        _cellEditor.SelectAll();
        return false;
    }

    /// <summary>
    /// Closes the cell editor without writing.
    /// </summary>
    public void CancelCellEdit() => CloseCellEditor();

    private void CloseCellEditor()
    {
        var ed = _cellEditor;
        var host = _cellHost;
        _cellEditor = null;
        _cellNode = null;
        _cellColumn = null;
        _cellType = null;
        _cellHost = null;
        _cellRead = null;
        if (ed != null)
        {
            _cellTip?.Hide(this);
        }

        if (ed != null)
        {
            Controls.Remove(ed);
            ed.Dispose();
        }

        if (host != null)
        {
            Controls.Remove(host);
            BeginInvoke(host.Dispose);
        }

        Invalidate();
    }

    /// <summary>
    /// Tab / Shift+Tab: the next or previous editable cell, wrapping onto the next or previous row.
    /// </summary>
    private void MoveFocusColumn(int dir, bool edit = false)
    {
        if (_focused == null || !HasColumns)
        {
            return;
        }

        var vis = Columns.Where(c => c.Visible).ToList();
        int row = _rows.IndexOf(_focused);
        int ci = _focusColumn == null ? (dir > 0 ? 0 : vis.Count) : vis.IndexOf(_focusColumn);
        for (int guard = 0; guard < vis.Count * Math.Max(1, _rows.Count) + 1; guard++)
        {
            ci += dir;
            if (ci < 0 || ci >= vis.Count)
            {
                row += dir;
                if (row < 0 || row >= _rows.Count)
                {
                    return;
                }

                ci = dir > 0 ? 0 : vis.Count - 1;
            }

            var n = _rows[row];
            if (!CanEditCell(n, vis[ci]))
            {
                continue;
            }

            _focusColumn = vis[ci];
            if (n != _focused)
            {
                Select(n, false, false);
            }

            ScrollIntoView(n);
            EnsureColumnVisible(vis[ci]);
            if (edit
                && ResolveEditor(n, vis[ci]) != CellEditorKind.CheckBox
                && !(CellType(n, vis[ci]).IsEnum && vis[ci].EditorKind == CellEditorKind.Auto && !vis[ci].HasLookup))
            {
                BeginCellEdit(n, vis[ci]);
            }

            Invalidate();
            return;
        }
    }

    private void MoveRowAndEdit(int dir)
    {
        if (_focused == null || _focusColumn == null)
        {
            return;
        }

        int row = _rows.IndexOf(_focused) + dir;
        if (row < 0 || row >= _rows.Count)
        {
            return;
        }

        var n = _rows[row];
        Select(n, false, false);
        if (CanEditCell(n, _focusColumn))
        {
            BeginCellEdit(n, _focusColumn);
        }
    }

    private void EnsureColumnVisible(XListColumn c)
    {
        if (!_hbar.Visible)
        {
            return;
        }

        Header.Layout(-_scrollX, 0, HeaderH, Width - (_vbar.Visible ? S(14) : 0));
        var r = Header.BoundsOf(c);
        int view = Width - (_vbar.Visible ? S(14) : 0);
        int nx = _scrollX;
        if (r.Right > view)
        {
            nx += r.Right - view;
        }

        if (r.Left - (nx - _scrollX) < 0)
        {
            nx += r.Left - (nx - _scrollX);
        }

        nx = Math.Clamp(nx, 0, Math.Max(0, _hbar.Maximum - _hbar.LargeChange + 1));
        if (nx == _scrollX)
        {
            return;
        }

        _scrollX = nx;
        _hbar.Value = nx;
        PositionEditor();
        PositionCellEditor();
    }

    /// <summary>
    /// Outlines the focused value cell while cell editing is on.
    /// </summary>
    private void PaintFocusedCell(Graphics g, XTreeNode n, Rectangle rr)
    {
        if (!_allowCellEdit
            || n != _focused
            || _focusColumn == null
            || _focusColumn == TreeColumn
            || _cellEditor != null
            || _cellHost != null
            || !(Focused || ContainsFocus))
        {
            return;
        }

        var hr = Header.BoundsOf(_focusColumn);
        if (hr.IsEmpty)
        {
            return;
        }

        var r = Rectangle.FromLTRB(hr.Left + S(2), rr.Top + S(2), hr.Right - S(2), rr.Bottom - S(2));
        Painter.DrawShape(g, Theme.Accent, S(1.5f), r, S(4f), CornerShape);
    }
}
