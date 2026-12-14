using System.ComponentModel;

namespace XUI.Editors;

public partial class XRichTextEditor
{
    // RichEdit 8 tables: the text holds U+FFF9 CR at each row start, U+0007 at the end of each cell and U+FFFB CR at
    // each row end. WM_GETTEXT hides them, so positions come from the raw text (EM_GETTEXTEX with GT_RAWTEXT).
    private const char RowStart = '￹';

    private const char RowEnd = '￻';
    private const char CellEnd = '\u0007';
    private const int EM_GETTEXTEX = WM_USER + 94;
    private const int EM_INSERTTABLE = WM_USER + 232;
    private const int EM_GETTABLEPARMS = WM_USER + 265;
    private const int EM_SETTABLEPARMS = WM_USER + 307;
    private const int GT_RAWTEXT = 4;

    private Color _tableBorder = Color.FromArgb(0x8C, 0x8C, 0x8C);

    /// <summary>
    /// Border color of new tables (a document color: it prints and exports as it is).
    /// </summary>
    [Category("Appearance"), Description("Border color of tables inserted from the toolbar or InsertTable.")]
    public Color TableBorderColor
    {
        get => _tableBorder;
        set => _tableBorder = value.IsEmpty ? Color.FromArgb(0x8C, 0x8C, 0x8C) : value;
    }

    private bool ShouldSerializeTableBorderColor() => _tableBorder != Color.FromArgb(0x8C, 0x8C, 0x8C);
    private void ResetTableBorderColor() => TableBorderColor = Color.Empty;

    /// <summary>
    /// The document text with table marks (positions match SelectionStart / Select).
    /// </summary>
    public unsafe string GetRawText()
    {
        if (!_box.IsHandleCreated)
        {
            return _box.Text;
        }

        int n = _box.TextLength + 2;
        var buf = new char[n + 1];
        var gt = new GETTEXTEX
        {
            cb = (n + 1) * 2,
            flags = GT_RAWTEXT,
            codepage = 1200
        };
        fixed (char* b = buf)
        {
            int got = (int)SendMessageW(_box.Handle, EM_GETTEXTEX, (nint)(&gt), (nint)b);
            return new string(buf, 0, Math.Clamp(got, 0, n));
        }
    }

    /// <summary>
    /// Raw text of a RichTextBox with table marks (for the spell checker, find and replace).
    /// </summary>
    internal static unsafe string RawTextOf(RichTextBox box)
    {
        if (!box.IsHandleCreated)
        {
            return box.Text;
        }

        int n = box.TextLength + 2;
        var buf = new char[n + 1];
        var gt = new GETTEXTEX
        {
            cb = (n + 1) * 2,
            flags = GT_RAWTEXT,
            codepage = 1200
        };
        fixed (char* b = buf)
        {
            int got = (int)SendMessageW(box.Handle, EM_GETTEXTEX, (nint)(&gt), (nint)b);
            return new string(buf, 0, Math.Clamp(got, 0, n));
        }
    }

    #region Table structure

    /// <summary>
    /// The row holding a position, or null.
    /// </summary>
    private static TableRow? RowAt(string raw, int pos)
    {
        if (pos < 0 || pos > raw.Length)
        {
            return null;
        }

        int depth = 0;
        for (int i = Math.Min(pos, raw.Length - 1); i >= 0; i--)
        {
            if (raw[i] == RowEnd && i < pos)
            {
                depth++;
            }
            else if (raw[i] == RowStart)
            {
                if (depth == 0)
                {
                    int e = raw.IndexOf(RowEnd, pos);
                    if (e < 0)
                    {
                        return null;
                    }

                    int end = Math.Min(raw.Length, e + 2);
                    return pos < end ? new TableRow(i, end) : null;
                }

                depth--;
            }
        }

        return null;
    }

    /// <summary>
    /// All rows of the table holding a position (consecutive rows).
    /// </summary>
    private static List<TableRow> TableAt(string raw, int pos)
    {
        var list = new List<TableRow>();
        if (RowAt(raw, pos) is not { } row)
        {
            return list;
        }

        list.Add(row);
        var cur = row;
        while (cur.Start >= 2 && raw[cur.Start - 2] == RowEnd && RowAt(raw, cur.Start - 2) is { } prev)
        {
            list.Insert(0, prev);
            cur = prev;
        }

        cur = row;
        while (cur.End < raw.Length && raw[cur.End] == RowStart && RowAt(raw, cur.End) is { } next)
        {
            list.Add(next);
            cur = next;
        }

        return list;
    }

    /// <summary>
    /// Content ranges of a row's cells ([start, end) each, end = its U+0007).
    /// </summary>
    private static List<(int Start, int End)> CellsOf(string raw, TableRow row)
    {
        var cells = new List<(int, int)>();
        int p = row.Start + 2;
        for (int i = p; i < row.End; i++)
        {
            if (raw[i] == RowEnd)
            {
                break;
            }

            if (raw[i] == CellEnd)
            {
                cells.Add((p, i));
                p = i + 1;
            }
        }

        return cells;
    }

    /// <summary>
    /// The cell the caret is in, or null outside tables.
    /// </summary>
    [Browsable(false)]
    public RichTableCell? CurrentTableCell
    {
        get
        {
            if (!_box.IsHandleCreated)
            {
                return null;
            }

            var raw = GetRawText();
            int pos = _box.SelectionStart;
            var rows = TableAt(raw, pos);
            if (rows.Count == 0)
            {
                return null;
            }

            int r = rows.FindIndex(x => pos >= x.Start && pos < x.End);
            var cells = CellsOf(raw, rows[r]);
            int c = Math.Max(0, cells.FindIndex(x => pos <= x.End));
            if (c < 0 || cells.Count == 0)
            {
                c = 0;
            }

            return new RichTableCell(r, c, rows.Count, cells.Count);
        }
    }

    [Browsable(false)]
    public bool IsInTable => CurrentTableCell != null;

    private unsafe (TABLEROWPARMS Row, TABLECELLPARMS[] Cells)? GetRowParams(int rowStart)
    {
        var cells = new TABLECELLPARMS[63];
        var row = new TABLEROWPARMS
        {
            cbRow = (byte)sizeof(TABLEROWPARMS),
            cbCell = (byte)sizeof(TABLECELLPARMS),
            cCell = 63,
            cRow = 1,
            cpStartRow = rowStart,
            bTableLevel = 1
        };
        nint hr;
        fixed (TABLECELLPARMS* pc = cells)
        {
            hr = SendMessageW(_box.Handle, EM_GETTABLEPARMS, (nint)(&row), (nint)pc);
        }

        if (hr != 0)
        {
            return null;
        }

        return (row, cells[..row.cCell]);
    }

    private unsafe bool SetRowParams(TABLEROWPARMS row, TABLECELLPARMS[] cells, int insertOrDeleteAt)
    {
        row.cCell = (byte)cells.Length;
        row.cRow = 1;
        row.iCell = (byte)Math.Max(0, insertOrDeleteAt);
        row.bits &= ~(1u << 7); // one TABLECELLPARMS per cell
        nint hr;
        fixed (TABLECELLPARMS* pc = cells)
        {
            hr = SendMessageW(_box.Handle, EM_SETTABLEPARMS, (nint)(&row), (nint)pc);
        }

        return hr == 0;
    }

    private TABLECELLPARMS NewCell(int width)
    {
        int c = ColorRef(_tableBorder);
        int w = 15; // 0.75 pt borders (twips)
        return new TABLECELLPARMS
        {
            dxWidth = width,
            dxBrdrLeft = (short)w,
            dyBrdrTop = (short)w,
            dxBrdrRight = (short)w,
            dyBrdrBottom = (short)w,
            crBrdrLeft = c,
            crBrdrTop = c,
            crBrdrRight = c,
            crBrdrBottom = c
        };
    }

    /// <summary>
    /// Usable text width in twips (for sizing new tables to the page).
    /// </summary>
    private int AvailableTwips()
    {
        float px = Math.Max(120, _box.ClientSize.Width - LogicalToDeviceUnits(36));
        return (int)(px / Math.Max(0.25f, _box.ZoomFactor) * 1440f / DeviceDpi);
    }

    #endregion

    #region Table commands

    /// <summary>
    /// Inserts a table at the caret (after the current table when the caret is inside one); the caret goes to its first cell.
    /// </summary>
    public unsafe void InsertTable(int rows, int columns)
    {
        if (_box.ReadOnly || !_box.IsHandleCreated)
        {
            return;
        }

        rows = Math.Clamp(rows, 1, 255);
        columns = Math.Clamp(columns, 1, 63);
        var raw = GetRawText();
        var table = TableAt(raw, _box.SelectionStart);
        if (table.Count > 0)
        {
            // after the table, with an empty paragraph between them (adjacent rows would join the tables)
            _box.Select(table[^1].End, 0);
            _box.SelectedText = "\r";
            _box.Select(table[^1].End + 1, 0);
        }
        else if (_box.SelectionLength > 0)
        {
            _box.SelectedText = "";
        }

        int at = _box.SelectionStart;
        // start on a fresh paragraph so the text before the caret stays outside the table
        int lineStart = _box.GetFirstCharIndexOfCurrentLine();
        if (at > lineStart)
        {
            _box.SelectedText = "\r";
            at = _box.SelectionStart;
        }

        var row = new TABLEROWPARMS
        {
            cbRow = (byte)sizeof(TABLEROWPARMS),
            cbCell = (byte)sizeof(TABLECELLPARMS),
            cCell = (byte)columns,
            cRow = (byte)rows,
            dxCellMargin = 108,
            bits = 1u << 7,
            cpStartRow = -1,
        };
        var cell = NewCell(Math.Max(360, AvailableTwips() / columns));
        SendMessageW(_box.Handle, EM_INSERTTABLE, (nint)(&row), (nint)(&cell));
        raw = GetRawText();
        int first = raw.IndexOf(RowStart, Math.Max(0, at - 1));
        if (first >= 0)
        {
            _box.Select(first + 2, 0);
        }

        FixColors(at, Math.Min(_box.TextLength, at + rows * (columns + 4)), null);
        SyncToolbar();
    }

    /// <summary>
    /// Inserts a row above or below the caret's row (with the same cells).
    /// </summary>
    public void InsertTableRow(bool below)
    {
        if (_box.ReadOnly || CurrentTableCell is not { } cell)
        {
            return;
        }

        var raw = GetRawText();
        var row = RowAt(raw, _box.SelectionStart)!.Value;
        // replace the row by two copies of itself, then empty the new one
        _box.Select(row.Start, row.End - row.Start);
        var rtf = _box.SelectedRtf ?? "";
        int a = rtf.IndexOf(@"\trowd", StringComparison.Ordinal);
        int b = rtf.LastIndexOf(@"\row", StringComparison.Ordinal);
        if (a < 0 || b < a)
        {
            _box.Select(row.Start + 2, 0);
            return;
        }

        b += 4;
        var body = rtf[a..b];
        // the selection's RTF ends with a paragraph mark after \row; pasted back it would split the table in two
        var tail = System.Text.RegularExpressions.Regex.Replace(rtf[b..], @"\\par(?![a-z])", "");
        _box.SelectedRtf = rtf[..a] + body + body + tail;
        raw = GetRawText();
        var copyRow = below ? RowAt(raw, row.End)!.Value : RowAt(raw, row.Start)!.Value;
        EmptyRow(copyRow);
        raw = GetRawText();
        var fresh = below ? RowAt(raw, row.End) : RowAt(raw, row.Start);
        if (fresh is { } f)
        {
            _box.Select(f.Start + 2, 0);
        }

        SyncToolbar();
    }

    private void EmptyRow(TableRow row)
    {
        int p = row.Start + 2;
        while (true)
        {
            var raw = GetRawText();
            int end = raw.IndexOf(CellEnd, p);
            int rowEnd = raw.IndexOf(RowEnd, p);
            if (end < 0 || rowEnd >= 0 && end > rowEnd)
            {
                break;
            }

            if (end > p)
            {
                _box.Select(p, end - p);
                _box.SelectedText = "";
            }

            p++;
        }
    }

    /// <summary>
    /// Inserts a column left or right of the caret's column, in every row of the table (widths shared out).
    /// </summary>
    public void InsertTableColumn(bool right)
    {
        if (_box.ReadOnly || CurrentTableCell is not { } cell)
        {
            return;
        }

        int col = cell.Column + (right ? 1 : 0);
        ChangeColumns(cells =>
        {
            int total = cells.Sum(c => c.dxWidth);
            var list = cells.ToList();
            var model = list[Math.Min(cell.Column, list.Count - 1)];
            list.Insert(Math.Min(col, list.Count), model);
            int w = Math.Max(360, total / list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                list[i] = list[i] with
                {
                    dxWidth = w
                };
            }

            return (list.ToArray(), col);
        }, cell.Row, col);
    }

    /// <summary>
    /// Deletes the caret's column from every row (the table goes when its last column does).
    /// </summary>
    public void DeleteTableColumn()
    {
        if (_box.ReadOnly || CurrentTableCell is not { } cell)
        {
            return;
        }

        if (cell.ColumnCount <= 1)
        {
            DeleteTable();
            return;
        }

        ChangeColumns(cells =>
        {
            int total = cells.Sum(c => c.dxWidth);
            var list = cells.ToList();
            if (cell.Column < list.Count)
            {
                list.RemoveAt(cell.Column);
            }

            int w = Math.Max(360, total / Math.Max(1, list.Count));
            for (int i = 0; i < list.Count; i++)
            {
                list[i] = list[i] with
                {
                    dxWidth = w
                };
            }

            return (list.ToArray(), cell.Column);
        }, cell.Row, Math.Max(0, cell.Column - 1));
    }

    private void ChangeColumns(Func<TABLECELLPARMS[], (TABLECELLPARMS[] Cells, int At)> change, int caretRow, int caretCol)
    {
        int count = TableAt(GetRawText(), _box.SelectionStart).Count;
        int start = TableAt(GetRawText(), _box.SelectionStart)[0].Start;
        for (int r = 0; r < count; r++)
        {
            var rows = TableAt(GetRawText(), start + 2);
            if (r >= rows.Count)
            {
                break;
            }

            if (GetRowParams(rows[r].Start) is not { } p)
            {
                continue;
            }

            var (cells, at) = change(p.Cells);
            if (cells.Length == 0)
            {
                continue;
            }

            SetRowParams(p.Row, cells, at);
        }

        var after = TableAt(GetRawText(), start + 2);
        if (after.Count > 0)
        {
            var raw = GetRawText();
            var cellsOf = CellsOf(raw, after[Math.Min(caretRow, after.Count - 1)]);
            if (cellsOf.Count > 0)
            {
                _box.Select(cellsOf[Math.Clamp(caretCol, 0, cellsOf.Count - 1)].Start, 0);
            }
        }

        SyncToolbar();
    }

    /// <summary>
    /// Deletes the caret's row (the table goes with its last row).
    /// </summary>
    public void DeleteTableRow()
    {
        if (_box.ReadOnly || CurrentTableCell is not { } cell)
        {
            return;
        }

        var raw = GetRawText();
        var rows = TableAt(raw, _box.SelectionStart);
        if (rows.Count <= 1)
        {
            DeleteTable();
            return;
        }

        var row = rows[cell.Row];
        _box.Select(row.Start, row.End - row.Start);
        _box.SelectedText = "";
        raw = GetRawText();
        var left = TableAt(raw, Math.Min(row.Start, raw.Length - 1));
        var target = left.Count > 0 ? left[Math.Min(cell.Row, left.Count - 1)] : (TableRow?)null;
        if (target is { } t)
        {
            _box.Select(t.Start + 2, 0);
        }

        SyncToolbar();
    }

    /// <summary>
    /// Deletes the table the caret is in.
    /// </summary>
    public void DeleteTable()
    {
        if (_box.ReadOnly)
        {
            return;
        }

        var rows = TableAt(GetRawText(), _box.SelectionStart);
        if (rows.Count == 0)
        {
            return;
        }

        _box.Select(rows[0].Start, rows[^1].End - rows[0].Start);
        _box.SelectedText = "";
        SyncToolbar();
    }

    /// <summary>
    /// Selects the whole table the caret is in.
    /// </summary>
    public void SelectTable()
    {
        var rows = TableAt(GetRawText(), _box.SelectionStart);
        if (rows.Count > 0)
        {
            _box.Select(rows[0].Start, rows[^1].End - rows[0].Start);
        }
    }

    #endregion

    #region Table picker and menu

    /// <summary>
    /// The toolbar's table drop-down: a grid to pick a size, then the row / column commands.
    /// </summary>
    private ToolStripDropDown BuildTableMenu(ToolStripItem owner)
    {
        var menu = new Controls.XContextMenuStrip();
        var picker = new TableSizePicker(this);
        var host = new ToolStripControlHost(picker)
        {
            AutoSize = false,
            Size = picker.Size,
            Margin = new Padding(2),
            Padding = Padding.Empty
        };
        picker.Picked += (_, size) =>
        {
            menu.Close();
            InsertTable(size.Height, size.Width);
            _box.Focus();
        };
        menu.Items.Add(host);
        menu.Items.Add(new ToolStripSeparator());
        AddTableCommands(menu.Items);
        return menu;
    }

    private void AddTableCommands(ToolStripItemCollection items)
    {
        bool inTable = IsInTable && !_box.ReadOnly;
        ToolStripMenuItem Cmd(string text, Action a) => new(text, null, (_, _) =>
        {
            a();
            _box.Focus();
        })
        {
            Enabled = inTable
        };
        items.Add(Cmd("Insert row above", () => InsertTableRow(false)));
        items.Add(Cmd("Insert row below", () => InsertTableRow(true)));
        items.Add(Cmd("Insert column left", () => InsertTableColumn(false)));
        items.Add(Cmd("Insert column right", () => InsertTableColumn(true)));
        items.Add(new ToolStripSeparator());
        items.Add(Cmd("Delete row", DeleteTableRow));
        items.Add(Cmd("Delete column", DeleteTableColumn));
        items.Add(Cmd("Delete table", DeleteTable));
        items.Add(Cmd("Select table", SelectTable));
    }

    #endregion
}
