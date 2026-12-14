using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using XUI.Charts;
using XUI.Controls;
using XUI.Design;
using XUI.Drawing;
using XUI.Forms;
using XUI.Theming;

namespace XUI.Spreadsheet;

[ToolboxItem(true)]
[Designer(typeof(XSpreadsheetDesigner))]
[SmartTag(new string[] { "ShowFormulaBar", "ShowSheetTabs", "ShowHeaders", "ReadOnly", "Zoom" })]
[DefaultEvent("CellChanged")]
[Description("Spreadsheet with formulas, formatting, frozen panes, fill handle, clipboard, sheets, undo and XLSX.")]
public partial class XSpreadsheet : XControl
{
    private Workbook _book = new Workbook();

    private int _sheetIndex;

    private int _topRow;

    private int _leftCol;

    private bool _showFormulaBar = true;

    private bool _showTabs = true;

    private bool _showHeaders = true;

    private bool _readOnly;

    private float _zoom = 1f;

    private readonly XScrollBar _vbar = new XScrollBar
    {
        Orientation = Orientation.Vertical
    };

    private readonly XScrollBar _hbar = new XScrollBar
    {
        Orientation = Orientation.Horizontal
    };

    private readonly TextBox _nameBox = new TextBox
    {
        BorderStyle = BorderStyle.None,
        TextAlign = HorizontalAlignment.Center
    };

    private readonly TextBox _formulaBox = new TextBox
    {
        BorderStyle = BorderStyle.None
    };

    private readonly Dictionary<(bool, bool, bool, bool, float), Font> _fonts = new Dictionary<(bool, bool, bool, bool, float), Font>();

    private string _workbookData = "";

    private readonly Dictionary<CellAddress, ConditionalResult?> _cfCache = new Dictionary<CellAddress, ConditionalResult?>();

    private readonly List<(int Index, Rectangle Bounds)> _tabRects = new List<(int, Rectangle)>();

    private Rectangle _addTab;

    private readonly List<(int Col, Rectangle Bounds)> _filterButtons = new List<(int, Rectangle)>();

    private Rectangle _validationButton;

    private CellCallout? _noteCallout;

    private CellCallout? _inputCallout;

    private CellAddress? _hoverNote;

    private static readonly Color BadBack = Color.FromArgb(255, 199, 206);

    private static readonly Color BadFore = Color.FromArgb(156, 0, 6);

    private static readonly Color GoodBack = Color.FromArgb(198, 239, 206);

    private static readonly Color GoodFore = Color.FromArgb(0, 97, 0);

    private PickList? _assist;

    private SignatureTip? _sigTip;

    private int _assistStart;

    private static readonly Dictionary<string, string> s_signatures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["SUM"] = "number1, [number2], …",
        ["AVERAGE"] = "number1, [number2], …",
        ["MIN"] = "number1, [number2], …",
        ["MAX"] = "number1, [number2], …",
        ["COUNT"] = "value1, [value2], …",
        ["COUNTA"] = "value1, [value2], …",
        ["COUNTBLANK"] = "range",
        ["PRODUCT"] = "number1, [number2], …",
        ["IF"] = "logical_test, [value_if_true], [value_if_false]",
        ["IFERROR"] = "value, value_if_error",
        ["IFNA"] = "value, value_if_na",
        ["IFS"] = "test1, value1, [test2, value2], …",
        ["AND"] = "logical1, [logical2], …",
        ["OR"] = "logical1, [logical2], …",
        ["NOT"] = "logical",
        ["XOR"] = "logical1, [logical2], …",
        ["SUMIF"] = "range, criteria, [sum_range]",
        ["SUMIFS"] = "sum_range, criteria_range1, criteria1, …",
        ["COUNTIF"] = "range, criteria",
        ["COUNTIFS"] = "criteria_range1, criteria1, …",
        ["AVERAGEIF"] = "range, criteria, [average_range]",
        ["AVERAGEIFS"] = "average_range, criteria_range1, criteria1, …",
        ["VLOOKUP"] = "lookup_value, table_array, col_index_num, [range_lookup]",
        ["HLOOKUP"] = "lookup_value, table_array, row_index_num, [range_lookup]",
        ["XLOOKUP"] = "lookup_value, lookup_array, return_array, [if_not_found]",
        ["INDEX"] = "array, row_num, [column_num]",
        ["MATCH"] = "lookup_value, lookup_array, [match_type]",
        ["CHOOSE"] = "index_num, value1, [value2], …",
        ["ROUND"] = "number, num_digits",
        ["ROUNDUP"] = "number, num_digits",
        ["ROUNDDOWN"] = "number, num_digits",
        ["INT"] = "number",
        ["ABS"] = "number",
        ["MOD"] = "number, divisor",
        ["POWER"] = "number, power",
        ["SQRT"] = "number",
        ["CEILING"] = "number, significance",
        ["FLOOR"] = "number, significance",
        ["CONCAT"] = "text1, [text2], …",
        ["CONCATENATE"] = "text1, [text2], …",
        ["TEXTJOIN"] = "delimiter, ignore_empty, text1, …",
        ["LEFT"] = "text, [num_chars]",
        ["RIGHT"] = "text, [num_chars]",
        ["MID"] = "text, start_num, num_chars",
        ["LEN"] = "text",
        ["UPPER"] = "text",
        ["LOWER"] = "text",
        ["PROPER"] = "text",
        ["TRIM"] = "text",
        ["TEXT"] = "value, format_text",
        ["FIND"] = "find_text, within_text, [start_num]",
        ["SEARCH"] = "find_text, within_text, [start_num]",
        ["SUBSTITUTE"] = "text, old_text, new_text, [instance_num]",
        ["REPLACE"] = "old_text, start_num, num_chars, new_text",
        ["DATE"] = "year, month, day",
        ["YEAR"] = "serial_number",
        ["MONTH"] = "serial_number",
        ["DAY"] = "serial_number",
        ["WEEKDAY"] = "serial_number, [return_type]",
        ["EDATE"] = "start_date, months",
        ["EOMONTH"] = "start_date, months",
        ["NETWORKDAYS"] = "start_date, end_date, [holidays]",
        ["DATEDIF"] = "start_date, end_date, unit",
        ["TODAY"] = "",
        ["NOW"] = "",
        ["RAND"] = "",
        ["RANDBETWEEN"] = "bottom, top",
        ["MEDIAN"] = "number1, [number2], …",
        ["STDEV"] = "number1, [number2], …",
        ["LARGE"] = "array, k",
        ["SMALL"] = "array, k",
        ["RANK"] = "number, ref, [order]",
        ["PMT"] = "rate, nper, pv, [fv], [type]",
        ["ROW"] = "[reference]",
        ["COLUMN"] = "[reference]",
        ["ISBLANK"] = "value",
        ["ISNUMBER"] = "value",
        ["ISTEXT"] = "value",
        ["ISERROR"] = "value",
        ["VALUE"] = "text",
        ["REPT"] = "text, number_times",
        ["SUMPRODUCT"] = "array1, [array2], …"
    };

    private FindReplaceForm? _findForm;

    private CellAddress _active;

    private CellAddress _selEnd;

    private TextBox? _editor;

    private CellAddress _editCell;

    private bool _enterMode;

    private bool _syncing;

    private bool _fromBar;

    private (int Start, int Length, CellAddress Anchor)? _pointRef;

    private bool _pointing;

    private readonly List<UndoStep> _undo = new List<UndoStep>();

    private readonly List<UndoStep> _redo = new List<UndoStep>();

    private ClipData? _clip;

    private CellRange? _fillTarget;

    private Drag _drag;

    private int _resizeIndex;

    private int _resizeStart;

    private int _resizeFrom;

    private object? _hotTab;

    private XToolTip? _tip;

    protected override Size DefaultSize => new Size(800, 480);

    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    [Localizable(true)]
    [DefaultValue("")]
    public string WorkbookData
    {
        get
        {
            return _workbookData;
        }
        set
        {
            _workbookData = value ?? "";
            if (_workbookData.Length == 0)
            {
                Workbook = new Workbook();
                return;
            }

            using MemoryStream stream = new MemoryStream(Convert.FromBase64String(_workbookData));
            Workbook = SpreadsheetIO.LoadXlsx(stream);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Workbook Workbook
    {
        get
        {
            return _book;
        }
        set
        {
            if (value != null && value != _book)
            {
                CancelEdit();
                _book.Changed -= BookChanged;
                _book = value;
                HookBook();
                _sheetIndex = 0;
                _topRow = Sheet.FrozenRows;
                _leftCol = Sheet.FrozenColumns;
                _active = (_selEnd = new CellAddress(0, 0));
                ClearUndo();
                _clip = null;
                OnSheetChanged();
            }
        }
    }

    [Browsable(false)]
    public Worksheet Sheet => _book.Sheets[Math.Clamp(_sheetIndex, 0, _book.Sheets.Count - 1)];

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int ActiveSheetIndex
    {
        get
        {
            return _sheetIndex;
        }
        set
        {
            value = Math.Clamp(value, 0, _book.Sheets.Count - 1);
            if (value != _sheetIndex)
            {
                CommitEdit();
                _sheetIndex = value;
                _topRow = Sheet.FrozenRows;
                _leftCol = Sheet.FrozenColumns;
                _active = (_selEnd = new CellAddress(0, 0));
                OnSheetChanged();
            }
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    public bool ShowFormulaBar
    {
        get
        {
            return _showFormulaBar;
        }
        set
        {
            _showFormulaBar = value;
            LayoutChildren();
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    public bool ShowSheetTabs
    {
        get
        {
            return _showTabs;
        }
        set
        {
            _showTabs = value;
            LayoutChildren();
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    [Description("Column letters and row numbers.")]
    public bool ShowHeaders
    {
        get
        {
            return _showHeaders;
        }
        set
        {
            _showHeaders = value;
            LayoutChildren();
        }
    }

    [Category("Behavior")]
    [DefaultValue(false)]
    public bool ReadOnly
    {
        get
        {
            return _readOnly;
        }
        set
        {
            _readOnly = value;
            if (value)
            {
                CancelEdit();
            }

            _formulaBox.ReadOnly = value;
        }
    }

    [Category("Appearance")]
    [DefaultValue(1f)]
    public float Zoom
    {
        get
        {
            return _zoom;
        }
        set
        {
            value = Math.Clamp(value, 0.5f, 3f);
            if (!(Math.Abs(value - _zoom) < 0.001f))
            {
                _zoom = value;
                ClearFonts();
                CommitEdit();
                LayoutChildren();
                Invalidate();
            }
        }
    }

    private int BarW => S(12);

    private int FormulaH => _showFormulaBar ? S(36) : 0;

    private int TabsH => _showTabs ? S(32) : S(12);

    private int ColHeaderH => _showHeaders ? Z(24L) : 0;

    private int RowHeaderW
    {
        get
        {
            if (!_showHeaders)
            {
                return 0;
            }

            int num = Math.Max(3, (VisibleBottomRow() + 1).ToString(CultureInfo.InvariantCulture).Length);
            return Z(14 + num * 8);
        }
    }

    internal Rectangle CellArea
    {
        get
        {
            int top = FormulaH + ColHeaderH;
            return Rectangle.FromLTRB(RowHeaderW, top, Width - BarW, Height - TabsH);
        }
    }

    private Color CellBack => ChartPalette.Surface(XControl.Theme);

    private Color GridColor => ColorUtil.Blend(CellBack, XControl.Theme.Text, XControl.Theme.IsDark ? 0.13f : 0.12f);

    private Color HeaderBack => ColorUtil.Blend(CellBack, XControl.Theme.Text, XControl.Theme.IsDark ? 0.06f : 0.045f);

    private Color HeaderSelBack => ColorUtil.Blend(HeaderBack, XControl.Theme.Accent, 0.22f);

    [Browsable(false)]
    public bool SelectionHasMerges => Sheet.MergedRanges.Any((CellRange m) => Worksheet.Overlaps(m, SelectedRange));

    [Browsable(false)]
    public IReadOnlyList<string> AutoCompleteItems
    {
        get
        {
            PickList assist = _assist;
            return (assist != null && assist.Visible) ? _assist.Items.Select((PickItem i) => i.Text).ToList() : new List<string>();
        }
    }

    [Browsable(false)]
    public string ArgumentHint
    {
        get
        {
            SignatureTip sigTip = _sigTip;
            return (sigTip != null && sigTip.Visible) ? _sigTip.Text : "";
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CellAddress ActiveCell
    {
        get
        {
            return _active;
        }
        set
        {
            Select(CellRange.Of(value));
        }
    }

    [Browsable(false)]
    public CellRange SelectedRange => ExpandToMerges(new CellRange(_active, _selEnd));

    [Browsable(false)]
    public bool IsEditing => _editor != null;

    private TextBox? EditTarget => _formulaBox.Focused ? _formulaBox : _editor;

    private bool InPointMode
    {
        get
        {
            TextBox editTarget = EditTarget;
            if (_editor == null || editTarget == null || !editTarget.Text.StartsWith('='))
            {
                return false;
            }

            if (_pointRef.HasValue)
            {
                return true;
            }

            int num = editTarget.SelectionStart - 1;
            while (num >= 0 && editTarget.Text[num] == ' ')
            {
                num--;
            }

            return num >= 0 && "=+-*/^(,;&<>:".Contains(editTarget.Text[num]);
        }
    }

    [Browsable(false)]
    public bool CanUndo => _undo.Count > 0;

    [Browsable(false)]
    public bool CanRedo => _redo.Count > 0;

    [Browsable(false)]
    public string UndoText
    {
        get
        {
            string result;
            if (_undo.Count <= 0)
            {
                result = "";
            }
            else
            {
                List<UndoStep> undo = _undo;
                result = undo[undo.Count - 1].Label;
            }

            return result;
        }
    }

    public event EventHandler<CellEventArgs>? CellChanged;

    public event EventHandler<CellEditingEventArgs>? CellEditing;

    public event EventHandler? SelectionChanged;

    public event EventHandler? ActiveSheetChanged;

    public event EventHandler? UndoStackChanged;

    [Category("Action")]
    public event EventHandler<CellValidationEventArgs>? ValidationFailed;

    public XSpreadsheet()
    {
        SetStyle(ControlStyles.Selectable, value: true);
        _vbar.Scroll += (object? _, ScrollEventArgs _) =>
        {
            _topRow = Math.Max(Sheet.FrozenRows, _vbar.Value);
            CommitEdit();
            Invalidate();
            UpdateScrollBars();
        };
        _hbar.Scroll += (object? _, ScrollEventArgs _) =>
        {
            _leftCol = Math.Max(Sheet.FrozenColumns, _hbar.Value);
            CommitEdit();
            Invalidate();
            UpdateScrollBars();
        };
        Controls.Add(_vbar);
        Controls.Add(_hbar);
        _nameBox.KeyDown += NameBoxKeyDown;
        _formulaBox.KeyDown += FormulaBoxKeyDown;
        HookAssist(_formulaBox);
        _formulaBox.TextChanged += (object? _, EventArgs _) =>
        {
            if (_formulaBox.Focused && _editor != null && _editor.Text != _formulaBox.Text)
            {
                _syncing = true;
                _editor.Text = _formulaBox.Text;
                _syncing = false;
                Invalidate();
            }
        };
        _formulaBox.GotFocus += (object? _, EventArgs _) =>
        {
            if (!_readOnly && _editor == null)
            {
                BeginEdit(null, fromFormulaBar: true);
            }
        };
        Controls.Add(_nameBox);
        Controls.Add(_formulaBox);
        HookBook();
        AnimationDuration = 0;
    }

    public static string EncodeWorkbook(Workbook book)
    {
        using MemoryStream memoryStream = new MemoryStream();
        SpreadsheetIO.SaveXlsx(book, memoryStream);
        return Convert.ToBase64String(memoryStream.ToArray());
    }

    private void HookBook()
    {
        _book.Changed += BookChanged;
    }

    private void BookChanged(object? s, EventArgs e)
    {
        if (_sheetIndex >= _book.Sheets.Count)
        {
            _sheetIndex = _book.Sheets.Count - 1;
        }

        ClampScroll();
        UpdateFormulaBar();
        UpdateScrollBars();
        Invalidate();
    }

    private void ClampScroll()
    {
        _topRow = Math.Max(_topRow, Sheet.FrozenRows);
        _leftCol = Math.Max(_leftCol, Sheet.FrozenColumns);
    }

    private void OnSheetChanged()
    {
        UpdateFormulaBar();
        UpdateScrollBars();
        LayoutChildren();
        Invalidate();
        ActiveSheetChanged?.Invoke(this, EventArgs.Empty);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private int Z(long logical)
    {
        return (int)Math.Round((float)(logical * DeviceDpi) / 96f * _zoom);
    }

    private int FrozenW()
    {
        int num = 0;
        for (int i = 0; i < Sheet.FrozenColumns; i++)
        {
            num += Z(Sheet.GetColumnWidth(i));
        }

        return num;
    }

    private int FrozenH()
    {
        int num = 0;
        for (int i = 0; i < Sheet.FrozenRows; i++)
        {
            num += Z(Sheet.GetRowHeight(i));
        }

        return num;
    }

    internal int ColX(int c)
    {
        Rectangle cellArea = CellArea;
        return (c < Sheet.FrozenColumns)
            ? (cellArea.Left + Z(Sheet.ColumnLeft(c)))
            : (cellArea.Left + FrozenW() + Z(Sheet.ColumnLeft(c) - Sheet.ColumnLeft(_leftCol)));
    }

    internal int RowY(int r)
    {
        Rectangle cellArea = CellArea;
        return (r < Sheet.FrozenRows)
            ? (cellArea.Top + Z(Sheet.RowTop(r)))
            : (cellArea.Top + FrozenH() + Z(Sheet.RowTop(r) - Sheet.RowTop(_topRow)));
    }

    internal int ColW(int c)
    {
        return Z(Sheet.GetColumnWidth(c));
    }

    internal int RowH(int r)
    {
        return Z(Sheet.GetRowHeight(r));
    }

    public Rectangle GetCellBounds(CellAddress a)
    {
        return new Rectangle(ColX(a.Col), RowY(a.Row), ColW(a.Col), RowH(a.Row));
    }

    private Rectangle RangeBounds(CellRange r)
    {
        Rectangle cellBounds = GetCellBounds(r.TopLeft);
        int right = ((r.Right >= 16383) ? (CellArea.Right + Z(10L)) : (ColX(r.Right) + ColW(r.Right)));
        int bottom = ((r.Bottom >= 1048575) ? (CellArea.Bottom + Z(10L)) : (RowY(r.Bottom) + RowH(r.Bottom)));
        return Rectangle.FromLTRB(cellBounds.Left, cellBounds.Top, right, bottom);
    }

    private List<int> VisibleCols()
    {
        List<int> list = new List<int>();
        Rectangle cellArea = CellArea;
        for (int i = 0; i < Sheet.FrozenColumns; i++)
        {
            list.Add(i);
        }

        int num = cellArea.Left + FrozenW();
        for (int j = _leftCol; j < 16384; j++)
        {
            if (num >= cellArea.Right)
            {
                break;
            }

            list.Add(j);
            num += ColW(j);
        }

        return list;
    }

    private List<int> VisibleRows()
    {
        List<int> list = new List<int>();
        Rectangle cellArea = CellArea;
        for (int i = 0; i < Sheet.FrozenRows; i++)
        {
            list.Add(i);
        }

        int num = cellArea.Top + FrozenH();
        for (int j = _topRow; j < 1048576; j++)
        {
            if (num >= cellArea.Bottom)
            {
                break;
            }

            list.Add(j);
            num += RowH(j);
        }

        return list;
    }

    private int VisibleBottomRow()
    {
        int num = FormulaH + Z(24L) + FrozenH();
        int num2 = Height - TabsH;
        int num3 = _topRow;
        while (num < num2 && num3 < 1048575)
        {
            num += Z(Sheet.GetRowHeight(num3));
            num3++;
        }

        return num3;
    }

    internal int ColAt(int x)
    {
        Rectangle cellArea = CellArea;
        if (x < cellArea.Left + FrozenW())
        {
            for (int i = 0; i < Sheet.FrozenColumns; i++)
            {
                if (x < ColX(i) + ColW(i))
                {
                    return i;
                }
            }
        }

        int num = cellArea.Left + FrozenW();
        for (int j = _leftCol; j < 16384; j++)
        {
            num += ColW(j);
            if (x < num)
            {
                return j;
            }
        }

        return 16383;
    }

    internal int RowAt(int y)
    {
        Rectangle cellArea = CellArea;
        if (y < cellArea.Top + FrozenH())
        {
            for (int i = 0; i < Sheet.FrozenRows; i++)
            {
                if (y < RowY(i) + RowH(i))
                {
                    return i;
                }
            }
        }

        int num = cellArea.Top + FrozenH();
        for (int j = _topRow; j < 1048576; j++)
        {
            num += RowH(j);
            if (y < num)
            {
                return j;
            }
        }

        return 1048575;
    }

    public void ScrollIntoView(CellAddress a)
    {
        Rectangle cellArea = CellArea;
        if (a.Row >= Sheet.FrozenRows)
        {
            if (a.Row < _topRow)
            {
                _topRow = a.Row;
            }
            else
            {
                while (RowY(a.Row) + RowH(a.Row) > cellArea.Bottom && _topRow < a.Row)
                {
                    _topRow++;
                }
            }
        }

        if (a.Col >= Sheet.FrozenColumns)
        {
            if (a.Col < _leftCol)
            {
                _leftCol = a.Col;
            }
            else
            {
                while (ColX(a.Col) + ColW(a.Col) > cellArea.Right && _leftCol < a.Col)
                {
                    _leftCol++;
                }
            }
        }

        UpdateScrollBars();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutChildren();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ClearFonts();
        LayoutChildren();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ClearFonts();
        LayoutChildren();
    }

    protected override void OnThemeChanged()
    {
        LayoutChildren();
        base.OnThemeChanged();
    }

    private void LayoutChildren()
    {
        XTheme theme = XControl.Theme;
        TextBox nameBox = _nameBox;
        bool visible = (_formulaBox.Visible = _showFormulaBar);
        nameBox.Visible = visible;
        if (_showFormulaBar)
        {
            int preferredHeight = _nameBox.PreferredHeight;
            int y = (FormulaH - preferredHeight) / 2;
            _nameBox.SetBounds(S(8), y, S(96), preferredHeight);
            _formulaBox.SetBounds(S(8) + S(96) + S(44), y, Math.Max(S(40), Width - S(8) - S(96) - S(44) - S(10)), preferredHeight);
            TextBox[] array = new TextBox[2] { _nameBox, _formulaBox };
            foreach (TextBox textBox in array)
            {
                textBox.BackColor = theme.InputBack;
                textBox.ForeColor = theme.Text;
                textBox.Font = Font;
            }
        }

        UpdateScrollBars();
        PositionEditor();
        Invalidate();
    }

    private void UpdateScrollBars()
    {
        if (Width > 0)
        {
            ClampScroll();
            Rectangle cellArea = CellArea;
            CellRange usedRange = Sheet.UsedRange;
            List<int> list = VisibleRows();
            List<int> list2 = VisibleCols();
            int num = Math.Max(1, list.Count - Sheet.FrozenRows - 1);
            int num2 = Math.Max(1, list2.Count - Sheet.FrozenColumns - 1);
            _vbar.SetBounds(Width - BarW, FormulaH, BarW, Math.Max(0, Height - FormulaH - TabsH));
            _vbar.Minimum = Sheet.FrozenRows;
            _vbar.Maximum = Math.Max(Math.Max(usedRange.Bottom, _active.Row) + 60, _topRow + num + 30);
            _vbar.LargeChange = num;
            _vbar.SmallChange = 1;
            _vbar.Value = _topRow;
            int num3 = (_showTabs ? Math.Min(TabsWidth(), Math.Max(S(120), cellArea.Width / 2)) : 0);
            _hbar.SetBounds(
                cellArea.Left + num3 + S(4),
                Height - TabsH + (_showTabs ? ((TabsH - BarW) / 2) : 0),
                Math.Max(0, Width - BarW - cellArea.Left - num3 - S(4)),
                BarW);
            _hbar.Minimum = Sheet.FrozenColumns;
            _hbar.Maximum = Math.Max(Math.Max(usedRange.Right, _active.Col) + 20, _leftCol + num2 + 10);
            _hbar.LargeChange = num2;
            _hbar.SmallChange = 1;
            _hbar.Value = _leftCol;
        }
    }

    private void ClearFonts()
    {
        foreach (Font value in _fonts.Values)
        {
            value.Dispose();
        }

        _fonts.Clear();
    }

    internal Font FontFor(CellStyle s)
    {
        (bool, bool, bool, bool, float) key = (s.Bold, s.Italic, s.Underline, s.Strikeout, s.FontSize);
        if (_fonts.TryGetValue(key, out Font value))
        {
            return value;
        }

        FontStyle style = (FontStyle)((s.Bold ? 1 : 0) | (s.Italic ? 2 : 0) | (s.Underline ? 4 : 0) | (s.Strikeout ? 8 : 0));
        value = new Font(Font.FontFamily, ((s.FontSize > 0f) ? s.FontSize : Font.Size) * _zoom, style);
        _fonts[key] = value;
        return value;
    }

    internal Color RefColor(int i)
    {
        return ChartPalette.Series(i % 8, XControl.Theme.IsDark);
    }

    private static void DrawText(Graphics g, string? text, Font f, Rectangle r, Color c, TextFormatFlags flags)
    {
        TextRenderer.DrawText(g, text, f, r, c, flags | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(CellBack))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        if (_showFormulaBar)
        {
            PaintFormulaBar(graphics, theme);
        }

        Rectangle cellArea = CellArea;
        List<int> rows = VisibleRows();
        List<int> cols = VisibleCols();
        GraphicsState gstate = graphics.Save();
        graphics.SetClip(cellArea);
        graphics.SmoothingMode = SmoothingMode.None;
        PaintCells(graphics, theme, rows, cols, cellArea);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        PaintSelection(graphics, theme);
        PaintValidationButton(graphics, theme);
        PaintReferenceHighlights(graphics);
        graphics.Restore(gstate);
        if (_showHeaders)
        {
            PaintHeaders(graphics, theme, rows, cols, cellArea);
        }

        using (Pen pen = new Pen(ColorUtil.Blend(CellBack, theme.Text, 0.35f), S(1.5f)))
        {
            if (Sheet.FrozenRows > 0)
            {
                int num = cellArea.Top + FrozenH();
                graphics.DrawLine(pen, 0, num, cellArea.Right, num);
            }

            if (Sheet.FrozenColumns > 0)
            {
                int num2 = cellArea.Left + FrozenW();
                graphics.DrawLine(pen, num2, FormulaH, num2, cellArea.Bottom);
            }
        }

        PaintTabs(graphics, theme);
    }

    private void PaintFormulaBar(Graphics g, XTheme t)
    {
        using (SolidBrush brush = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(brush, 0, 0, Width, FormulaH);
        }

        using Pen pen = new Pen(GridColor);
        g.DrawLine(pen, 0, FormulaH - 1, Width, FormulaH - 1);
        Rectangle rectangle = Rectangle.Inflate(_nameBox.Bounds, S(4), S(4));
        Rectangle rectangle2 = Rectangle.Inflate(_formulaBox.Bounds, S(4), S(4));
        Painter.FillShape(g, t.InputBack, rectangle, S(4f), CornerShape);
        Painter.DrawShape(g, t.InputBorder, S(1f), rectangle, S(4f), CornerShape);
        Painter.FillShape(g, t.InputBack, rectangle2, S(4f), CornerShape);
        Painter.DrawShape(g, _formulaBox.Focused ? t.BorderFocused : t.InputBorder, S(1f), rectangle2, S(4f), CornerShape);
        Rectangle r = new Rectangle(rectangle.Right + S(4), 0, rectangle2.Left - rectangle.Right - S(8), FormulaH);
        using Font f = new Font(Font, FontStyle.Bold | FontStyle.Italic);
        DrawText(g, "fx", f, r, t.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void PaintCells(Graphics g, XTheme t, List<int> rows, List<int> cols, Rectangle area)
    {
        Worksheet sheet = Sheet;
        int right = area.Right;
        int bottom = area.Bottom;
        _cfCache.Clear();
        int firstRow = ((rows.Count > 0) ? rows[0] : 0);
        int num;
        if (rows.Count <= 0)
        {
            num = 0;
        }
        else
        {
            num = rows[rows.Count - 1];
        }

        int lastRow = num;
        int firstCol = ((cols.Count > 0) ? cols[0] : 0);
        int num2;
        if (cols.Count <= 0)
        {
            num2 = 0;
        }
        else
        {
            List<int> list = cols;
            num2 = list[list.Count - 1];
        }

        int lastCol = num2;
        List<CellRange> merges = sheet.MergedRanges
            .Where((CellRange m) => (m.Bottom >= firstRow && m.Top <= lastRow && m.Right >= firstCol && m.Left <= lastCol)
                || m.Top < sheet.FrozenRows
                || m.Left < sheet.FrozenColumns)
            .ToList();
        foreach (int row in rows)
        {
            int y = RowY(row);
            int num3 = RowH(row);
            if (num3 <= 0)
            {
                continue;
            }

            foreach (int col in cols)
            {
                if (ColW(col) <= 0)
                {
                    continue;
                }

                CellAddress a = new CellAddress(row, col);
                Color color = sheet.GetCell(a)?.Style.BackColor ?? Color.Empty;
                ConditionalResult? conditionalResult = CF(a);
                if (conditionalResult.HasValue)
                {
                    ConditionalResult valueOrDefault = conditionalResult.GetValueOrDefault();
                    if (!valueOrDefault.BackColor.IsEmpty)
                    {
                        color = valueOrDefault.BackColor;
                    }
                }

                if (!color.IsEmpty)
                {
                    using SolidBrush brush = new SolidBrush(color);
                    g.FillRectangle(brush, ColX(col), y, ColW(col), num3);
                }
            }
        }

        if (sheet.ShowGridLines)
        {
            using Pen pen = new Pen(GridColor);
            foreach (int col2 in cols)
            {
                if (ColW(col2) > 0)
                {
                    int num4 = ColX(col2) + ColW(col2) - 1;
                    g.DrawLine(pen, num4, area.Top, num4, bottom);
                }
            }

            foreach (int row2 in rows)
            {
                if (RowH(row2) > 0)
                {
                    int num5 = RowY(row2) + RowH(row2) - 1;
                    g.DrawLine(pen, area.Left, num5, right, num5);
                }
            }
        }

        foreach (CellRange item in merges)
        {
            Rectangle rectangle = RangeBounds(item);
            Cell cell = sheet.GetCell(item.TopLeft);
            ConditionalResult? conditionalResult = CF(item.TopLeft);
            Color color2;
            if (conditionalResult.HasValue)
            {
                ConditionalResult valueOrDefault2 = conditionalResult.GetValueOrDefault();
                if (!valueOrDefault2.BackColor.IsEmpty)
                {
                    color2 = valueOrDefault2.BackColor;
                    goto IL_042c;
                }
            }

            Color? color3 = cell?.Style.BackColor;
            if (color3.HasValue)
            {
                Color valueOrDefault3 = color3.GetValueOrDefault();
                if (!valueOrDefault3.IsEmpty)
                {
                    color2 = valueOrDefault3;
                    goto IL_042c;
                }
            }

            color2 = CellBack;
            goto IL_042c;
        IL_042c:
            Color color4 = color2;
            using SolidBrush brush2 = new SolidBrush(color4);
            g.FillRectangle(brush2, rectangle.Left, rectangle.Top, rectangle.Width - 1, rectangle.Height - 1);
        }

        foreach (int row3 in rows)
        {
            foreach (int col3 in cols)
            {
                ConditionalResult? conditionalResult = CF(new CellAddress(row3, col3));
                if (!conditionalResult.HasValue)
                {
                    continue;
                }

                ConditionalResult valueOrDefault4 = conditionalResult.GetValueOrDefault();
                if (!valueOrDefault4.HasBar)
                {
                    continue;
                }

                int num6 = ColW(col3);
                int num7 = RowH(row3);
                if (num6 <= Z(6L) || num7 <= Z(6L))
                {
                    continue;
                }

                Rectangle rect = new Rectangle(
                    ColX(col3) + Z(2L),
                    RowY(row3) + Z(3L),
                    (int)((float)(num6 - Z(5L)) * valueOrDefault4.BarFraction),
                    num7 - Z(7L));
                if (rect.Width < 2)
                {
                    continue;
                }

                using LinearGradientBrush brush3 = new LinearGradientBrush(
                    new Rectangle(rect.Left - 1, rect.Top, rect.Width + 2, rect.Height),
                    ColorUtil.WithAlpha(valueOrDefault4.BarColor, 190),
                    ColorUtil.WithAlpha(valueOrDefault4.BarColor, 25),
                    0f);
                g.FillRectangle(brush3, rect);
                using Pen pen2 = new Pen(ColorUtil.WithAlpha(valueOrDefault4.BarColor, 200));
                g.DrawRectangle(pen2, rect.Left, rect.Top, rect.Width - 1, rect.Height - 1);
            }
        }

        foreach (int r in rows)
        {
            int y2 = RowY(r);
            int num8 = RowH(r);
            if (num8 <= 0)
            {
                continue;
            }

            int ci;
            for (ci = 0; ci < cols.Count; ci++)
            {
                int num9 = cols[ci];
                CellAddress a2 = new CellAddress(r, num9);
                if (ColW(num9) <= 0 || MergeOf(a2).HasValue)
                {
                    continue;
                }

                DrawCellText(rect: new Rectangle(
                    ColX(num9) + Z(3L),
                    y2,
                    ColW(num9) - Z(6L),
                    num8), g: g, t: t, sheet: sheet, a: a2, cf: CF(a2), spill: (int k, IntBox width) =>
                {
                    int num11 = ci + 1;
                    while (width.Value < k
                        && num11 < cols.Count
                        && cols[num11] == cols[num11 - 1] + 1
                        && sheet.GetValue(new CellAddress(r, cols[num11])) == null
                        && !MergeOf(new CellAddress(r, cols[num11])).HasValue)
                    {
                        width.Value += ColW(cols[num11]);
                        num11++;
                    }
                });
            }
        }

        foreach (CellRange item2 in merges)
        {
            Rectangle rectangle2 = RangeBounds(item2);
            DrawCellText(
                g,
                t,
                sheet,
                item2.TopLeft,
                new Rectangle(rectangle2.Left + Z(3L), rectangle2.Top, rectangle2.Width - Z(6L), rectangle2.Height),
                CF(item2.TopLeft),
                null);
        }

        using (Pen pen3 = new Pen(ColorUtil.Blend(CellBack, t.Text, 0.7f)))
        {
            foreach (int row4 in rows)
            {
                foreach (int col4 in cols)
                {
                    Cell cell2 = sheet.GetCell(new CellAddress(row4, col4));
                    if (cell2 != null)
                    {
                        CellStyle style = cell2.Style;
                        if ((object)style != null && style.Border && !MergeOf(new CellAddress(row4, col4)).HasValue)
                        {
                            g.DrawRectangle(pen3, ColX(col4) - 1, RowY(row4) - 1, ColW(col4), RowH(row4));
                        }
                    }
                }
            }

            foreach (CellRange item3 in merges)
            {
                Cell cell2 = sheet.GetCell(item3.TopLeft);
                if (cell2 != null)
                {
                    CellStyle style = cell2.Style;
                    if ((object)style != null && style.Border)
                    {
                        Rectangle rectangle3 = RangeBounds(item3);
                        g.DrawRectangle(pen3, rectangle3.Left - 1, rectangle3.Top - 1, rectangle3.Width, rectangle3.Height);
                    }
                }
            }
        }

        if (sheet.Notes.Count > 0)
        {
            using SolidBrush brush4 = new SolidBrush(t.Danger);
            foreach (var (a3, _) in sheet.Notes)
            {
                if (a3.Row >= firstRow && a3.Row <= lastRow && a3.Col >= firstCol && a3.Col <= lastCol)
                {
                    CellRange? cellRange = MergeOf(a3);
                    Rectangle rectangle4;
                    if (cellRange.HasValue)
                    {
                        CellRange valueOrDefault5 = cellRange.GetValueOrDefault();
                        rectangle4 = RangeBounds(valueOrDefault5);
                    }
                    else
                    {
                        rectangle4 = GetCellBounds(a3);
                    }

                    Rectangle rectangle5 = rectangle4;
                    int num10 = Z(7L);
                    g.FillPolygon(brush4, new Point[3]
                    {
                        new Point(rectangle5.Right - num10 - 1, rectangle5.Top),
                        new Point(rectangle5.Right - 1, rectangle5.Top),
                        new Point(rectangle5.Right - 1, rectangle5.Top + num10)
                    });
                }
            }
        }

        PaintFilterButtons(g, t, cols);
        ConditionalResult? CF(CellAddress cellAddress2)
        {
            if (!_cfCache.TryGetValue(cellAddress2, out var value))
            {
                value = (_cfCache[cellAddress2] = sheet.EvaluateConditional(cellAddress2));
            }

            return value;
        }

        CellRange? MergeOf(CellAddress a4)
        {
            foreach (CellRange item4 in merges)
            {
                if (item4.Contains(a4))
                {
                    return item4;
                }
            }

            return null;
        }
    }

    private void DrawCellText(
        Graphics g,
        XTheme t,
        Worksheet sheet,
        CellAddress a,
        Rectangle rect,
        ConditionalResult? cf,
        Action<int, IntBox>? spill)
    {
        Cell cell = sheet.GetCell(a);
        if (cell == null || cell.Value == null || (_editor != null && a == _editCell))
        {
            return;
        }

        CellStyle cellStyle = cell.Style;
        if (cf.HasValue)
        {
            ConditionalResult valueOrDefault = cf.GetValueOrDefault();
            if (valueOrDefault.Bold.HasValue || valueOrDefault.Italic.HasValue)
            {
                cellStyle = cellStyle with
                {
                    Bold = (valueOrDefault.Bold ?? cellStyle.Bold),
                    Italic = (valueOrDefault.Italic ?? cellStyle.Italic)
                };
            }
        }

        Font font = FontFor(cellStyle);
        string text = NumberFormatter.Format(cell.Value, cellStyle.NumberFormat);
        CellHAlign cellHAlign;
        if (cellStyle.HAlign != CellHAlign.General)
        {
            cellHAlign = cellStyle.HAlign;
        }
        else
        {
            object value = cell.Value;
            if (1 == 0)
            {
            }

            CellHAlign cellHAlign2 = ((value is double)
                ? CellHAlign.Right
                : ((!(value is bool) && !(value is CellError)) ? CellHAlign.Left : CellHAlign.Center));
            if (1 == 0)
            {
            }

            cellHAlign = cellHAlign2;
        }

        CellHAlign cellHAlign3 = cellHAlign;
        Color backColor;
        if (cf.HasValue)
        {
            ConditionalResult valueOrDefault2 = cf.GetValueOrDefault();
            if (!valueOrDefault2.BackColor.IsEmpty)
            {
                backColor = valueOrDefault2.BackColor;
                goto IL_0188;
            }
        }

        backColor = cellStyle.BackColor;
        goto IL_0188;
    IL_0188:
        Color color = backColor;
        Color color2;
        if (color.IsEmpty)
        {
            color2 = t.Text;
        }
        else
        {
            color2 = ((color.GetBrightness() > 0.55f) ? Color.FromArgb(31, 31, 31) : Color.FromArgb(242, 242, 242));
        }

        Color color3;
        if (!(cell.Value is CellError))
        {
            if (cf.HasValue)
            {
                ConditionalResult valueOrDefault3 = cf.GetValueOrDefault();
                if (!valueOrDefault3.ForeColor.IsEmpty)
                {
                    color3 = valueOrDefault3.ForeColor;
                    goto IL_0229;
                }
            }

            color3 = (cellStyle.ForeColor.IsEmpty ? color2 : cellStyle.ForeColor);
        }
        else
        {
            color3 = t.Danger;
        }

        goto IL_0229;
    IL_0229:
        Color c = color3;
        if (1 == 0)
        {
        }

        TextFormatFlags textFormatFlags = cellHAlign3 switch
        {
            CellHAlign.Right => TextFormatFlags.Right,
            CellHAlign.Center => TextFormatFlags.HorizontalCenter,
            _ => TextFormatFlags.Default,
        };
        if (1 == 0)
        {
        }

        TextFormatFlags textFormatFlags2 = textFormatFlags;
        CellVAlign vAlign = cellStyle.VAlign;
        if (1 == 0)
        {
        }

        TextFormatFlags textFormatFlags3 = vAlign switch
        {
            CellVAlign.Top => TextFormatFlags.Default,
            CellVAlign.Center => TextFormatFlags.VerticalCenter,
            _ => TextFormatFlags.Bottom,
        };
        if (1 == 0)
        {
        }

        TextFormatFlags textFormatFlags4 = textFormatFlags2 | textFormatFlags3 | TextFormatFlags.NoPadding;
        CellRange? autoFilterRange = sheet.AutoFilterRange;
        if (autoFilterRange.HasValue)
        {
            CellRange valueOrDefault4 = autoFilterRange.GetValueOrDefault();
            if (a.Row == valueOrDefault4.Top && a.Col >= valueOrDefault4.Left && a.Col <= valueOrDefault4.Right)
            {
                rect.Width -= Z(20L);
            }
        }

        if (cellStyle.Wrap)
        {
            DrawClipped(g, text, font, rect, c, textFormatFlags4 | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            return;
        }

        int width = TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
        if (width > rect.Width)
        {
            if (cell.Value is double)
            {
                text = new string(
                    '#',
                    Math.Max(
                        1,
                        rect.Width / Math.Max(1, TextRenderer.MeasureText("#", font, Size.Empty, TextFormatFlags.NoPadding).Width)));
                textFormatFlags4 = (textFormatFlags4 & ~TextFormatFlags.HorizontalCenter) | TextFormatFlags.Right;
            }
            else if (cellHAlign3 == CellHAlign.Left && spill != null)
            {
                IntBox intBox = new IntBox
                {
                    Value = rect.Width
                };
                spill(width, intBox);
                rect.Width = intBox.Value;
            }
        }

        DrawClipped(g, text, font, rect, c, textFormatFlags4 | TextFormatFlags.SingleLine);
    }

    private static void DrawClipped(Graphics g, string text, Font f, Rectangle r, Color c, TextFormatFlags flags)
    {
        GraphicsState gstate = g.Save();
        g.SetClip(r, CombineMode.Intersect);
        DrawText(g, text, f, r, c, flags);
        g.Restore(gstate);
    }

    private void PaintSelection(Graphics g, XTheme t)
    {
        CellRange selectedRange = SelectedRange;
        Rectangle rect = RangeBounds(selectedRange);
        if (!selectedRange.IsSingle)
        {
            using SolidBrush brush = new SolidBrush(ColorUtil.WithAlpha(t.Accent, t.IsDark ? 55 : 40));
            g.FillRectangle(brush, rect);
        }

        CellRange? mergeAt;
        if (!selectedRange.IsSingle)
        {
            mergeAt = Sheet.GetMergeAt(_active);
            if (mergeAt.HasValue)
            {
                CellRange valueOrDefault = mergeAt.GetValueOrDefault();
                if (valueOrDefault == selectedRange)
                {
                    goto IL_0102;
                }
            }

            Rectangle rectangle = MergedBounds(_active);
            using (SolidBrush brush2 = new SolidBrush(CellBack))
            {
                g.FillRectangle(brush2, rectangle.Left, rectangle.Top, rectangle.Width - 1, rectangle.Height - 1);
            }

            RepaintCell(g, t, _active);
        }

        goto IL_0102;
    IL_0102:
        using (Pen pen = new Pen(t.Accent, Z(2L)))
        {
            g.DrawRectangle(pen, rect.Left - 1, rect.Top - 1, rect.Width, rect.Height);
        }

        if (!_readOnly && _editor == null)
        {
            int num = Z(7L);
            Rectangle rect2 = new Rectangle(rect.Right - num / 2 - 1, rect.Bottom - num / 2 - 1, num, num);
            using (SolidBrush brush3 = new SolidBrush(CellBack))
            {
                g.FillRectangle(brush3, Rectangle.Inflate(rect2, 1, 1));
            }

            using SolidBrush brush4 = new SolidBrush(t.Accent);
            g.FillRectangle(brush4, rect2);
        }

        mergeAt = _fillTarget;
        if (mergeAt.HasValue)
        {
            CellRange valueOrDefault2 = mergeAt.GetValueOrDefault();
            if (true)
            {
                Rectangle rectangle2 = RangeBounds(valueOrDefault2);
                using Pen pen2 = new Pen(ColorUtil.Blend(t.Accent, t.Text, 0.3f), Z(1L))
                {
                    DashStyle = DashStyle.Dash
                };
                g.DrawRectangle(pen2, rectangle2.Left - 1, rectangle2.Top - 1, rectangle2.Width, rectangle2.Height);
            }
        }

        ClipData clip = _clip;
        if ((object)clip != null && clip.Sheet == Sheet)
        {
            Rectangle rectangle3 = RangeBounds(clip.Range);
            using Pen pen3 = new Pen(t.Accent, Z(2L))
            {
                DashStyle = DashStyle.Dash,
                DashOffset = 0f
            };
            g.DrawRectangle(pen3, rectangle3.Left, rectangle3.Top, rectangle3.Width - 2, rectangle3.Height - 2);
        }
    }

    private void RepaintCell(Graphics g, XTheme t, CellAddress a)
    {
        Cell cell = Sheet.GetCell(a);
        Color? color = cell?.Style.BackColor;
        if (color.HasValue)
        {
            Color valueOrDefault = color.GetValueOrDefault();
            if (!valueOrDefault.IsEmpty)
            {
                using SolidBrush brush = new SolidBrush(valueOrDefault);
                g.FillRectangle(brush, GetCellBounds(a));
            }
        }

        if (cell != null && cell.Value != null && (_editor == null || !(a == _editCell)))
        {
            Rectangle cellBounds = GetCellBounds(a);
            cellBounds.Inflate(-Z(3L), 0);
            CellHAlign cellHAlign = ((cell.Style.HAlign != CellHAlign.General)
                ? cell.Style.HAlign
                : ((!(cell.Value is double)) ? CellHAlign.Left : CellHAlign.Right));
            DrawClipped(g, NumberFormatter.Format(
                cell.Value,
                cell.Style.NumberFormat), FontFor(cell.Style), cellBounds, cell.Style.ForeColor.IsEmpty
                ? t.Text
                : cell.Style.ForeColor, (TextFormatFlags)((cellHAlign switch
            {
                CellHAlign.Center => 1,
                CellHAlign.Right => 2,
                _ => 0,
            }) | 4 | 0x20 | 0x10000000));
        }
    }

    private void PaintReferenceHighlights(Graphics g)
    {
        if (_editor == null || !_editor.Text.StartsWith('='))
        {
            return;
        }

        int num = 0;
        foreach (var item3 in FormulaParser.FindReferences(_editor.Text))
        {
            string item = item3.Sheet;
            CellRange item2 = item3.Range;
            if (item != null && !item.Trim('\'').Equals(Sheet.Name, StringComparison.OrdinalIgnoreCase))
            {
                num++;
                continue;
            }

            Rectangle rect = RangeBounds(item2);
            Color color = RefColor(num++);
            using (SolidBrush brush = new SolidBrush(ColorUtil.WithAlpha(color, 30)))
            {
                g.FillRectangle(brush, rect);
            }

            using Pen pen = new Pen(color, Z(2L));
            g.DrawRectangle(pen, rect.Left, rect.Top, rect.Width - 2, rect.Height - 2);
        }
    }

    private void PaintHeaders(Graphics g, XTheme t, List<int> rows, List<int> cols, Rectangle area)
    {
        CellRange selectedRange = SelectedRange;
        using Pen pen = new Pen(GridColor);
        Font f = FontFor(CellStyle.Default);
        GraphicsState gstate = g.Save();
        g.SetClip(new Rectangle(area.Left, FormulaH, area.Width, ColHeaderH));
        using (SolidBrush brush = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(brush, area.Left, FormulaH, area.Width, ColHeaderH);
        }

        foreach (int col in cols)
        {
            Rectangle rectangle = new Rectangle(ColX(col), FormulaH, ColW(col), ColHeaderH);
            bool flag = col >= selectedRange.Left && col <= selectedRange.Right;
            bool flag2 = flag && selectedRange.Top == 0 && selectedRange.Bottom == 1048575;
            if (flag)
            {
                using SolidBrush brush2 = new SolidBrush(flag2 ? ColorUtil.Blend(HeaderBack, t.Accent, 0.45f) : HeaderSelBack);
                g.FillRectangle(brush2, rectangle);
            }

            if (flag)
            {
                using Pen pen2 = new Pen(t.Accent, Z(2L));
                g.DrawLine(pen2, rectangle.Left, rectangle.Bottom - 1, rectangle.Right, rectangle.Bottom - 1);
            }

            g.DrawLine(pen, rectangle.Right - 1, rectangle.Top, rectangle.Right - 1, rectangle.Bottom);
            DrawText(
                g,
                CellAddress.ColumnName(col),
                f,
                rectangle,
                flag ? t.Text : t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        }

        g.Restore(gstate);
        gstate = g.Save();
        g.SetClip(new Rectangle(0, area.Top, RowHeaderW, area.Height));
        using (SolidBrush brush3 = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(brush3, 0, area.Top, RowHeaderW, area.Height);
        }

        foreach (int row in rows)
        {
            Rectangle rectangle2 = new Rectangle(0, RowY(row), RowHeaderW, RowH(row));
            bool flag3 = row >= selectedRange.Top && row <= selectedRange.Bottom;
            bool flag4 = flag3 && selectedRange.Left == 0 && selectedRange.Right == 16383;
            if (flag3)
            {
                using SolidBrush brush4 = new SolidBrush(flag4 ? ColorUtil.Blend(HeaderBack, t.Accent, 0.45f) : HeaderSelBack);
                g.FillRectangle(brush4, rectangle2);
            }

            if (flag3)
            {
                using Pen pen3 = new Pen(t.Accent, Z(2L));
                g.DrawLine(pen3, rectangle2.Right - 1, rectangle2.Top, rectangle2.Right - 1, rectangle2.Bottom);
            }

            g.DrawLine(pen, rectangle2.Left, rectangle2.Bottom - 1, rectangle2.Right, rectangle2.Bottom - 1);
            DrawText(
                g,
                (row + 1).ToString(CultureInfo.CurrentCulture),
                f,
                rectangle2,
                flag3 ? t.Text : t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        }

        g.Restore(gstate);
        Rectangle rect = new Rectangle(0, FormulaH, RowHeaderW, ColHeaderH);
        using (SolidBrush brush5 = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(brush5, rect);
        }

        using (SolidBrush brush6 = new SolidBrush(ColorUtil.Blend(HeaderBack, t.Text, 0.25f)))
        {
            g.FillPolygon(brush6, new Point[3]
            {
                new Point(rect.Right - Z(4L), rect.Bottom - Z(12L)),
                new Point(rect.Right - Z(4L), rect.Bottom - Z(4L)),
                new Point(rect.Right - Z(12L), rect.Bottom - Z(4L))
            });
        }

        g.DrawLine(pen, RowHeaderW - 1, FormulaH, RowHeaderW - 1, area.Bottom);
        g.DrawLine(pen, 0, area.Top - 1, area.Right, area.Top - 1);
    }

    private int TabsWidth()
    {
        using Graphics dc = CreateGraphics();
        int num = S(36);
        foreach (Worksheet sheet in _book.Sheets)
        {
            num += TextRenderer.MeasureText(dc, sheet.Name, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(28);
        }

        return num;
    }

    private void PaintTabs(Graphics g, XTheme t)
    {
        Rectangle cellArea = CellArea;
        Rectangle rect = new Rectangle(0, Height - TabsH, Width, TabsH);
        using (SolidBrush brush = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(brush, rect);
        }

        using (Pen pen = new Pen(GridColor))
        {
            g.DrawLine(pen, 0, rect.Top, Width, rect.Top);
        }

        _tabRects.Clear();
        if (!_showTabs)
        {
            return;
        }

        int num = S(6);
        using Font font = new Font(Font, FontStyle.Bold);
        int num2 = _hbar.Left - S(4);
        for (int i = 0; i < _book.Sheets.Count; i++)
        {
            Worksheet worksheet = _book.Sheets[i];
            bool flag = i == _sheetIndex;
            int num3 = TextRenderer.MeasureText(g, worksheet.Name, flag ? font : Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(28);
            if (num + num3 > num2 - S(30))
            {
                break;
            }

            Rectangle rectangle = new Rectangle(num, rect.Top + S(3), num3, rect.Height - S(6));
            _tabRects.Add((i, rectangle));
            if (flag)
            {
                Painter.FillShape(g, CellBack, rectangle, S(5f), CornerShape);
                Painter.FillShape(
                    g,
                    t.Accent,
                    new RectangleF(rectangle.Left + S(8), rectangle.Bottom - S(3), rectangle.Width - S(16), S(2.5f)),
                    S(1.2f),
                    CornerShape);
            }
            else if (object.Equals(_hotTab, i))
            {
                Painter.FillShape(g, ColorUtil.Blend(HeaderBack, t.Text, 0.06f), rectangle, S(5f), CornerShape);
            }

            DrawText(
                g,
                worksheet.Name,
                flag ? font : Font,
                rectangle,
                flag ? t.Text : t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
            num += num3 + S(2);
        }

        _addTab = new Rectangle(num + S(2), rect.Top + S(4), S(26), rect.Height - S(8));
        if (object.Equals(_hotTab, -1))
        {
            Painter.FillShape(g, ColorUtil.Blend(HeaderBack, t.Text, 0.08f), _addTab, S(5f), CornerShape);
        }

        if (!_readOnly)
        {
            Painter.PlusGlyph(g, t.TextMuted, _addTab, S(10f), S(1.4f));
        }

        string text = SelectionStats();
        if (text.Length > 0 && _hbar.Width > S(260))
        {
            int num4 = TextRenderer.MeasureText(g, text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(16);
            _hbar.Width = Math.Max(S(120), Width - BarW - _hbar.Left - num4);
            DrawText(
                g,
                text,
                Font,
                new Rectangle(_hbar.Right + S(8), rect.Top, num4, rect.Height),
                t.TextMuted,
                TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        }
    }

    public string SelectionStats()
    {
        CellRange sel = SelectedRange;
        if (sel.IsSingle)
        {
            return "";
        }

        int num = 0;
        int num2 = 0;
        double num3 = 0.0;
        IEnumerable<object> enumerable = ((sel.Count <= 10000) ? (from a in sel.Cells()
                                                                  select Sheet.GetValue(a)) : (from kv in Sheet.Cells
                                                                                               where sel.Contains(kv.Key)
                                                                                               select kv.Value.Value));
        foreach (object item in enumerable)
        {
            if (item != null)
            {
                num++;
                if (item is double num4)
                {
                    num2++;
                    num3 += num4;
                }
            }
        }

        if (num == 0)
        {
            return "";
        }

        CultureInfo currentCulture = CultureInfo.CurrentCulture;
        return (num2 == 0)
            ? $"Count {num}"
            : $"Average {NumberFormatter.General(num3 / (double)num2)}   Count {num}   Sum {NumberFormatter.General(num3)}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ClearFonts();
            _book.Changed -= BookChanged;
            _tip?.Dispose();
        }

        base.Dispose(disposing);
    }

    private Rectangle MergedBounds(CellAddress a)
    {
        CellRange? mergeAt = Sheet.GetMergeAt(a);
        Rectangle result;
        if (mergeAt.HasValue)
        {
            CellRange valueOrDefault = mergeAt.GetValueOrDefault();
            result = RangeBounds(valueOrDefault);
        }
        else
        {
            result = GetCellBounds(a);
        }

        return result;
    }

    private CellRange ExpandToMerges(CellRange r)
    {
        IReadOnlyList<CellRange> mergedRanges = Sheet.MergedRanges;
        if (mergedRanges.Count == 0)
        {
            return r;
        }

        bool flag = true;
        while (flag)
        {
            flag = false;
            foreach (CellRange item in mergedRanges)
            {
                if (Worksheet.Overlaps(item, r)
                    && (item.Top < r.Top || item.Left < r.Left || item.Bottom > r.Bottom || item.Right > r.Right))
                {
                    r = new CellRange(
                        new CellAddress(Math.Min(r.Top, item.Top), Math.Min(r.Left, item.Left)),
                        new CellAddress(Math.Max(r.Bottom, item.Bottom), Math.Max(r.Right, item.Right)));
                    flag = true;
                }
            }
        }

        return r;
    }

    private CellAddress StepCell(CellAddress a, int dRow, int dCol)
    {
        int num = a.Row;
        int num2 = a.Col;
        CellRange? mergeAt = Sheet.GetMergeAt(a);
        if (mergeAt.HasValue)
        {
            CellRange valueOrDefault = mergeAt.GetValueOrDefault();
            if (true)
            {
                if (dRow > 0)
                {
                    num = valueOrDefault.Bottom;
                }

                if (dCol > 0)
                {
                    num2 = valueOrDefault.Right;
                }
            }
        }

        if (dRow != 0)
        {
            num = Along(num, dRow, 1048576, Sheet.IsRowHidden);
        }

        if (dCol != 0)
        {
            num2 = Along(num2, dCol, 16384, Sheet.IsColumnHidden);
        }

        return new CellAddress(num, num2);
        static int Along(int p, int delta, int max, Func<int, bool> hidden)
        {
            int num3 = Math.Sign(delta);
            for (int i = 0; i < Math.Abs(delta); i++)
            {
                int j;
                for (j = p + num3; j >= 0 && j < max && hidden(j); j += num3)
                {
                }

                if (j < 0 || j >= max)
                {
                    break;
                }

                p = j;
            }

            return p;
        }
    }

    public void MergeSelection(bool center = true)
    {
        CellRange r = SelectedRange;
        if (_readOnly || r.IsSingle || r.Count > 1000000)
        {
            return;
        }

        RecordSheet("Merge cells", () =>
        {
            _book.BeginUpdate();
            Sheet.Merge(r);
            if (center)
            {
                Sheet.SetStyle(CellRange.Of(r.TopLeft), (CellStyle s) => s with
                {
                    HAlign = CellHAlign.Center,
                    VAlign = CellVAlign.Center
                });
            }

            _book.EndUpdate();
        });
        Select(r);
    }

    public void UnmergeSelection()
    {
        CellRange r = SelectedRange;
        if (!_readOnly)
        {
            RecordSheet("Unmerge cells", () =>
            {
                Sheet.Unmerge(r);
            });
        }

        Invalidate();
    }

    public void HideRows()
    {
        CellRange r = SelectedRange;
        RecordSheet("Hide rows", () =>
        {
            Sheet.SetRowsHidden(r.Top, r.Bottom, hidden: true);
        });
        MoveOffHidden();
    }

    public void UnhideRows()
    {
        CellRange r = SelectedRange;
        RecordSheet("Unhide rows", () =>
        {
            Sheet.SetRowsHidden(Math.Max(0, r.Top - (r.IsSingle ? 1 : 0)), r.Bottom + (r.IsSingle ? 1 : 0), hidden: false);
        });
    }

    public void HideColumns()
    {
        CellRange r = SelectedRange;
        RecordSheet("Hide columns", () =>
        {
            Sheet.SetColumnsHidden(r.Left, r.Right, hidden: true);
        });
        MoveOffHidden();
    }

    public void UnhideColumns()
    {
        CellRange r = SelectedRange;
        RecordSheet("Unhide columns", () =>
        {
            Sheet.SetColumnsHidden(Math.Max(0, r.Left - (r.IsSingle ? 1 : 0)), r.Right + (r.IsSingle ? 1 : 0), hidden: false);
        });
    }

    private void MoveOffHidden()
    {
        if (!Sheet.IsRowHidden(_active.Row) && !Sheet.IsColumnHidden(_active.Col))
        {
            UpdateScrollBars();
            Invalidate();
            return;
        }

        CellAddress cellAddress = _active;
        if (Sheet.IsRowHidden(cellAddress.Row))
        {
            CellAddress cellAddress2 = StepCell(cellAddress, 1, 0);
            cellAddress = ((cellAddress2.Row != cellAddress.Row) ? cellAddress2 : StepCell(cellAddress, -1, 0));
        }

        if (Sheet.IsColumnHidden(cellAddress.Col))
        {
            CellAddress cellAddress3 = StepCell(cellAddress, 0, 1);
            cellAddress = ((cellAddress3.Col != cellAddress.Col) ? cellAddress3 : StepCell(cellAddress, 0, -1));
        }

        SetSelection(cellAddress, cellAddress);
    }

    private void PaintFilterButtons(Graphics g, XTheme t, List<int> cols)
    {
        _filterButtons.Clear();
        CellRange? autoFilterRange = Sheet.AutoFilterRange;
        if (!autoFilterRange.HasValue)
        {
            return;
        }

        CellRange valueOrDefault = autoFilterRange.GetValueOrDefault();
        if (RowH(valueOrDefault.Top) <= 0)
        {
            return;
        }

        int num = RowY(valueOrDefault.Top);
        int num2 = RowH(valueOrDefault.Top);
        if (num + num2 <= CellArea.Top || num >= CellArea.Bottom)
        {
            return;
        }

        int num3 = Math.Min(Z(18L), num2 - Z(3L));
        foreach (int col in cols)
        {
            if (col < valueOrDefault.Left || col > valueOrDefault.Right || ColW(col) <= num3 + Z(4L))
            {
                continue;
            }

            Rectangle rectangle = new Rectangle(ColX(col) + ColW(col) - num3 - Z(3L), num + (num2 - num3) / 2, num3, num3);
            bool flag = Sheet.ColumnFilters.ContainsKey(col);
            Painter.FillShape(
                g,
                flag ? ColorUtil.Blend(CellBack, t.Accent, 0.22f) : ColorUtil.Blend(CellBack, t.Text, 0.06f),
                rectangle,
                Z(3L),
                CornerShape);
            Painter.DrawShape(g, flag ? t.Accent : ColorUtil.Blend(CellBack, t.Text, 0.35f), 1f, rectangle, Z(3L), CornerShape);
            using Pen p = new Pen(flag ? t.Accent : t.TextMuted, Math.Max(1f, (float)Z(1L) * 1.4f));
            if (flag)
            {
                float num4 = (float)rectangle.Left + (float)rectangle.Width / 2f;
                float y = (float)rectangle.Top + (float)rectangle.Height * 0.28f;
                float y2 = (float)rectangle.Top + (float)rectangle.Height * 0.52f;
                float num5 = (float)rectangle.Top + (float)rectangle.Height * 0.74f;
                float num6 = (float)rectangle.Width * 0.3f;
                using SolidBrush brush = new SolidBrush(t.Accent);
                InlineArray6<PointF> buffer = default;
                buffer[0] = new PointF(num4 - num6, y);
                buffer[1] = new PointF(num4 + num6, y);
                buffer[2] = new PointF(num4 + num6 * 0.25f, y2);
                buffer[3] = new PointF(num4 + num6 * 0.25f, num5);
                buffer[4] = new PointF(num4 - num6 * 0.25f, num5 - num6 * 0.3f);
                buffer[5] = new PointF(num4 - num6 * 0.25f, y2);
                g.FillPolygon(brush, buffer);
            }
            else
            {
                DrawChevron(g, p, rectangle);
            }

            _filterButtons.Add((col, rectangle));
        }
    }

    private static void DrawChevron(Graphics g, Pen p, Rectangle b)
    {
        SmoothingMode smoothingMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float num = (float)b.Left + (float)b.Width / 2f;
        float num2 = (float)b.Top + (float)b.Height / 2f + 1f;
        float num3 = (float)b.Width * 0.2f;
        InlineArray3<PointF> buffer = default;
        buffer[0] = new PointF(num - num3, num2 - num3 / 2f);
        buffer[1] = new PointF(num, num2 + num3 / 2f);
        buffer[2] = new PointF(num + num3, num2 - num3 / 2f);
        g.DrawLines(p, buffer);
        g.SmoothingMode = smoothingMode;
    }

    private void PaintValidationButton(Graphics g, XTheme t)
    {
        _validationButton = Rectangle.Empty;
        if (_editor != null || _readOnly)
        {
            return;
        }

        DataValidation validation = Sheet.GetValidation(_active);
        if ((object)validation == null || validation.Type != ValidationType.List || !validation.ShowDropDown)
        {
            return;
        }

        Rectangle rect = MergedBounds(_active);
        if (!CellArea.IntersectsWith(rect))
        {
            return;
        }

        int num = Math.Min(Z(20L), Math.Max(Z(14L), rect.Height));
        Rectangle rectangle = new Rectangle(rect.Right + Z(1L), rect.Bottom - num, num, num);
        using (SolidBrush brush = new SolidBrush(ColorUtil.Blend(CellBack, t.Text, 0.07f)))
        {
            g.FillRectangle(brush, rectangle);
        }

        using (Pen pen = new Pen(ColorUtil.Blend(CellBack, t.Text, 0.35f)))
        {
            g.DrawRectangle(pen, rectangle.Left, rectangle.Top, rectangle.Width - 1, rectangle.Height - 1);
        }

        using Pen p = new Pen(t.Text, Math.Max(1f, (float)Z(1L) * 1.4f));
        DrawChevron(g, p, rectangle);
        _validationButton = rectangle;
    }

    private bool FeatureMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return false;
        }

        if (_validationButton.Contains(e.Location))
        {
            ShowValidationDropDown();
            return true;
        }

        foreach (var (col, rectangle) in _filterButtons)
        {
            if (rectangle.Contains(e.Location))
            {
                ShowFilterDropDown(col);
                return true;
            }
        }

        return false;
    }

    private void UpdateHoverNote(Point p)
    {
        CellAddress? cellAddress = null;
        if (CellArea.Contains(p) && Sheet.Notes.Count > 0 && _drag == Drag.None)
        {
            CellAddress cellAddress2 = new CellAddress(RowAt(p.Y), ColAt(p.X));
            CellRange? mergeAt = Sheet.GetMergeAt(cellAddress2);
            if (mergeAt.HasValue)
            {
                CellRange valueOrDefault = mergeAt.GetValueOrDefault();
                if (true)
                {
                    cellAddress2 = valueOrDefault.TopLeft;
                }
            }

            if (Sheet.GetNote(cellAddress2) != null)
            {
                cellAddress = cellAddress2;
            }
        }

        if (cellAddress == _hoverNote)
        {
            return;
        }

        _hoverNote = cellAddress;
        if (cellAddress.HasValue)
        {
            CellAddress valueOrDefault2 = cellAddress.GetValueOrDefault();
            if (true)
            {
                ShowCallout(ref _noteCallout, "", Sheet.GetNote(valueOrDefault2), MergedBounds(valueOrDefault2), note: true);
                return;
            }
        }

        if (_noteCallout != null)
        {
            _noteCallout.Visible = false;
        }
    }

    public void ShowNote(CellAddress a)
    {
        CellRange? mergeAt = Sheet.GetMergeAt(a);
        if (mergeAt.HasValue)
        {
            CellRange valueOrDefault = mergeAt.GetValueOrDefault();
            if (true)
            {
                a = valueOrDefault.TopLeft;
            }
        }

        string note = Sheet.GetNote(a);
        if (note != null)
        {
            ScrollIntoView(a);
            _hoverNote = a;
            ShowCallout(ref _noteCallout, "", note, MergedBounds(a), note: true);
        }
    }

    private void ShowInputMessage()
    {
        if (_inputCallout != null)
        {
            _inputCallout.Visible = false;
        }

        DataValidation validation = Sheet.GetValidation(_active);
        if ((object)validation == null)
        {
            return;
        }

        string inputMessage = validation.InputMessage;
        if (inputMessage != null
            && inputMessage.Length > 0
            && SelectedRange == ExpandToMerges(CellRange.Of(_active))
            && CellArea.IntersectsWith(MergedBounds(_active)))
        {
            ref CellCallout? inputCallout = ref _inputCallout;
            if (validation.ErrorTitle.Length > 0)
            {
            }

            ShowCallout(ref inputCallout, "", validation.InputMessage, MergedBounds(_active), note: false);
        }
    }

    private void ShowCallout(ref CellCallout? callout, string title, string body, Rectangle cell, bool note)
    {
        if (callout == null)
        {
            callout = new CellCallout(note);
            Controls.Add(callout);
        }

        callout.Title = title;
        callout.Body = body;
        Size size = callout.Measure(S(220));
        int num = cell.Right + S(6);
        int num2 = (note ? cell.Top : (cell.Bottom + S(4)));
        if (num + size.Width > ClientSize.Width - S(4))
        {
            num = Math.Max(CellArea.Left, cell.Left - size.Width - S(6));
        }

        if (num2 + size.Height > CellArea.Bottom)
        {
            num2 = Math.Max(CellArea.Top, cell.Top - size.Height - S(4));
        }

        callout.SetBounds(num, num2, size.Width, size.Height);
        callout.Visible = true;
        callout.BringToFront();
        callout.Invalidate();
    }

    public void SetNote(string? text)
    {
        if (!_readOnly)
        {
            CellAddress a = _active;
            RecordSheet(string.IsNullOrEmpty(text) ? "Delete note" : "Note", () =>
            {
                Sheet.SetNote(a, text);
            });
            _hoverNote = null;
            Invalidate();
        }
    }

    public void EditNote()
    {
        if (!_readOnly)
        {
            string text = PromptForm.Ask(
                FindForm(),
                (Sheet.GetNote(_active) == null) ? "New note" : "Edit note",
                $"Note for {_active}",
                Sheet.GetNote(_active) ?? "",
                multiline: true,
                Font);
            if (text != null)
            {
                SetNote(text.Trim());
            }
        }
    }

    public void SetValidation(DataValidation rule)
    {
        if (!_readOnly)
        {
            CellRange r = SelectedRange;
            RecordSheet("Data validation", () =>
            {
                Sheet.RemoveValidation(r);
                Sheet.AddValidation(rule with
                {
                    Range = r
                });
            });
            Invalidate();
        }
    }

    public void ClearValidation()
    {
        CellRange r = SelectedRange;
        if (!_readOnly)
        {
            RecordSheet("Clear validation", () =>
            {
                Sheet.RemoveValidation(r);
            });
        }

        Invalidate();
    }

    public void ShowValidationDialog()
    {
        if (_readOnly)
        {
            return;
        }

        using DataValidationForm dataValidationForm = new DataValidationForm(this, Sheet.GetValidation(_active));
        dataValidationForm.ShowDialog(FindForm());
    }

    public List<string> GetValidationItems(CellAddress a)
    {
        DataValidation validation = Sheet.GetValidation(a);
        return ((object)validation != null && validation.Type == ValidationType.List) ? Sheet.GetListItems(validation) : new List<string>();
    }

    public void ShowValidationDropDown()
    {
        List<string> items = GetValidationItems(_active);
        if (items.Count != 0)
        {
            CellAddress cell = _active;
            Rectangle rectangle = MergedBounds(cell);
            PickList list = new PickList
            {
                Font = FontFor(CellStyle.Default)
            };
            list.SetItems(items.Select((string i) => new PickItem(i, "", IsName: false)).ToList());
            list.SelectedIndex = Math.Max(
                0,
                items.FindIndex((string i) => i.Equals(Sheet.GetText(cell), StringComparison.CurrentCultureIgnoreCase)));
            int width = Math.Max(rectangle.Width + _validationButton.Width, S(140));
            int height = Math.Min(items.Count, 8) * list.RowHeight + 2;
            list.Size = new Size(width, height);
            ToolStripDropDown dd = new ToolStripDropDown
            {
                AutoSize = false,
                Padding = Padding.Empty,
                DropShadowEnabled = true,
                Size = list.Size
            };
            dd.Items.Add(new ToolStripControlHost(list)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false,
                Size = list.Size
            });
            list.Picked += (object? _, EventArgs _) =>
            {
                dd.Close();
                ChooseListItem(cell, items[list.SelectedIndex]);
            };
            dd.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
            {
                BeginInvoke(dd.Dispose);
            };
            if (_inputCallout != null)
            {
                _inputCallout.Visible = false;
            }

            dd.Show(this, new Point(rectangle.Left, rectangle.Bottom + 1));
            list.Focus();
        }
    }

    public void ChooseListItem(CellAddress cell, string item)
    {
        if (!_readOnly)
        {
            Record("Choose " + item, CellRange.Of(cell), () =>
            {
                Sheet.SetInput(cell, item);
            });
            CellChanged?.Invoke(this, new CellEventArgs(Sheet, cell));
            UpdateFormulaBar();
            Invalidate();
        }
    }

    private bool PassesValidation(CellAddress cell, string input)
    {
        string text = Sheet.Validate(cell, input);
        if (text == null)
        {
            return true;
        }

        CellValidationEventArgs e = new CellValidationEventArgs(Sheet, cell, input, text);
        ValidationFailed?.Invoke(this, e);
        Form? owner;
        string caption;
        if (!e.Handled)
        {
            DataValidation validation = Sheet.GetValidation(cell);
            owner = FindForm();
            if ((object)validation != null)
            {
                string errorTitle = validation.ErrorTitle;
                if (errorTitle != null && errorTitle.Length > 0)
                {
                    caption = validation.ErrorTitle;
                    goto IL_00c8;
                }
            }

            caption = "Invalid entry";
            goto IL_00c8;
        }

        goto IL_00da;
    IL_00c8:
        e.Retry = XMessageBox.Show(owner, text, caption, MessageBoxButtons.RetryCancel, MessageBoxIcon.Hand) == DialogResult.Retry;
        goto IL_00da;
    IL_00da:
        if (e.Retry)
        {
            BeginInvoke(() =>
            {
                SetSelection(cell, cell);
                BeginEdit(input);
            });
        }

        return false;
    }

    public void AddConditionalFormat(ConditionalFormat format)
    {
        if (!_readOnly)
        {
            CellRange r = SelectedRange;
            RecordSheet("Conditional format", () =>
            {
                Sheet.AddConditionalFormat(format with
                {
                    Range = r
                });
            });
            Invalidate();
        }
    }

    public void ClearConditionalFormats()
    {
        CellRange r = SelectedRange;
        if (!_readOnly)
        {
            RecordSheet("Clear rules", () =>
            {
                Sheet.RemoveConditionalFormats(r);
            });
        }

        Invalidate();
    }

    private ToolStripMenuItem ConditionalMenu(bool edit)
    {
        ToolStripMenuItem m = new ToolStripMenuItem("Conditional formatting")
        {
            Enabled = edit
        };
        Add("Greater than…", () =>
        {
            string text = Ask("Format cells greater than");
            return (text != null) ? new ConditionalFormat
            {
                Type = ConditionType.CellValue,
                Operator = ValidationOperator.Greater,
                Value1 = text,
                BackColor = BadBack,
                ForeColor = BadFore
            } : null;
        });
        Add("Less than…", () =>
        {
            string text = Ask("Format cells less than");
            return (text != null) ? new ConditionalFormat
            {
                Type = ConditionType.CellValue,
                Operator = ValidationOperator.Less,
                Value1 = text,
                BackColor = BadBack,
                ForeColor = BadFore
            } : null;
        });
        Add("Text that contains…", () =>
        {
            string text = Ask("Format cells containing");
            return (text != null) ? new ConditionalFormat
            {
                Type = ConditionType.TextContains,
                Value1 = text,
                BackColor = GoodBack,
                ForeColor = GoodFore
            } : null;
        });
        Add("Duplicate values", () => new ConditionalFormat
        {
            Type = ConditionType.Duplicate,
            BackColor = BadBack,
            ForeColor = BadFore
        });
        m.DropDownItems.Add(new ToolStripSeparator());
        Add("Top 10 items", () => new ConditionalFormat
        {
            Type = ConditionType.Top,
            Rank = 10,
            BackColor = GoodBack,
            ForeColor = GoodFore
        });
        Add("Bottom 10 items", () => new ConditionalFormat
        {
            Type = ConditionType.Bottom,
            Rank = 10,
            BackColor = BadBack,
            ForeColor = BadFore
        });
        Add("Above average", () => new ConditionalFormat
        {
            Type = ConditionType.AboveAverage,
            BackColor = GoodBack,
            ForeColor = GoodFore
        });
        Add("Below average", () => new ConditionalFormat
        {
            Type = ConditionType.BelowAverage,
            BackColor = BadBack,
            ForeColor = BadFore
        });
        m.DropDownItems.Add(new ToolStripSeparator());
        Add("Data bars", () => new ConditionalFormat
        {
            Type = ConditionType.DataBar
        });
        Add("Color scale: red – yellow – green", () => new ConditionalFormat
        {
            Type = ConditionType.ColorScale3
        });
        Add("Color scale: white – blue", () => new ConditionalFormat
        {
            Type = ConditionType.ColorScale2,
            MinColor = Color.White,
            MaxColor = Color.FromArgb(90, 138, 198)
        });
        m.DropDownItems.Add(new ToolStripSeparator());
        m.DropDownItems.Add(new ToolStripMenuItem("Clear rules from selection", null, (object? _, EventArgs _) =>
        {
            ClearConditionalFormats();
        })
        {
            Enabled = Sheet.ConditionalFormats.Any((ConditionalFormat f) => Worksheet.Overlaps(f.Range, SelectedRange))
        });
        return m;
        void Add(string text, Func<ConditionalFormat?> make)
        {
            m.DropDownItems.Add(new ToolStripMenuItem(text, null, (object? _, EventArgs _) =>
            {
                ConditionalFormat conditionalFormat = make();
                if ((object)conditionalFormat != null)
                {
                    AddConditionalFormat(conditionalFormat);
                }
            }));
        }

        string? Ask(string title)
        {
            return PromptForm.Ask(FindForm(), title, title, Sheet.GetText(_active), multiline: false, Font);
        }
    }

    public void ToggleAutoFilter()
    {
        if (_readOnly)
        {
            return;
        }

        if (Sheet.AutoFilterRange.HasValue)
        {
            RecordSheet("Remove filter", () =>
            {
                Sheet.SetAutoFilter(null);
            });
            return;
        }

        CellRange selectedRange = SelectedRange;
        CellRange table = (selectedRange.IsSingle ? CurrentRegion(_active) : selectedRange);
        if (table.Rows >= 1)
        {
            RecordSheet("Filter", () =>
            {
                Sheet.SetAutoFilter(table);
            });
        }
    }

    public void FilterColumn(int col, IEnumerable<string>? values)
    {
        List<string> list = values?.ToList();
        RecordSheet((list == null) ? "Clear filter" : "Filter", () =>
        {
            Sheet.SetColumnFilter(col, list);
        });
        MoveOffHidden();
    }

    public void SortFilterColumn(int col, bool ascending)
    {
        if (_readOnly)
        {
            return;
        }

        CellRange? autoFilterRange = Sheet.AutoFilterRange;
        CellRange valueOrDefault = default;
        int num;
        if (autoFilterRange.HasValue)
        {
            valueOrDefault = autoFilterRange.GetValueOrDefault();
            num = 1;
        }
        else
        {
            num = 0;
        }

        if (num != 0)
        {
            CellRange range = valueOrDefault with
            {
                Bottom = Sheet.FilterBottom()
            };
            RecordSheet(ascending ? "Sort A to Z" : "Sort Z to A", () =>
            {
                Sheet.Sort(range, col, ascending, hasHeader: true);
                Sheet.ApplyFilter();
            });
            Invalidate();
        }
    }

    public void ShowFilterDropDown(int col)
    {
        CellRange? autoFilterRange = Sheet.AutoFilterRange;
        if (!autoFilterRange.HasValue)
        {
            return;
        }

        CellRange valueOrDefault = autoFilterRange.GetValueOrDefault();
        if (true)
        {
            SheetFilterPopup sheetFilterPopup = new SheetFilterPopup(this, col);
            Rectangle item = _filterButtons.FirstOrDefault(((int Col, Rectangle Bounds) x) => x.Col == col).Bounds;
            sheetFilterPopup.Show(this, new Point(Math.Max(0, item.Right - sheetFilterPopup.Width), item.Bottom + 2));
        }
    }

    public static string GetFunctionSignature(string name)
    {
        string value;
        return s_signatures.TryGetValue(name, out value) ? value : "…";
    }

    private void HookAssist(TextBox tb)
    {
        tb.TextChanged += (object? _, EventArgs _) =>
        {
            if (tb.Focused || tb == _editor)
            {
                UpdateAssist();
            }
        };
        tb.KeyUp += (object? _, KeyEventArgs e) =>
        {
            Keys keyCode = e.KeyCode;
            if (((uint)(keyCode - 35) <= 2u || keyCode == Keys.Right) ? true : false)
            {
                UpdateAssist();
            }
        };
        tb.MouseUp += (object? _, MouseEventArgs _) =>
        {
            UpdateAssist();
        };
    }

    private void UpdateAssist()
    {
        TextBox editTarget = EditTarget;
        if (_editor == null || editTarget == null || !editTarget.Text.StartsWith('='))
        {
            HideAssist();
            return;
        }

        string text = editTarget.Text;
        int num = Math.Min(editTarget.SelectionStart, text.Length);
        bool flag = text.Substring(0, num).Count((char ch) => ch == '"') % 2 == 1;
        int num2;
        for (num2 = num; num2 > 0; num2--)
        {
            if (!char.IsLetterOrDigit(text[num2 - 1]))
            {
                char c = text[num2 - 1];
                if (c != '.' && c != '_')
                {
                    break;
                }
            }
        }

        string text2;
        if (!flag)
        {
            int num3 = num2;
            text2 = text.Substring(num3, num - num3);
        }
        else
        {
            text2 = "";
        }

        string word = text2;
        int num4;
        if (num2 > 0)
        {
            char c = text[num2 - 1];
            num4 = ((c == '!' || c == '$' || c == ':' || char.IsLetterOrDigit(text[num2 - 1])) ? 1 : 0);
        }
        else
        {
            num4 = 0;
        }

        bool flag2 = (byte)num4 != 0;
        Rectangle bounds = editTarget.Bounds;
        int num5 = bounds.Bottom + S(2);
        (string, int)? tuple = CurrentCall(text, num);
        if (tuple.HasValue)
        {
            var (text3, arg) = tuple.GetValueOrDefault();
            if (s_signatures.ContainsKey(text3) || Evaluator.FunctionNames.Contains(text3, StringComparer.OrdinalIgnoreCase))
            {
                if (_sigTip == null)
                {
                    _sigTip = AddChild(new SignatureTip());
                }

                _sigTip.Set(text3.ToUpperInvariant(), GetFunctionSignature(text3), arg, Font);
                int num6 = ((num5 + _sigTip.Height + S(192) > ClientSize.Height) ? (bounds.Top - _sigTip.Height - S(2)) : num5);
                _sigTip.Location = new Point(Math.Max(0, bounds.Left), Math.Max(0, num6));
                _sigTip.Visible = true;
                _sigTip.BringToFront();
                if (num6 >= num5)
                {
                    num5 = _sigTip.Bottom + S(2);
                }

                goto IL_02b4;
            }
        }

        if (_sigTip != null)
        {
            _sigTip.Visible = false;
        }

        goto IL_02b4;
    IL_02b4:
        if (word.Length == 0 || !char.IsLetter(word[0]) || (flag2 && false))
        {
            if (_assist != null)
            {
                _assist.Visible = false;
            }

            return;
        }

        List<PickItem> list = (from n in Evaluator.FunctionNames
                               where n.StartsWith(word, StringComparison.OrdinalIgnoreCase)
                               select new PickItem(n, "ƒ", IsName: false)).Concat(from n in _book.Names
                                                                                  where n.Name.StartsWith(
                                                                                      word,
                                                                                      StringComparison.OrdinalIgnoreCase)
                                                                                  select new PickItem(
                                                                                      n.Name,
                                                                                      n.RefersTo,
                                                                                      IsName: true)).Take(200).ToList();
        if (list.Count == 0
            || (list.Count == 1 && list[0].Text.Equals(word, StringComparison.OrdinalIgnoreCase) && num < text.Length && text[num] == '('))
        {
            if (_assist != null)
            {
                _assist.Visible = false;
            }

            return;
        }

        if (_assist == null)
        {
            _assist = AddChild(new PickList());
            _assist.Picked += (object? _, EventArgs _) =>
            {
                AcceptAssist();
            };
        }

        _assistStart = num2;
        _assist.Font = Font;
        _assist.SetItems(list);
        _assist.SelectedIndex = 0;
        int num7 = Math.Min(list.Count, 8);
        int num8 = num7 * _assist.RowHeight + 2;
        int num9 = num5;
        if (num9 + num8 > ClientSize.Height)
        {
            SignatureTip sigTip = _sigTip;
            int num10 = ((sigTip != null && sigTip.Visible && _sigTip.Top < bounds.Top) ? _sigTip.Top : bounds.Top);
            num9 = Math.Max(0, num10 - num8 - S(2));
        }

        _assist.SetBounds(Math.Max(0, Math.Min(bounds.Left, ClientSize.Width - S(260))), num9, S(260), num8);
        _assist.Visible = true;
        _assist.BringToFront();
    }

    private T AddChild<T>(T c) where T : Control
    {
        c.Visible = false;
        Controls.Add(c);
        return c;
    }

    internal static (string Name, int Arg)? CurrentCall(string text, int caret)
    {
        int num = 0;
        int num2 = 0;
        if (text.Substring(0, caret).Count((char ch) => ch == '"') % 2 == 1)
        {
            return null;
        }

        bool flag = false;
        for (int num3 = caret - 1; num3 >= 0; num3--)
        {
            char c = text[num3];
            if (c == '"')
            {
                flag = !flag;
            }
            else if (!flag)
            {
                switch (c)
                {
                    case ')':
                        num++;
                        break;
                    case '(':
                        if (num == 0)
                        {
                            int num4 = num3;
                            int num5;
                            for (num5 = num3; num5 > 0; num5--)
                            {
                                if (!char.IsLetterOrDigit(text[num5 - 1]))
                                {
                                    char c2 = text[num5 - 1];
                                    if (c2 != '.' && c2 != '_')
                                    {
                                        break;
                                    }
                                }
                            }

                            (string, int)? result;
                            if (num5 >= num4)
                            {
                                result = null;
                            }
                            else
                            {
                                int num6 = num5;
                                result = (text.Substring(num6, num4 - num6), num2);
                            }

                            return result;
                        }

                        num--;
                        break;
                    case ',':
                    case ';':
                        if (num == 0)
                        {
                            num2++;
                        }

                        break;
                }
            }
        }

        return null;
    }

    private void AcceptAssist()
    {
        TextBox editTarget = EditTarget;
        PickList assist = _assist;
        if (assist != null && assist.Visible && editTarget != null && _assist.SelectedIndex >= 0)
        {
            PickItem pickItem = _assist.Items[_assist.SelectedIndex];
            int num = Math.Min(editTarget.SelectionStart, editTarget.Text.Length);
            int num2 = Math.Min(_assistStart, num);
            string text = (pickItem.IsName
                ? pickItem.Text
                : (pickItem.Text + ((num < editTarget.Text.Length && editTarget.Text[num] == '(') ? "" : "(")));
            editTarget.Text = editTarget.Text.Substring(0, num2) + text + editTarget.Text.Substring(num);
            editTarget.SelectionStart = num2 + text.Length;
            if (editTarget == _formulaBox && _editor != null)
            {
                _syncing = true;
                _editor.Text = editTarget.Text;
                _syncing = false;
            }

            _assist.Visible = false;
            UpdateAssist();
            if (_assist != null)
            {
                _assist.Visible = false;
            }
        }
    }

    private bool AssistKeyDown(KeyEventArgs e)
    {
        PickList assist = _assist;
        if (assist == null || !assist.Visible)
        {
            return false;
        }

        Keys keyCode = e.KeyCode;
        Keys keys = keyCode;
        if (keys <= Keys.Escape)
        {
            if (keys != Keys.Tab)
            {
                if (keys != Keys.Return)
                {
                    if (keys != Keys.Escape)
                    {
                        goto IL_0154;
                    }

                    _assist.Visible = false;
                }
                else
                {
                    if (e.Control)
                    {
                        goto IL_0154;
                    }

                    AcceptAssist();
                }
            }
            else
            {
                AcceptAssist();
            }
        }
        else if (keys <= Keys.Next)
        {
            if (keys != Keys.Prior)
            {
                if (keys != Keys.Next)
                {
                    goto IL_0154;
                }

                _assist.SelectedIndex = Math.Min(_assist.Items.Count - 1, _assist.SelectedIndex + 7);
            }
            else
            {
                _assist.SelectedIndex = Math.Max(0, _assist.SelectedIndex - 7);
            }
        }
        else if (keys != Keys.Up)
        {
            if (keys != Keys.Down)
            {
                goto IL_0154;
            }

            _assist.SelectedIndex = Math.Min(_assist.Items.Count - 1, _assist.SelectedIndex + 1);
        }
        else
        {
            _assist.SelectedIndex = Math.Max(0, _assist.SelectedIndex - 1);
        }

        bool handled = (e.SuppressKeyPress = true);
        e.Handled = handled;
        return true;
    IL_0154:
        return false;
    }

    private void HideAssist()
    {
        if (_assist != null)
        {
            _assist.Visible = false;
        }

        if (_sigTip != null)
        {
            _sigTip.Visible = false;
        }
    }

    private static string QuoteSheet(string name)
    {
        return name.All((char ch) => char.IsLetterOrDigit(ch) || ch == '_') ? name : ("'" + name.Replace("'", "''") + "'");
    }

    private static string Abs(CellAddress a)
    {
        return $"${CellAddress.ColumnName(a.Col)}${a.Row + 1}";
    }

    public string AbsoluteReference(CellRange r)
    {
        return QuoteSheet(Sheet.Name) + "!" + (r.IsSingle
            ? Abs(r.TopLeft)
            : (Abs(r.TopLeft) + ":" + Abs(new CellAddress(r.Bottom, r.Right))));
    }

    public void DefineName(string name)
    {
        _book.DefineName(name, AbsoluteReference(SelectedRange));
        UpdateFormulaBar();
    }

    public bool GoToName(string name)
    {
        (Worksheet, CellRange)? tuple = _book.ResolveName(name, Sheet);
        if (tuple.HasValue)
        {
            var (item, range) = tuple.GetValueOrDefault();
            if (true)
            {
                int num = _book.Sheets.ToList().IndexOf(item);
                if (num >= 0 && num != _sheetIndex)
                {
                    ActiveSheetIndex = num;
                }

                Select(range);
                return true;
            }
        }

        return false;
    }

    private bool NameBoxGo(string text)
    {
        if (GoTo(text) || GoToName(text))
        {
            return true;
        }

        if (!XUI.Spreadsheet.Workbook.IsValidName(text) || _readOnly)
        {
            return false;
        }

        DefineName(text);
        return true;
    }

    private string? NameForSelection(CellRange sel)
    {
        foreach (DefinedName name in _book.Names)
        {
            (Worksheet, CellRange)? tuple = _book.ResolveName(name.Name, Sheet);
            if (tuple.HasValue)
            {
                var (worksheet, cellRange) = tuple.GetValueOrDefault();
                if (worksheet == Sheet && cellRange == sel)
                {
                    return name.Name;
                }
            }
        }

        return null;
    }

    public void ShowFindReplace(bool replace)
    {
        CommitEdit();
        if (_findForm == null || _findForm.IsDisposed)
        {
            _findForm = new FindReplaceForm(this);
        }

        _findForm.SetMode(replace && !_readOnly, Sheet.GetText(_active));
        if (!_findForm.Visible)
        {
            _findForm.Show(FindForm());
        }

        _findForm.Activate();
    }

    private static bool CellMatches(Worksheet s, CellAddress a, string what, FindOptions o)
    {
        string text = (o.InFormulas ? s.GetInput(a) : s.GetText(a));
        StringComparison comparisonType = ((!o.MatchCase) ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);
        return o.EntireCell ? string.Equals(text, what, comparisonType) : (what.Length > 0 && text.Contains(what, comparisonType));
    }

    private List<Worksheet> SearchSheets(FindOptions o)
    {
        if (!o.AllSheets)
        {
            int num = 1;
            List<Worksheet> list = new List<Worksheet>(num);
            CollectionsMarshal.SetCount(list, num);
            CollectionsMarshal.AsSpan(list)[0] = Sheet;
            return list;
        }

        List<Worksheet> source = _book.Sheets.ToList();
        List<Worksheet> list2 = new List<Worksheet>();
        list2.AddRange(source.Skip(_sheetIndex));
        list2.AddRange(source.Take(_sheetIndex));
        return list2;
    }

    public List<(Worksheet Sheet, CellAddress Cell)> FindAll(string what, FindOptions? options = null)
    {
        FindOptions o = options ?? new FindOptions();
        List<(Worksheet, CellAddress)> list = new List<(Worksheet, CellAddress)>();
        if (what.Length == 0)
        {
            return list;
        }

        foreach (Worksheet s in SearchSheets(o))
        {
            list.AddRange(from kv in s.Cells
                          where kv.Value.Value != null || s.GetInput(kv.Key).Length > 0
                          select kv.Key into a
                          where CellMatches(s, a, what, o)
                          orderby a.Row, a.Col
                          select (s: s, a: a));
        }

        return list;
    }

    public bool FindNext(string what, FindOptions? options = null, bool backwards = false)
    {
        FindOptions options2 = options ?? new FindOptions();
        List<(Worksheet, CellAddress)> list = FindAll(what, options2);
        if (list.Count == 0)
        {
            return false;
        }

        List<Worksheet> order = _book.Sheets.ToList();
        long here = Key(Sheet, _active);
        (Worksheet, CellAddress) tuple = (backwards
            ? list.LastOrDefault(((Worksheet Sheet, CellAddress Cell) x) => Key(x.Sheet, x.Cell) < here)
            : list.FirstOrDefault(((Worksheet Sheet, CellAddress Cell) x) => Key(x.Sheet, x.Cell) > here));
        if (tuple.Item1 == null)
        {
            (Worksheet, CellAddress) tuple2;
            if (!backwards)
            {
                tuple2 = list[0];
            }
            else
            {
                tuple2 = list[list.Count - 1];
            }

            tuple = tuple2;
        }

        int num = order.IndexOf(tuple.Item1);
        if (num != _sheetIndex)
        {
            ActiveSheetIndex = num;
        }

        if (Sheet.IsRowHidden(tuple.Item2.Row) || Sheet.IsColumnHidden(tuple.Item2.Col))
        {
        }

        Select(CellRange.Of(tuple.Item2));
        return true;
        long Key(Worksheet s, CellAddress a)
        {
            return ((long)((order.IndexOf(s) - _sheetIndex + order.Count) % order.Count) << 40) | ((long)a.Row << 16) | (uint)a.Col;
        }
    }

    private static string ReplaceText(string input, string what, string with, FindOptions o)
    {
        return o.EntireCell
            ? with
            : Regex.Replace(
                input,
                Regex.Escape(what),
                with.Replace("$", "$$"),
                (!o.MatchCase) ? (RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) : RegexOptions.None);
    }

    public bool ReplaceNext(string what, string with, FindOptions? options = null)
    {
        FindOptions o = options ?? new FindOptions();
        if (_readOnly)
        {
            return false;
        }

        bool result = false;
        if (CellMatches(Sheet, _active, what, o with
        {
            InFormulas = true
        }))
        {
            CellAddress a = _active;
            string input = Sheet.GetInput(a);
            Record("Replace", CellRange.Of(a), () =>
            {
                Sheet.SetInput(a, ReplaceText(input, what, with, o));
            });
            result = true;
        }

        FindNext(what, o);
        return result;
    }

    public int ReplaceAll(string what, string with, FindOptions? options = null)
    {
        FindOptions? obj = options ?? new FindOptions();
        FindOptions o = obj with
        {
            InFormulas = true
        };
        if (_readOnly || what.Length == 0)
        {
            return 0;
        }

        List<(Worksheet Sheet, CellAddress Cell)> hits = FindAll(what, o);
        if (hits.Count == 0)
        {
            return 0;
        }

        RecordSheet("Replace all", () =>
        {
            _book.BeginUpdate();
            foreach (var (worksheet, a) in hits)
            {
                worksheet.SetInput(a, ReplaceText(worksheet.GetInput(a), what, with, o));
            }

            _book.EndUpdate();
        });
        Invalidate();
        return hits.Count;
    }

    private void AddFeatureMenuItems(XContextMenuStrip menu, bool edit)
    {
        CellRange selectedRange = SelectedRange;
        menu.Items.Add(new ToolStripSeparator());
        if (SelectionHasMerges)
        {
            Item(menu.Items, "Unmerge cells", UnmergeSelection, "", edit);
        }
        else
        {
            Item(menu.Items, "Merge && center", () =>
            {
                MergeSelection();
            }, "", edit && !selectedRange.IsSingle);
        }

        ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("Hide && unhide")
        {
            Enabled = edit
        };
        Item(toolStripMenuItem.DropDownItems, "Hide rows", HideRows);
        Item(toolStripMenuItem.DropDownItems, "Unhide rows", UnhideRows);
        Item(toolStripMenuItem.DropDownItems, "Hide columns", HideColumns);
        Item(toolStripMenuItem.DropDownItems, "Unhide columns", UnhideColumns);
        menu.Items.Add(toolStripMenuItem);
        bool flag = Sheet.GetNote(_active) != null;
        Item(menu.Items, flag ? "Edit note" : "New note", EditNote, "Shift+F2", edit);
        if (flag)
        {
            Item(menu.Items, "Delete note", () =>
            {
                SetNote(null);
            }, "", edit);
        }

        menu.Items.Add(ConditionalMenu(edit));
        Item(menu.Items, "Data validation…", ShowValidationDialog, "", edit);
        Item(menu.Items, Sheet.AutoFilterRange.HasValue ? "Remove filter" : "Filter", ToggleAutoFilter, "Ctrl+Shift+L", edit);
        Item(menu.Items, "Find and replace…", () =>
        {
            ShowFindReplace(!_readOnly);
        }, "Ctrl+H");
        static void Item(ToolStripItemCollection items, string text, Action a, string keys = "", bool enabled = true)
        {
            items.Add(new ToolStripMenuItem(text, null, (object? _, EventArgs _) =>
            {
                a();
            })
            {
                ShortcutKeyDisplayString = keys,
                Enabled = enabled
            });
        }
    }

    private bool FeatureKeyDown(KeyEventArgs e)
    {
        switch (e.KeyData)
        {
            case Keys.F | Keys.Control:
                ShowFindReplace(replace: false);
                return true;
            case Keys.H | Keys.Control:
                ShowFindReplace(replace: true);
                return true;
            case Keys.L | Keys.Shift | Keys.Control:
                ToggleAutoFilter();
                return true;
            case Keys.F2 | Keys.Shift:
                EditNote();
                return true;
            case Keys.Down | Keys.Alt:
                {
                    if (GetValidationItems(_active).Count > 0)
                    {
                        ShowValidationDropDown();
                        return true;
                    }

                    CellRange? autoFilterRange = Sheet.AutoFilterRange;
                    if (autoFilterRange.HasValue)
                    {
                        CellRange valueOrDefault = autoFilterRange.GetValueOrDefault();
                        if (_active.Row == valueOrDefault.Top && _active.Col >= valueOrDefault.Left && _active.Col <= valueOrDefault.Right)
                        {
                            ShowFilterDropDown(_active.Col);
                            return true;
                        }
                    }

                    return false;
                }

            case Keys.Escape:
                {
                    CellCallout inputCallout = _inputCallout;
                    if (inputCallout != null && inputCallout.Visible)
                    {
                        _inputCallout.Visible = false;
                    }

                    return false;
                }

            default:
                return false;
        }
    }

    public void Select(CellRange range)
    {
        CommitEdit();
        _active = range.TopLeft;
        _selEnd = new CellAddress(range.Bottom, range.Right);
        CellRange? mergeAt = Sheet.GetMergeAt(_active);
        if (mergeAt.HasValue)
        {
            CellRange valueOrDefault = mergeAt.GetValueOrDefault();
            if (true)
            {
                if (range.IsSingle)
                {
                    _selEnd = new CellAddress(valueOrDefault.Bottom, valueOrDefault.Right);
                }

                _active = valueOrDefault.TopLeft;
            }
        }

        AfterSelect(scroll: true);
    }

    public bool GoTo(string reference)
    {
        if (!CellRange.TryParse(reference, out var r))
        {
            return false;
        }

        Select(r);
        return true;
    }

    private void SetSelection(CellAddress active, CellAddress end, bool scroll = true)
    {
        _active = Clamp(active);
        _selEnd = Clamp(end);
        CellRange? mergeAt = Sheet.GetMergeAt(_active);
        if (mergeAt.HasValue)
        {
            CellRange valueOrDefault = mergeAt.GetValueOrDefault();
            if (true)
            {
                if (_selEnd == _active)
                {
                    _selEnd = new CellAddress(valueOrDefault.Bottom, valueOrDefault.Right);
                }

                _active = valueOrDefault.TopLeft;
            }
        }

        AfterSelect(scroll);
    }

    private static CellAddress Clamp(CellAddress a)
    {
        return new CellAddress(Math.Clamp(a.Row, 0, 1048575), Math.Clamp(a.Col, 0, 16383));
    }

    private void AfterSelect(bool scroll)
    {
        if (scroll)
        {
            ScrollIntoView((_selEnd.Row == 1048575 || _selEnd.Col == 16383) ? _active : _selEnd);
        }

        UpdateFormulaBar();
        UpdateScrollBars();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        ShowInputMessage();
    }

    private void UpdateFormulaBar()
    {
        CellRange selectedRange = SelectedRange;
        _nameBox.Text = NameForSelection(selectedRange) ?? (selectedRange.IsSingle
            ? _active.ToString()
            : ((selectedRange.Top == 0 && selectedRange.Bottom == 1048575)
                ? (CellAddress.ColumnName(selectedRange.Left) + ":" + CellAddress.ColumnName(selectedRange.Right))
                : ((selectedRange.Left == 0 && selectedRange.Right == 16383)
                    ? $"{selectedRange.Top + 1}:{selectedRange.Bottom + 1}"
                    : selectedRange.ToString())));
        if (_editor == null && !_formulaBox.Focused)
        {
            _formulaBox.Text = Sheet.GetInput(_active);
        }
    }

    public void BeginEdit(string? text = null, bool fromFormulaBar = false)
    {
        if (_readOnly || _editor != null)
        {
            return;
        }

        _editCell = _active;
        _enterMode = text != null;
        _fromBar = fromFormulaBar;
        CellStyle style = Sheet.GetStyle(_active);
        TextBox textBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = FontFor(style),
            BackColor = (style.BackColor.IsEmpty ? CellBack : style.BackColor),
            ForeColor = (style.ForeColor.IsEmpty ? XControl.Theme.Text : style.ForeColor),
            Text = (text ?? Sheet.GetInput(_active))
        };
        TextBox textBox2 = textBox;
        _editor = textBox;
        TextBox ed = textBox2;
        ed.TextChanged += (object? _, EventArgs _) =>
        {
            if (!_syncing && !_formulaBox.Focused)
            {
                _formulaBox.Text = ed.Text;
            }

            PositionEditor();
            Invalidate();
        };
        ed.KeyDown += EditorKeyDown;
        HookAssist(ed);
        ed.LostFocus += (object? _, EventArgs _) =>
        {
            BeginInvoke(() =>
            {
                if (_editor == ed && !_formulaBox.Focused && !Focused && !_pointing)
                {
                    CommitEdit();
                }
            });
        };
        Controls.Add(ed);
        _formulaBox.Text = ed.Text;
        ScrollIntoView(_active);
        PositionEditor();
        if (fromFormulaBar)
        {
            ed.Visible = true;
        }
        else
        {
            ed.Focus();
            ed.SelectionStart = ed.Text.Length;
        }

        UpdateAssist();
        Invalidate();
    }

    private void PositionEditor()
    {
        if (_editor != null)
        {
            Rectangle rect = MergedBounds(_editCell);
            int width = TextRenderer.MeasureText(_editor.Text + "W", _editor.Font).Width;
            int width2 = Math.Max(rect.Width - Z(4L), Math.Min(width, CellArea.Right - rect.Left - Z(4L)));
            int preferredHeight = _editor.PreferredHeight;
            _editor.SetBounds(
                rect.Left + Z(2L),
                rect.Top + Math.Max(0, (rect.Height - preferredHeight) / 2),
                width2,
                Math.Min(preferredHeight, Math.Max(preferredHeight, rect.Height - 2)));
            _editor.Visible = CellArea.IntersectsWith(rect);
        }
    }

    public void CommitEdit()
    {
        if (_editor == null)
        {
            return;
        }

        string text = (_formulaBox.Focused ? _formulaBox.Text : _editor.Text);
        CellAddress cell = _editCell;
        RemoveEditor();
        CellEditingEventArgs args = new CellEditingEventArgs(Sheet, cell, AutoClose(text));
        CellEditing?.Invoke(this, args);
        if (args.Cancel)
        {
            UpdateFormulaBar();
            return;
        }

        if (args.Input == Sheet.GetInput(cell))
        {
            UpdateFormulaBar();
            return;
        }

        if (!PassesValidation(cell, args.Input))
        {
            UpdateFormulaBar();
            return;
        }

        Record("Typing", CellRange.Of(cell), () =>
        {
            Sheet.SetInput(cell, args.Input);
        });
        CellChanged?.Invoke(this, new CellEventArgs(Sheet, cell));
        UpdateFormulaBar();
    }

    private static string AutoClose(string text)
    {
        if (!text.StartsWith('='))
        {
            return text;
        }

        int num = 0;
        bool flag = false;
        foreach (char c in text)
        {
            if (c == '"')
            {
                flag = !flag;
            }
            else if (!flag)
            {
                num += c switch
                {
                    ')' => -1,
                    '(' => 1,
                    _ => 0,
                };
            }
        }

        return (num > 0) ? (text + new string(')', num)) : text;
    }

    public void CancelEdit()
    {
        if (_editor != null)
        {
            RemoveEditor();
            UpdateFormulaBar();
        }
    }

    private void RemoveEditor()
    {
        TextBox editor = _editor;
        _editor = null;
        _pointRef = null;
        HideAssist();
        if (editor != null)
        {
            Controls.Remove(editor);
            editor.Dispose();
        }

        if (!_formulaBox.Focused || true)
        {
            Focus();
        }

        Invalidate();
    }

    private void InsertReference(CellAddress from, CellAddress to)
    {
        TextBox editTarget = EditTarget;
        CellRange cellRange = new CellRange(from, to);
        string text = (cellRange.IsSingle ? from.ToString() : cellRange.ToString());
        (int, int, CellAddress)? pointRef = _pointRef;
        int num;
        int num2;
        if (pointRef.HasValue)
        {
            (int, int, CellAddress) valueOrDefault = pointRef.GetValueOrDefault();
            if (true)
            {
                (num, num2, _) = valueOrDefault;
                goto IL_0081;
            }
        }

        num = editTarget.SelectionStart;
        num2 = editTarget.SelectionLength;
        goto IL_0081;
    IL_0081:
        editTarget.Text = editTarget.Text.Substring(0, num) + text + editTarget.Text.Substring(num + num2);
        editTarget.SelectionStart = num + text.Length;
        _pointRef = (num, text.Length, from);
        if (editTarget == _formulaBox && _editor != null)
        {
            _syncing = true;
            _editor.Text = editTarget.Text;
            _syncing = false;
        }

        Invalidate();
    }

    private void EditorKeyDown(object? sender, KeyEventArgs e)
    {
        TextBox textBox = (TextBox)sender;
        if (AssistKeyDown(e))
        {
            return;
        }

        Keys keyCode = e.KeyCode;
        if (((uint)(keyCode - 16) > 1u && (uint)(keyCode - 37) > 3u) || 1 == 0)
        {
            _pointRef = null;
        }

        switch (e.KeyCode)
        {
            case Keys.Return:
                e.SuppressKeyPress = true;
                CommitEdit();
                MoveActive((!e.Shift) ? 1 : (-1), 0, extend: false, withinSelection: true);
                break;
            case Keys.Tab:
                e.SuppressKeyPress = true;
                CommitEdit();
                MoveActive(0, (!e.Shift) ? 1 : (-1), extend: false, withinSelection: true);
                break;
            case Keys.Escape:
                e.SuppressKeyPress = true;
                CancelEdit();
                break;
            case Keys.F2:
                e.SuppressKeyPress = true;
                _enterMode = !_enterMode;
                break;
            case Keys.Left:
            case Keys.Up:
            case Keys.Right:
            case Keys.Down:
                if (_enterMode && InPointMode)
                {
                    e.SuppressKeyPress = true;
                    CellAddress cellAddress = _pointRef?.Anchor ?? _editCell;
                    CellAddress cellAddress2 = Clamp(new CellAddress(
                        cellAddress.Row + ((e.KeyCode == Keys.Up) ? (-1) : ((e.KeyCode == Keys.Down) ? 1 : 0)),
                        cellAddress.Col + ((e.KeyCode == Keys.Left) ? (-1) : ((e.KeyCode == Keys.Right) ? 1 : 0))));
                    InsertReference(cellAddress2, cellAddress2);
                    ScrollIntoView(cellAddress2);
                }
                else if (_enterMode)
                {
                    e.SuppressKeyPress = true;
                    CommitEdit();
                    MoveActive(
                        (e.KeyCode == Keys.Up) ? (-1) : ((e.KeyCode == Keys.Down) ? 1 : 0),
                        (e.KeyCode == Keys.Left) ? (-1) : ((e.KeyCode == Keys.Right) ? 1 : 0),
                        extend: false);
                }

                break;
        }
    }

    private void FormulaBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (AssistKeyDown(e))
        {
            return;
        }

        Keys keyCode;
        if (_editor == null && !_readOnly)
        {
            keyCode = e.KeyCode;
            if (keyCode != Keys.Tab && keyCode != Keys.Return && keyCode != Keys.Escape)
            {
                BeginEdit(null, fromFormulaBar: true);
            }
        }

        keyCode = e.KeyCode;
        if (keyCode == Keys.Tab || keyCode == Keys.Return || keyCode == Keys.Escape)
        {
            EditorKeyDown(_formulaBox, e);
        }
    }

    private void NameBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Return)
        {
            e.SuppressKeyPress = true;
            string text = _nameBox.Text.Trim();
            if (!NameBoxGo(text))
            {
                (_tip ?? (_tip = new XToolTip())).ShowAt(
                    "\"" + text + "\" isn't a cell or range.",
                    this,
                    new Point(_nameBox.Left, _nameBox.Bottom + S(4)),
                    2000);
                UpdateFormulaBar();
            }

            Focus();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            UpdateFormulaBar();
            Focus();
        }
    }

    public void ClearUndo()
    {
        _undo.Clear();
        _redo.Clear();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Record(string label, CellRange range, Action change)
    {
        Worksheet sheet = Sheet;
        Dictionary<CellAddress, Cell> before = sheet.Snapshot(range);
        change();
        _undo.Add(new UndoStep(label, sheet, range, before, sheet.Snapshot(range), _active, _selEnd));
        _redo.Clear();
        if (_undo.Count > 200)
        {
            _undo.RemoveAt(0);
        }

        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RecordSheet(string label, Action change)
    {
        Worksheet sheet = Sheet;
        List<(Worksheet, Worksheet.SheetState)> item = (from s in _book.Sheets
                                                        where s != sheet
                                                        select (s: s, s.SaveState())).ToList();
        (Worksheet.SheetState, List<(Worksheet, Worksheet.SheetState)>) tuple = (sheet.SaveState(), item);
        change();
        (Worksheet.SheetState, List<(Worksheet, Worksheet.SheetState)>) tuple2 = (sheet.SaveState(), (from s in _book.Sheets
                                                                                                      where s != sheet
                                                                                                      select (s: s, s.SaveState())).ToList());
        _undo.Add(new UndoStep(label, sheet, null, tuple, tuple2, _active, _selEnd));
        _redo.Clear();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool Undo()
    {
        return Step(_undo, _redo, before: true);
    }

    public bool Redo()
    {
        return Step(_redo, _undo, before: false);
    }

    private bool Step(List<UndoStep> from, List<UndoStep> to, bool before)
    {
        if (from.Count == 0)
        {
            return false;
        }

        CancelEdit();
        UndoStep undoStep = from[from.Count - 1];
        from.RemoveAt(from.Count - 1);
        to.Add(undoStep);
        object obj = (before ? undoStep.Before : undoStep.After);
        CellRange? range = undoStep.Range;
        if (range.HasValue)
        {
            CellRange valueOrDefault = range.GetValueOrDefault();
            if (true)
            {
                undoStep.Sheet.Restore(valueOrDefault, (Dictionary<CellAddress, Cell>)obj);
                goto IL_012e;
            }
        }

        var (s, list) = ((Worksheet.SheetState, List<(Worksheet, Worksheet.SheetState)>))obj;
        _book.BeginUpdate();
        undoStep.Sheet.LoadState(s);
        foreach (var (worksheet, s2) in list)
        {
            worksheet.LoadState(s2);
        }

        _book.EndUpdate();
        _book.Recalculate();
        BookChanged(null, EventArgs.Empty);
        goto IL_012e;
    IL_012e:
        int num = _book.Sheets.ToList().IndexOf(undoStep.Sheet);
        if (num >= 0 && num != _sheetIndex)
        {
            _sheetIndex = num;
            OnSheetChanged();
        }

        SetSelection(undoStep.Active, undoStep.SelEnd);
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void FormatSelection(Func<CellStyle, CellStyle> change, string label = "Format")
    {
        if (!_readOnly)
        {
            CommitEdit();
            CellRange sel = SelectedRange;
            if (sel.Count > 5000000)
            {
                sel = new CellRange(
                    sel.Top,
                    sel.Left,
                    Math.Min(sel.Bottom, Sheet.UsedRange.Bottom),
                    Math.Min(sel.Right, Sheet.UsedRange.Right));
            }

            Record(label, sel, () =>
            {
                Sheet.SetStyle(sel, change);
            });
        }
    }

    public void ToggleBold()
    {
        bool on = !Sheet.GetStyle(_active).Bold;
        FormatSelection((CellStyle s) => s with
        {
            Bold = on
        }, "Bold");
    }

    public void ToggleItalic()
    {
        bool on = !Sheet.GetStyle(_active).Italic;
        FormatSelection((CellStyle s) => s with
        {
            Italic = on
        }, "Italic");
    }

    public void ToggleUnderline()
    {
        bool on = !Sheet.GetStyle(_active).Underline;
        FormatSelection((CellStyle s) => s with
        {
            Underline = on
        }, "Underline");
    }

    public void ToggleWrap()
    {
        bool on = !Sheet.GetStyle(_active).Wrap;
        FormatSelection((CellStyle s) => s with
        {
            Wrap = on
        }, "Wrap text");
    }

    public void ToggleBorder()
    {
        bool on = !Sheet.GetStyle(_active).Border;
        FormatSelection((CellStyle s) => s with
        {
            Border = on
        }, "Borders");
    }

    public void SetAlignment(CellHAlign a)
    {
        FormatSelection((CellStyle s) => s with
        {
            HAlign = a
        }, "Align");
    }

    public void SetNumberFormat(string format)
    {
        FormatSelection((CellStyle s) => s with
        {
            NumberFormat = format
        }, "Number format");
    }

    public void SetFillColor(Color c)
    {
        FormatSelection((CellStyle s) => s with
        {
            BackColor = c
        }, "Fill color");
    }

    public void SetTextColor(Color c)
    {
        FormatSelection((CellStyle s) => s with
        {
            ForeColor = c
        }, "Text color");
    }

    public void ClearFormats()
    {
        FormatSelection((CellStyle _) => CellStyle.Default, "Clear formats");
    }

    public void ChangeDecimals(int delta)
    {
        string text = Sheet.GetStyle(_active).NumberFormat;
        if (text == "General")
        {
            text = ((Sheet.GetValue(_active) is double num && num != Math.Floor(num)) ? "0.00" : "0");
        }

        int num2 = text.IndexOf('.');
        SetNumberFormat(NewFmt(text));
        string NewFmt(string f)
        {
            int num3 = f.IndexOf('.');
            int i;
            for (i = ((num3 < 0) ? (f.LastIndexOf('0') + 1) : (num3 + 1)); i < f.Length && f[i] == '0'; i++)
            {
            }

            int length = ((num3 < 0) ? i : num3);
            int num4 = ((num3 >= 0) ? (i - num3 - 1) : 0);
            int num5 = Math.Clamp(num4 + delta, 0, 10);
            string text2 = ((num5 == 0) ? "" : ("." + new string('0', num5)));
            return f.Substring(0, length) + text2 + f.Substring(i);
        }
    }

    public void ClearContents()
    {
        if (!_readOnly)
        {
            CellRange sel = SelectedRange;
            Record("Clear", sel, () =>
            {
                Sheet.Clear(sel);
            });
            CellChanged?.Invoke(this, new CellEventArgs(Sheet, _active));
        }
    }

    public void AutoSum()
    {
        if (_readOnly)
        {
            return;
        }

        CommitEdit();
        CellRange sel = SelectedRange;
        if (!sel.IsSingle)
        {
            int row = sel.Bottom + 1;
            CellRange range = new CellRange(row, sel.Left, row, sel.Right);
            Record("AutoSum", range, () =>
            {
                for (int i = sel.Left; i <= sel.Right; i++)
                {
                    Sheet.SetFormula(new CellAddress(row, i), $"SUM({new CellRange(sel.Top, i, sel.Bottom, i)})");
                }
            });
            SetSelection(new CellAddress(row, sel.Left), new CellAddress(row, sel.Right));
            return;
        }

        CellAddress a = _active;
        int num = a.Row - 1;
        while (num >= 0 && Sheet.GetValue(new CellAddress(num, a.Col)) is double)
        {
            num--;
        }

        string formula;
        if (num < a.Row - 1)
        {
            formula = $"SUM({new CellRange(num + 1, a.Col, a.Row - 1, a.Col)})";
        }
        else
        {
            int num2 = a.Col - 1;
            while (num2 >= 0 && Sheet.GetValue(new CellAddress(a.Row, num2)) is double)
            {
                num2--;
            }

            formula = ((num2 < a.Col - 1) ? $"SUM({new CellRange(a.Row, num2 + 1, a.Row, a.Col - 1)})" : "SUM()");
        }

        if (formula == "SUM()")
        {
            BeginEdit("=SUM(");
            return;
        }

        Record("AutoSum", CellRange.Of(a), () =>
        {
            Sheet.SetFormula(a, formula);
        });
        CellChanged?.Invoke(this, new CellEventArgs(Sheet, a));
        UpdateFormulaBar();
    }

    public void InsertRows()
    {
        CellRange s = SelectedRange;
        RecordSheet("Insert rows", () =>
        {
            Sheet.InsertRows(s.Top, s.Rows);
        });
    }

    public void DeleteRows()
    {
        CellRange s = SelectedRange;
        RecordSheet("Delete rows", () =>
        {
            Sheet.DeleteRows(s.Top, s.Rows);
        });
    }

    public void InsertColumns()
    {
        CellRange s = SelectedRange;
        RecordSheet("Insert columns", () =>
        {
            Sheet.InsertColumns(s.Left, s.Cols);
        });
    }

    public void DeleteColumns()
    {
        CellRange s = SelectedRange;
        RecordSheet("Delete columns", () =>
        {
            Sheet.DeleteColumns(s.Left, s.Cols);
        });
    }

    public void SortSelection(bool ascending)
    {
        if (!_readOnly)
        {
            CellRange cellRange = SelectedRange;
            if (cellRange.IsSingle)
            {
                cellRange = CurrentRegion(_active);
            }

            if (cellRange.Bottom >= 1048575)
            {
                cellRange = cellRange with
                {
                    Bottom = Sheet.UsedRange.Bottom
                };
            }

            bool header = cellRange.Rows > 1
                && Sheet.GetValue(cellRange.TopLeft) is string
                && Sheet.GetValue(new CellAddress(cellRange.Top + 1, _active.Col)) is double;
            CellRange range = cellRange;
            RecordSheet(ascending ? "Sort A to Z" : "Sort Z to A", () =>
            {
                Sheet.Sort(range, _active.Col, ascending, header);
            });
        }
    }

    public CellRange CurrentRegion(CellAddress a)
    {
        CellRange cellRange = CellRange.Of(a);
        bool flag = true;
        while (flag)
        {
            flag = false;
            for (int i = cellRange.Left - 1; i <= cellRange.Right + 1; i++)
            {
                if (Filled(cellRange.Top - 1, i))
                {
                    cellRange = cellRange with
                    {
                        Top = cellRange.Top - 1
                    };
                    flag = true;
                    break;
                }
            }

            for (int j = cellRange.Left - 1; j <= cellRange.Right + 1; j++)
            {
                if (Filled(cellRange.Bottom + 1, j))
                {
                    cellRange = cellRange with
                    {
                        Bottom = cellRange.Bottom + 1
                    };
                    flag = true;
                    break;
                }
            }

            for (int k = cellRange.Top - 1; k <= cellRange.Bottom + 1; k++)
            {
                if (Filled(k, cellRange.Left - 1))
                {
                    cellRange = cellRange with
                    {
                        Left = cellRange.Left - 1
                    };
                    flag = true;
                    break;
                }
            }

            for (int l = cellRange.Top - 1; l <= cellRange.Bottom + 1; l++)
            {
                if (Filled(l, cellRange.Right + 1))
                {
                    cellRange = cellRange with
                    {
                        Right = cellRange.Right + 1
                    };
                    flag = true;
                    break;
                }
            }

            if (cellRange.Count > 1000000)
            {
                break;
            }
        }

        return cellRange;
        bool Filled(int row, int col)
        {
            return row >= 0 && col >= 0 && Sheet.GetValue(new CellAddress(row, col)) != null;
        }
    }

    public void FreezePanes()
    {
        if (Sheet.FrozenRows > 0 || Sheet.FrozenColumns > 0)
        {
            RecordSheet("Unfreeze panes", () =>
            {
                Sheet.FrozenRows = 0;
                Sheet.FrozenColumns = 0;
            });
            _topRow = 0;
            _leftCol = 0;
        }
        else
        {
            int r = _active.Row;
            int c = _active.Col;
            RecordSheet("Freeze panes", () =>
            {
                Sheet.FrozenRows = r;
                Sheet.FrozenColumns = c;
            });
            _topRow = Math.Max(_topRow, r);
            _leftCol = Math.Max(_leftCol, c);
        }

        UpdateScrollBars();
        Invalidate();
    }

    public void AutoFitColumns(int first, int last)
    {
        using Graphics dc = CreateGraphics();
        Dictionary<int, int> widths = new Dictionary<int, int>();
        foreach (var (cellAddress2, cell2) in Sheet.Cells)
        {
            if (cellAddress2.Col >= first && cellAddress2.Col <= last && cell2.Value != null && !cell2.Style.Wrap)
            {
                int width = TextRenderer.MeasureText(
                    dc,
                    NumberFormatter.Format(cell2.Value, cell2.Style.NumberFormat),
                    FontFor(cell2.Style),
                    Size.Empty,
                    TextFormatFlags.NoPadding).Width;
                widths[cellAddress2.Col] = Math.Max(widths.GetValueOrDefault(cellAddress2.Col), width);
            }
        }

        float k = 96f / (float)DeviceDpi / _zoom;
        RecordSheet("AutoFit", () =>
        {
            for (int i = first; i <= last; i++)
            {
                Sheet.SetColumnWidth(
                    i,
                    widths.TryGetValue(i, out var value)
                        ? Math.Max(30, (int)Math.Ceiling((float)value * k) + 12)
                        : Sheet.DefaultColumnWidth);
            }
        });
    }

    public Worksheet AddSheet()
    {
        Worksheet result = _book.AddSheet();
        ActiveSheetIndex = _book.Sheets.Count - 1;
        return result;
    }

    public void Copy()
    {
        CopyCore(cut: false);
    }

    public void Cut()
    {
        if (!_readOnly)
        {
            CopyCore(cut: true);
        }
    }

    private void CopyCore(bool cut)
    {
        CommitEdit();
        CellRange cellRange = SelectedRange;
        if (cellRange.Bottom >= 1048575 || cellRange.Right >= 16383)
        {
            CellRange usedRange = Sheet.UsedRange;
            cellRange = new CellRange(
                cellRange.Top,
                cellRange.Left,
                Math.Min(cellRange.Bottom, usedRange.Bottom),
                Math.Min(cellRange.Right, usedRange.Right));
        }

        string text = ToTsv(cellRange);
        _clip = new ClipData(Sheet, cellRange, Sheet.Snapshot(cellRange), cut, text);
        try
        {
            Clipboard.SetText((text.Length > 0) ? text : " ");
        }
        catch (ExternalException)
        {
        }

        Invalidate();
    }

    public string ToTsv(CellRange r)
    {
        StringBuilder stringBuilder = new StringBuilder();
        for (int i = r.Top; i <= r.Bottom; i++)
        {
            for (int j = r.Left; j <= r.Right; j++)
            {
                if (j > r.Left)
                {
                    stringBuilder.Append('\t');
                }

                string text = Sheet.GetText(new CellAddress(i, j));
                stringBuilder.Append((text.Contains('\t') || text.Contains('\n') || text.Contains('"'))
                    ? ("\"" + text.Replace("\"", "\"\"") + "\"")
                    : text);
            }

            stringBuilder.Append("\r\n");
        }

        return stringBuilder.ToString();
    }

    public void Paste()
    {
        if (_readOnly)
        {
            return;
        }

        CommitEdit();
        string text = null;
        try
        {
            text = Clipboard.GetText();
        }
        catch (ExternalException)
        {
        }

        CellRange sel = SelectedRange;
        ClipData clip;
        int rows;
        int cols;
        int tileR;
        int tileC;
        CellRange target;
        if (_clip != null && (text == null || text == _clip.Text || (text == " " && _clip.Text.Length == 0)))
        {
            clip = _clip;
            rows = clip.Range.Rows;
            cols = clip.Range.Cols;
            tileR = Math.Max(1, (sel.Rows % rows != 0) ? 1 : (sel.Rows / rows));
            tileC = Math.Max(1, (sel.Cols % cols != 0) ? 1 : (sel.Cols / cols));
            target = new CellRange(sel.Top, sel.Left, sel.Top + rows * tileR - 1, sel.Left + cols * tileC - 1);
            if (clip.Cut)
            {
                RecordSheet("Paste", Apply);
                _clip = null;
            }
            else
            {
                Record("Paste", target, Apply);
            }

            SetSelection(target.TopLeft, new CellAddress(target.Bottom, target.Right));
        }
        else if (!string.IsNullOrEmpty(text))
        {
            List<List<string>> rows2 = ParseTsv(text);
            int h = rows2.Count;
            int num = rows2.Max((List<string> r) => r.Count);
            CellRange range = new CellRange(sel.Top, sel.Left, sel.Top + h - 1, sel.Left + num - 1);
            Record("Paste", range, () =>
            {
                _book.BeginUpdate();
                for (int i = 0; i < h; i++)
                {
                    for (int j = 0; j < rows2[i].Count; j++)
                    {
                        Sheet.SetInput(new CellAddress(sel.Top + i, sel.Left + j), rows2[i][j]);
                    }
                }

                _book.EndUpdate();
            });
            SetSelection(range.TopLeft, new CellAddress(range.Bottom, range.Right));
        }

        CellChanged?.Invoke(this, new CellEventArgs(Sheet, _active));
        void Apply()
        {
            _book.BeginUpdate();
            if (clip.Cut && clip.Sheet == Sheet)
            {
                clip.Sheet.Clear(clip.Range, formats: true);
            }
            else if (clip.Cut)
            {
                clip.Sheet.Clear(clip.Range, formats: true);
            }

            Sheet.Clear(target, formats: true);
            for (int i = 0; i < tileR; i++)
            {
                for (int j = 0; j < tileC; j++)
                {
                    foreach (KeyValuePair<CellAddress, Cell> cell3 in clip.Cells)
                    {
                        var (cellAddress2, cell2) = cell3;
                        int num2 = sel.Top + i * rows - clip.Range.Top;
                        int num3 = sel.Left + j * cols - clip.Range.Left;
                        CellAddress a = new CellAddress(cellAddress2.Row + num2, cellAddress2.Col + num3);
                        if (a.Row < 1048576 && a.Col < 16384)
                        {
                            if (cell2.Formula != null)
                            {
                                Sheet.SetFormula(a, clip.Cut ? cell2.Formula : FormulaParser.Offset(cell2.Formula, num2, num3));
                            }
                            else
                            {
                                Sheet.SetValue(a, cell2.Value);
                            }

                            Sheet.SetStyle(CellRange.Of(a), (CellStyle _) => cell2.Style);
                        }
                    }
                }
            }

            _book.EndUpdate();
        }
    }

    internal static List<List<string>> ParseTsv(string text, char sep = '\t')
    {
        List<List<string>> list = new List<List<string>>();
        List<string> list2 = new List<string>();
        StringBuilder stringBuilder = new StringBuilder();
        bool flag = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (flag)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        stringBuilder.Append('"');
                        i++;
                    }
                    else
                    {
                        flag = false;
                    }
                }
                else
                {
                    stringBuilder.Append(c);
                }
            }
            else if (c == '"' && stringBuilder.Length == 0)
            {
                flag = true;
            }
            else if (c == sep)
            {
                list2.Add(stringBuilder.ToString());
                stringBuilder.Clear();
            }
            else if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                list2.Add(stringBuilder.ToString());
                stringBuilder.Clear();
                list.Add(list2);
                list2 = new List<string>();
            }
            else
            {
                stringBuilder.Append(c);
            }
        }

        if (stringBuilder.Length > 0 || list2.Count > 0)
        {
            list2.Add(stringBuilder.ToString());
            list.Add(list2);
        }

        if (list.Count == 0)
        {
            int num = 1;
            List<string> list3 = new List<string>(num);
            CollectionsMarshal.SetCount(list3, num);
            CollectionsMarshal.AsSpan(list3)[0] = "";
            list.Add(list3);
        }

        return list;
    }

    public void Fill(CellRange source, CellRange target)
    {
        if (_readOnly || source == target)
        {
            return;
        }

        bool vertical = target.Cols == source.Cols && target.Left == source.Left;
        Record("Fill", target, () =>
        {
            _book.BeginUpdate();
            int num = (vertical ? source.Cols : source.Rows);
            int num2 = (vertical ? source.Rows : source.Cols);
            bool flag = (vertical ? (target.Bottom > source.Bottom) : (target.Right > source.Right));
            int num3 = (vertical ? target.Rows : target.Cols) - num2;
            int l;
            for (l = 0; l < num; l++)
            {
                List<CellAddress> list = (from i in Enumerable.Range(0, num2)
                                          select vertical
                                              ? new CellAddress(source.Top + i, source.Left + l)
                                              : new CellAddress(source.Top + l, source.Left + i)).ToList();
                List<Cell> list2 = list.Select(Sheet.GetCell).ToList();
                List<double?> list3 = list2
                    .Select((Cell c) => (c == null || c.Formula == null) ? (c?.Value as double?) : ((double?)null))
                    .ToList();
                bool flag2 = (num2 >= 2 && list3.All((double? n) => n.HasValue))
                    || (num2 == 1 && list3[0].HasValue && Worksheet.IsDateFormat(list2[0].Style.NumberFormat));
                double num4;
                if (!((num2 >= 2) & flag2))
                {
                    num4 = 1.0;
                }
                else
                {
                    num4 = (list3[list3.Count - 1].Value - list3[0].Value) / (double)(num2 - 1);
                }

                double num5 = num4;
                if (!flag)
                {
                    num5 = 0.0 - num5;
                }

                for (int num6 = 1; num6 <= num3; num6++)
                {
                    CellAddress a = (vertical
                        ? new CellAddress(flag ? (source.Top + num2 - 1 + num6) : (source.Top - num6), source.Left + l)
                        : new CellAddress(source.Top + l, flag ? (source.Left + num2 - 1 + num6) : (source.Left - num6)));
                    int index = (flag ? ((num6 - 1) % num2) : (num2 - 1 - (num6 - 1) % num2));
                    Cell from = list2[index];
                    CellAddress cellAddress = list[index];
                    if (from == null)
                    {
                        Sheet.Clear(CellRange.Of(a), formats: true);
                        continue;
                    }

                    if (flag2 && from.Formula == null)
                    {
                        double value;
                        if (!flag)
                        {
                            value = list3[0].Value;
                        }
                        else
                        {
                            value = list3[list3.Count - 1].Value;
                        }

                        double num7 = value;
                        Sheet.SetValue(a, num7 + num5 * (double)num6);
                    }
                    else if (from.Formula != null)
                    {
                        Sheet.SetFormula(a, FormulaParser.Offset(from.Formula, a.Row - cellAddress.Row, a.Col - cellAddress.Col));
                    }
                    else
                    {
                        if (from.Value is string s && num2 == 1)
                        {
                            (string, long, int)? tuple = TrailingNumber(s);
                            if (tuple.HasValue)
                            {
                                (string, long, int) valueOrDefault = tuple.GetValueOrDefault();
                                var (text, _, _) = valueOrDefault;
                                if (text != null)
                                {
                                    long item = valueOrDefault.Item2;
                                    int item2 = valueOrDefault.Item3;
                                    if (true)
                                    {
                                        Sheet.SetValue(
                                            a,
                                            text + (item + (flag ? num6 : (-num6))).ToString(
                                                new string('0', item2),
                                                CultureInfo.InvariantCulture));
                                        goto IL_0482;
                                    }
                                }
                            }
                        }

                        Sheet.SetValue(a, from.Value);
                    }

                    goto IL_0482;
                IL_0482:
                    Sheet.SetStyle(CellRange.Of(a), (CellStyle _) => from.Style);
                }
            }

            _book.EndUpdate();
        });
        SetSelection(target.TopLeft, new CellAddress(target.Bottom, target.Right));
        CellChanged?.Invoke(this, new CellEventArgs(Sheet, _active));
    }

    private static (string, long, int)? TrailingNumber(string s)
    {
        int num = s.Length;
        while (num > 0 && char.IsDigit(s[num - 1]))
        {
            num--;
        }

        if (num == s.Length || s.Length - num > 15)
        {
            return null;
        }

        return (s.Substring(0, num), long.Parse(s.Substring(num), CultureInfo.InvariantCulture), s.Length - num);
    }

    private (string Kind, int Index) HitHeader(Point p)
    {
        Rectangle cellArea = CellArea;
        if (!_showHeaders)
        {
            return (Kind: "", Index: -1);
        }

        int num = Z(4L);
        if (p.Y >= FormulaH && p.Y < cellArea.Top && p.X >= cellArea.Left)
        {
            foreach (int item in VisibleCols())
            {
                int num2 = ColX(item) + ColW(item);
                if (Math.Abs(p.X - num2) <= num)
                {
                    return (Kind: "colEdge", Index: item);
                }
            }

            return (Kind: "col", Index: ColAt(p.X));
        }

        if (p.X < cellArea.Left && p.Y >= cellArea.Top && p.Y < cellArea.Bottom)
        {
            foreach (int item2 in VisibleRows())
            {
                int num3 = RowY(item2) + RowH(item2);
                if (Math.Abs(p.Y - num3) <= num)
                {
                    return (Kind: "rowEdge", Index: item2);
                }
            }

            return (Kind: "row", Index: RowAt(p.Y));
        }

        if (p.X < cellArea.Left && p.Y >= FormulaH && p.Y < cellArea.Top)
        {
            return (Kind: "corner", Index: 0);
        }

        return (Kind: "", Index: -1);
    }

    private bool OnFillHandle(Point p)
    {
        if (_readOnly || _editor != null)
        {
            return false;
        }

        Rectangle rectangle = RangeBounds(SelectedRange);
        return Math.Abs(p.X - rectangle.Right) <= Z(5L) && Math.Abs(p.Y - rectangle.Bottom) <= Z(5L);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && InPointMode && CellArea.Contains(e.Location))
        {
            CellAddress cellAddress = new CellAddress(RowAt(e.Y), ColAt(e.X));
            _pointing = true;
            InsertReference(cellAddress, cellAddress);
            _drag = Drag.Point;
            EditTarget?.Focus();
            return;
        }

        if (_editor != null && !_formulaBox.Focused)
        {
            CommitEdit();
        }

        if (!_formulaBox.Focused)
        {
            Focus();
        }

        if (FeatureMouseDown(e))
        {
            return;
        }

        foreach (var (num, r) in _tabRects)
        {
            if (r.Contains(e.Location))
            {
                ActiveSheetIndex = num;
                if (e.Button == MouseButtons.Left && e.Clicks >= 2 && !_readOnly)
                {
                    RenameSheetInline(num, r);
                }

                if (e.Button == MouseButtons.Right)
                {
                    ShowSheetMenu(num, e.Location);
                }

                return;
            }
        }

        if (_addTab.Contains(e.Location) && e.Button == MouseButtons.Left && !_readOnly)
        {
            AddSheet();
            return;
        }

        (string, int) tuple2 = HitHeader(e.Location);
        if (e.Button == MouseButtons.Left)
        {
            switch (tuple2.Item1)
            {
                case "colEdge":
                    if (e.Clicks >= 2)
                    {
                        AutoFitColumns(tuple2.Item2, tuple2.Item2);
                        return;
                    }

                    _drag = Drag.ColResize;
                    _resizeIndex = tuple2.Item2;
                    _resizeStart = Sheet.GetColumnWidth(tuple2.Item2);
                    _resizeFrom = e.X;
                    return;
                case "rowEdge":
                    _drag = Drag.RowResize;
                    _resizeIndex = tuple2.Item2;
                    _resizeStart = Sheet.GetRowHeight(tuple2.Item2);
                    _resizeFrom = e.Y;
                    return;
                case "col":
                    if (Control.ModifierKeys.HasFlag(Keys.Shift))
                    {
                        SetSelection(new CellAddress(0, _active.Col), new CellAddress(1048575, tuple2.Item2), scroll: false);
                    }
                    else
                    {
                        SetSelection(new CellAddress(0, tuple2.Item2), new CellAddress(1048575, tuple2.Item2), scroll: false);
                    }

                    _drag = Drag.ColSelect;
                    return;
                case "row":
                    if (Control.ModifierKeys.HasFlag(Keys.Shift))
                    {
                        SetSelection(new CellAddress(_active.Row, 0), new CellAddress(tuple2.Item2, 16383), scroll: false);
                    }
                    else
                    {
                        SetSelection(new CellAddress(tuple2.Item2, 0), new CellAddress(tuple2.Item2, 16383), scroll: false);
                    }

                    _drag = Drag.RowSelect;
                    return;
                case "corner":
                    SetSelection(new CellAddress(0, 0), new CellAddress(1048575, 16383), scroll: false);
                    return;
            }

            if (OnFillHandle(e.Location))
            {
                _drag = Drag.Fill;
                _fillTarget = SelectedRange;
                return;
            }
        }

        if (!CellArea.Contains(e.Location))
        {
            return;
        }

        CellAddress cellAddress2 = new CellAddress(RowAt(e.Y), ColAt(e.X));
        if (e.Button == MouseButtons.Right)
        {
            if (!SelectedRange.Contains(cellAddress2))
            {
                SetSelection(cellAddress2, cellAddress2, scroll: false);
            }
        }
        else
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (e.Clicks >= 2)
            {
                SetSelection(cellAddress2, cellAddress2, scroll: false);
                BeginEdit();
                return;
            }

            if (Control.ModifierKeys.HasFlag(Keys.Shift))
            {
                SetSelection(_active, cellAddress2, scroll: false);
            }
            else
            {
                SetSelection(cellAddress2, cellAddress2, scroll: false);
            }

            _drag = Drag.Select;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag != Drag.None && e.Button == MouseButtons.Left)
        {
            AutoScrollAt(e.Location);
            CellAddress cellAddress = Clamp(new CellAddress(
                RowAt(Math.Clamp(e.Y, CellArea.Top, CellArea.Bottom - 1)),
                ColAt(Math.Clamp(e.X, CellArea.Left, CellArea.Right - 1))));
            float num = 96f / (float)DeviceDpi / _zoom;
            switch (_drag)
            {
                case Drag.Select:
                    if (cellAddress != _selEnd)
                    {
                        SetSelection(_active, cellAddress, scroll: false);
                    }

                    break;
                case Drag.ColSelect:
                    SetSelection(new CellAddress(0, _active.Col), new CellAddress(1048575, cellAddress.Col), scroll: false);
                    break;
                case Drag.RowSelect:
                    SetSelection(new CellAddress(_active.Row, 0), new CellAddress(cellAddress.Row, 16383), scroll: false);
                    break;
                case Drag.ColResize:
                    Sheet.SetColumnWidth(_resizeIndex, Math.Max(0, _resizeStart + (int)Math.Round((float)(e.X - _resizeFrom) * num)));
                    UpdateScrollBars();
                    break;
                case Drag.RowResize:
                    Sheet.SetRowHeight(_resizeIndex, Math.Max(0, _resizeStart + (int)Math.Round((float)(e.Y - _resizeFrom) * num)));
                    break;
                case Drag.Point:
                    {
                        (int, int, CellAddress)? pointRef = _pointRef;
                        if (pointRef.HasValue)
                        {
                            InsertReference(pointRef.GetValueOrDefault().Item3, cellAddress);
                        }

                        break;
                    }

                case Drag.Fill:
                    {
                        CellRange selectedRange = SelectedRange;
                        int num2 = cellAddress.Row - selectedRange.Bottom;
                        int num3 = selectedRange.Top - cellAddress.Row;
                        int num4 = cellAddress.Col - selectedRange.Right;
                        int num5 = selectedRange.Left - cellAddress.Col;
                        int num6 = new int[4] { num2, num3, num4, num5 }.Max();
                        ref CellRange? fillTarget = ref _fillTarget;
                        CellRange value;
                        if (num6 <= 0)
                        {
                            value = selectedRange;
                        }
                        else if (num6 == num2)
                        {
                            value = selectedRange with
                            {
                                Bottom = cellAddress.Row
                            };
                        }
                        else if (num6 == num3)
                        {
                            value = selectedRange with
                            {
                                Top = cellAddress.Row
                            };
                        }
                        else
                        {
                            value = ((num6 == num4) ? selectedRange with
                            {
                                Right = cellAddress.Col
                            } : selectedRange with
                            {
                                Left = cellAddress.Col
                            });
                        }

                        fillTarget = value;
                        Invalidate();
                        break;
                    }
            }

            return;
        }

        (string, int) tuple = HitHeader(e.Location);
        object obj = null;
        foreach (var (num7, rectangle) in _tabRects)
        {
            if (rectangle.Contains(e.Location))
            {
                obj = num7;
            }
        }

        if (obj == null && _addTab.Contains(e.Location))
        {
            obj = -1;
        }

        if (!object.Equals(obj, _hotTab))
        {
            _hotTab = obj;
            Invalidate();
        }

        UpdateHoverNote(e.Location);
        var (text, _) = tuple;
        if (1 == 0)
        {
        }

        Cursor cursor;
        switch (text)
        {
            case "colEdge":
                cursor = Cursors.SizeWE;
                break;
            case "rowEdge":
                cursor = Cursors.SizeNS;
                break;
            case "col":
            case "row":
                cursor = Cursors.Hand;
                break;
            default:
                if (OnFillHandle(e.Location))
                {
                    cursor = Cursors.Cross;
                }
                else
                {
                    cursor = (CellArea.Contains(e.Location) ? Cursors.Cross : Cursors.Default);
                }

                break;
        }

        if (1 == 0)
        {
        }

        Cursor = cursor;
        if (CellArea.Contains(e.Location) && !OnFillHandle(e.Location))
        {
            Cursor = (InPointMode ? Cursors.Hand : Cursors.Default);
        }
    }

    private void AutoScrollAt(Point p)
    {
        Rectangle cellArea = CellArea;
        bool flag = false;
        if (p.Y > cellArea.Bottom && _topRow < 1048575)
        {
            _topRow++;
            flag = true;
        }
        else if (p.Y < cellArea.Top + FrozenH() && _topRow > Sheet.FrozenRows && _drag != Drag.ColSelect)
        {
            _topRow--;
            flag = true;
        }

        if (p.X > cellArea.Right && _leftCol < 16383)
        {
            _leftCol++;
            flag = true;
        }
        else if (p.X < cellArea.Left + FrozenW() && _leftCol > Sheet.FrozenColumns && _drag != Drag.RowSelect)
        {
            _leftCol--;
            flag = true;
        }

        if (flag)
        {
            UpdateScrollBars();
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Drag drag = _drag;
        _drag = Drag.None;
        _pointing = false;
        if (drag == Drag.ColResize || drag == Drag.RowResize)
        {
            int idx = _resizeIndex;
            int resizeStart = _resizeStart;
            bool col = drag == Drag.ColResize;
            int now = (col ? Sheet.GetColumnWidth(idx) : Sheet.GetRowHeight(idx));
            if (col)
            {
                Sheet.SetColumnWidth(idx, resizeStart);
            }
            else
            {
                Sheet.SetRowHeight(idx, resizeStart);
            }

            RecordSheet(col ? "Column width" : "Row height", () =>
            {
                if (col)
                {
                    Sheet.SetColumnWidth(idx, now);
                }
                else
                {
                    Sheet.SetRowHeight(idx, now);
                }
            });
        }

        if (drag == Drag.Fill)
        {
            CellRange? fillTarget = _fillTarget;
            if (fillTarget.HasValue)
            {
                CellRange valueOrDefault = fillTarget.GetValueOrDefault();
                if (true)
                {
                    _fillTarget = null;
                    if (valueOrDefault != SelectedRange)
                    {
                        Fill(SelectedRange, valueOrDefault);
                    }

                    Invalidate();
                }
            }
        }

        if (drag == Drag.Point)
        {
            EditTarget?.Focus();
        }

        if (e.Button == MouseButtons.Right && CellArea.Contains(e.Location))
        {
            ShowCellMenu(e.Location);
        }

        if (e.Button == MouseButtons.Right)
        {
            string item = HitHeader(e.Location).Kind;
            if (item == "col" || item == "row")
            {
                ShowCellMenu(e.Location);
            }
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (Control.ModifierKeys.HasFlag(Keys.Control))
        {
            Zoom = (float)Math.Round(_zoom + (float)Math.Sign(e.Delta) * 0.1f, 1);
            return;
        }

        int num = Math.Max(1, SystemInformation.MouseWheelScrollLines) * -Math.Sign(e.Delta);
        if (Control.ModifierKeys.HasFlag(Keys.Shift))
        {
            _leftCol = Math.Clamp(_leftCol + num, Sheet.FrozenColumns, 16383);
        }
        else
        {
            _topRow = Math.Clamp(_topRow + num, Sheet.FrozenRows, 1048575);
        }

        PositionEditor();
        UpdateScrollBars();
        Invalidate();
    }

    private void RenameSheetInline(int index, Rectangle r)
    {
        Worksheet sheet = _book.Sheets[index];
        TextBox tb = new TextBox
        {
            Text = sheet.Name,
            Font = Font,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = XControl.Theme.InputBack,
            ForeColor = XControl.Theme.Text
        };
        Controls.Add(tb);
        tb.SetBounds(r.Left, r.Top + (r.Height - tb.PreferredHeight) / 2, Math.Max(r.Width, S(110)), tb.PreferredHeight);
        tb.BringToFront();
        tb.Focus();
        tb.SelectAll();
        tb.KeyDown += (object? _, KeyEventArgs k) =>
        {
            if (k.KeyCode == Keys.Return)
            {
                k.SuppressKeyPress = true;
                Done(ok: true);
            }
            else if (k.KeyCode == Keys.Escape)
            {
                k.SuppressKeyPress = true;
                Done(ok: false);
            }
        };
        tb.LostFocus += (object? _, EventArgs _) =>
        {
            BeginInvoke(() =>
            {
                Done(ok: true);
            });
        };
        void Done(bool ok)
        {
            if (!tb.IsDisposed)
            {
                string name = tb.Text.Trim();
                Controls.Remove(tb);
                tb.Dispose();
                if (ok && name.Length > 0 && name != sheet.Name)
                {
                    try
                    {
                        RecordSheet("Rename sheet", () =>
                        {
                            sheet.Name = name;
                        });
                    }
                    catch (ArgumentException ex)
                    {
                        (_tip ?? (_tip = new XToolTip())).ShowAt(ex.Message, this, new Point(r.Left, r.Top - S(30)), 2500);
                    }
                }

                Focus();
                Invalidate();
            }
        }
    }

    protected override bool IsInputKey(Keys keyData)
    {
        bool flag;
        switch (keyData & Keys.KeyCode)
        {
            case Keys.Tab:
            case Keys.Return:
            case Keys.Escape:
            case Keys.Prior:
            case Keys.Next:
            case Keys.End:
            case Keys.Home:
            case Keys.Left:
            case Keys.Up:
            case Keys.Right:
            case Keys.Down:
            case Keys.Delete:
                flag = true;
                break;
            default:
                flag = false;
                break;
        }

        return flag || base.IsInputKey(keyData);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Oemplus | Keys.Alt) && _editor == null && Focused)
        {
            AutoSum();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_editor != null)
        {
            return;
        }

        bool handled;
        if (FeatureKeyDown(e))
        {
            handled = (e.SuppressKeyPress = true);
            e.Handled = handled;
            return;
        }

        bool shift = e.Shift;
        if (e.Control)
        {
            switch (e.KeyCode)
            {
                case Keys.C:
                    Copy();
                    break;
                case Keys.X:
                    Cut();
                    break;
                case Keys.V:
                    Paste();
                    break;
                case Keys.Z:
                    if (shift)
                    {
                        Redo();
                    }
                    else
                    {
                        Undo();
                    }

                    break;
                case Keys.Y:
                    Redo();
                    break;
                case Keys.B:
                    ToggleBold();
                    break;
                case Keys.I:
                    ToggleItalic();
                    break;
                case Keys.U:
                    ToggleUnderline();
                    break;
                case Keys.A:
                    {
                        CellRange cellRange = CurrentRegion(_active);
                        if (cellRange == SelectedRange || cellRange.IsSingle)
                        {
                            SetSelection(new CellAddress(0, 0), new CellAddress(1048575, 16383), scroll: false);
                        }
                        else
                        {
                            SetSelection(cellRange.TopLeft, new CellAddress(cellRange.Bottom, cellRange.Right), scroll: false);
                        }

                        break;
                    }

                case Keys.Space:
                    SetSelection(new CellAddress(0, _active.Col), new CellAddress(1048575, _selEnd.Col), scroll: false);
                    break;
                case Keys.Home:
                    SetSelection(shift ? _active : new CellAddress(Sheet.FrozenRows, Sheet.FrozenColumns), new CellAddress(0, 0));
                    _topRow = Sheet.FrozenRows;
                    _leftCol = Sheet.FrozenColumns;
                    UpdateScrollBars();
                    break;
                case Keys.End:
                    {
                        CellRange usedRange = Sheet.UsedRange;
                        CellAddress cellAddress = new CellAddress(usedRange.Bottom, usedRange.Right);
                        SetSelection(shift ? _active : cellAddress, cellAddress);
                        break;
                    }

                case Keys.Left:
                case Keys.Up:
                case Keys.Right:
                case Keys.Down:
                    Jump(e.KeyCode, shift);
                    break;
                case Keys.OemSemicolon:
                    if (_readOnly)
                    {
                        return;
                    }

                    Record("Today", CellRange.Of(_active), () =>
                    {
                        Sheet.SetValue(_active, DateTime.Today);
                    });
                    break;
                default:
                    return;
            }

            handled = (e.SuppressKeyPress = true);
            e.Handled = handled;
            return;
        }

        if ((e.KeyCode == Keys.Space) & shift)
        {
            SetSelection(new CellAddress(_active.Row, 0), new CellAddress(_selEnd.Row, 16383), scroll: false);
            handled = (e.SuppressKeyPress = true);
            e.Handled = handled;
            return;
        }

        switch (e.KeyCode)
        {
            default:
                return;
            case Keys.Up:
                MoveActive(-1, 0, shift);
                break;
            case Keys.Down:
                MoveActive(1, 0, shift);
                break;
            case Keys.Left:
                MoveActive(0, -1, shift);
                break;
            case Keys.Right:
                MoveActive(0, 1, shift);
                break;
            case Keys.Tab:
                MoveActive(0, (!shift) ? 1 : (-1), extend: false, withinSelection: true);
                break;
            case Keys.Return:
                MoveActive((!shift) ? 1 : (-1), 0, extend: false, withinSelection: true);
                break;
            case Keys.Next:
                MoveActive(Math.Max(1, VisibleRows().Count - Sheet.FrozenRows - 1), 0, shift);
                break;
            case Keys.Prior:
                MoveActive(-Math.Max(1, VisibleRows().Count - Sheet.FrozenRows - 1), 0, shift);
                break;
            case Keys.Home:
                SetSelection(shift ? _active : _active with
                {
                    Col = 0
                }, _selEnd with
                {
                    Col = 0
                });
                break;
            case Keys.F2:
                BeginEdit();
                break;
            case Keys.Delete:
                ClearContents();
                break;
            case Keys.Back:
                if (_readOnly)
                {
                    return;
                }

                BeginEdit("");
                break;
            case Keys.Escape:
                _clip = null;
                Invalidate();
                break;
        }

        handled = (e.SuppressKeyPress = true);
        e.Handled = handled;
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (_editor == null && !_readOnly && !char.IsControl(e.KeyChar) && !Control.ModifierKeys.HasFlag(Keys.Control))
        {
            BeginEdit(e.KeyChar.ToString());
            e.Handled = true;
        }
    }

    private void MoveActive(int dRow, int dCol, bool extend, bool withinSelection = false)
    {
        CellRange selectedRange = SelectedRange;
        if (withinSelection && !selectedRange.IsSingle && selectedRange.Count < 100000)
        {
            int num = _active.Row + dRow;
            int num2 = _active.Col + dCol;
            if (num2 > selectedRange.Right)
            {
                num2 = selectedRange.Left;
                num++;
            }
            else if (num2 < selectedRange.Left)
            {
                num2 = selectedRange.Right;
                num--;
            }

            if (num > selectedRange.Bottom)
            {
                num = selectedRange.Top;
                if (dRow > 0)
                {
                    num2 = ((num2 + 1 > selectedRange.Right) ? selectedRange.Left : (num2 + 1));
                }
            }
            else if (num < selectedRange.Top)
            {
                num = selectedRange.Bottom;
                if (dRow < 0)
                {
                    num2 = ((num2 - 1 < selectedRange.Left) ? selectedRange.Right : (num2 - 1));
                }
            }

            _active = new CellAddress(num, num2);
            ScrollIntoView(_active);
            UpdateFormulaBar();
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (extend)
        {
            SetSelection(_active, StepCell(_selEnd, dRow, dCol));
            return;
        }

        CellAddress cellAddress = StepCell(_active, dRow, dCol);
        CellRange? mergeAt = Sheet.GetMergeAt(cellAddress);
        if (mergeAt.HasValue)
        {
            CellRange valueOrDefault = mergeAt.GetValueOrDefault();
            if (true)
            {
                cellAddress = valueOrDefault.TopLeft;
            }
        }

        SetSelection(cellAddress, cellAddress);
    }

    private void Jump(Keys key, bool extend)
    {
        int num = key switch
        {
            Keys.Down => 1,
            Keys.Up => -1,
            _ => 0,
        };
        int num2 = key switch
        {
            Keys.Right => 1,
            Keys.Left => -1,
            _ => 0,
        };
        CellAddress a = (extend ? _selEnd : _active);
        CellAddress cellAddress = new CellAddress(a.Row + num, a.Col + num2);
        if (!InBounds(cellAddress))
        {
            return;
        }

        CellRange usedRange = Sheet.UsedRange;
        if (Filled(a) && Filled(cellAddress))
        {
            while (InBounds(new CellAddress(cellAddress.Row + num, cellAddress.Col + num2))
                && Filled(new CellAddress(cellAddress.Row + num, cellAddress.Col + num2)))
            {
                cellAddress = new CellAddress(cellAddress.Row + num, cellAddress.Col + num2);
            }
        }
        else
        {
            while (InBounds(cellAddress) && !Filled(cellAddress))
            {
                bool num3;
                if (num <= 0)
                {
                    if (num >= 0)
                    {
                        goto IL_014e;
                    }

                    num3 = cellAddress.Row >= 0;
                }
                else
                {
                    num3 = cellAddress.Row <= usedRange.Bottom;
                }

                if (!num3)
                {
                    break;
                }

                goto IL_014e;
            IL_014e:
                if (num2 > 0 && cellAddress.Col > usedRange.Right)
                {
                    break;
                }

                cellAddress = new CellAddress(cellAddress.Row + num, cellAddress.Col + num2);
            }

            if (!InBounds(cellAddress) || !Filled(cellAddress))
            {
                if (num > 0)
                {
                    cellAddress = new CellAddress(1048575, a.Col);
                }
                else if (num < 0)
                {
                    cellAddress = new CellAddress(0, a.Col);
                }
                else
                {
                    cellAddress = ((num2 > 0) ? new CellAddress(a.Row, 16383) : new CellAddress(a.Row, 0));
                }
            }
        }

        if (extend)
        {
            SetSelection(_active, cellAddress);
        }
        else
        {
            SetSelection(cellAddress, cellAddress);
        }

        bool Filled(CellAddress a2)
        {
            return Sheet.GetValue(a2) != null;
        }

        static bool InBounds(CellAddress cellAddress2)
        {
            return cellAddress2.Row >= 0 && cellAddress2.Col >= 0 && cellAddress2.Row < 1048576 && cellAddress2.Col < 16384;
        }
    }

    private void ShowCellMenu(Point p)
    {
        XContextMenuStrip menu = new XContextMenuStrip();
        bool flag = !_readOnly;
        Item("Cut", Cut, "Ctrl+X", flag);
        Item("Copy", Copy, "Ctrl+C");
        Item("Paste", Paste, "Ctrl+V", flag);
        menu.Items.Add(new ToolStripSeparator());
        Item("Insert rows", InsertRows, "", flag);
        Item("Delete rows", DeleteRows, "", flag);
        Item("Insert columns", InsertColumns, "", flag);
        Item("Delete columns", DeleteColumns, "", flag);
        Item("Clear contents", ClearContents, "Del", flag);
        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("Number format")
        {
            Enabled = flag
        };
        (string, string)[] array = new (string, string)[11]
        {
            ("General", "General"),
            ("Number", "#,##0.00"),
            ("Whole number", "#,##0"),
            ("Currency", Worksheet.CurrencyFormat),
            ("Percent", "0%"),
            ("Percent (2 places)", "0.00%"),
            ("Date", Worksheet.DateFormat),
            ("Long date", "dddd, mmmm d, yyyy"),
            ("Time", "h:mm"),
            ("Scientific", "0.00E+00"),
            ("Text", "@")
        };
        for (int i = 0; i < array.Length; i++)
        {
            var (text, f) = array[i];
            toolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem(text, null, (object? _, EventArgs _) =>
            {
                SetNumberFormat(f);
            })
            {
                Checked = (Sheet.GetStyle(_active).NumberFormat == f)
            });
        }

        toolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
        toolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem("More decimals", null, (object? _, EventArgs _) =>
        {
            ChangeDecimals(1);
        }));
        toolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem("Fewer decimals", null, (object? _, EventArgs _) =>
        {
            ChangeDecimals(-1);
        }));
        menu.Items.Add(toolStripMenuItem);
        CellStyle style = Sheet.GetStyle(_active);
        ToolStripMenuItem toolStripMenuItem2 = new ToolStripMenuItem("Font")
        {
            Enabled = flag
        };
        toolStripMenuItem2.DropDownItems.Add(new ToolStripMenuItem("Bold", null, (object? _, EventArgs _) =>
        {
            ToggleBold();
        })
        {
            Checked = style.Bold,
            ShortcutKeyDisplayString = "Ctrl+B"
        });
        toolStripMenuItem2.DropDownItems.Add(new ToolStripMenuItem("Italic", null, (object? _, EventArgs _) =>
        {
            ToggleItalic();
        })
        {
            Checked = style.Italic,
            ShortcutKeyDisplayString = "Ctrl+I"
        });
        toolStripMenuItem2.DropDownItems.Add(new ToolStripMenuItem("Underline", null, (object? _, EventArgs _) =>
        {
            ToggleUnderline();
        })
        {
            Checked = style.Underline,
            ShortcutKeyDisplayString = "Ctrl+U"
        });
        menu.Items.Add(toolStripMenuItem2);
        ToolStripMenuItem toolStripMenuItem3 = new ToolStripMenuItem("Align")
        {
            Enabled = flag
        };
        CellHAlign[] values = Enum.GetValues<CellHAlign>();
        for (int num = 0; num < values.Length; num++)
        {
            CellHAlign h = values[num];
            toolStripMenuItem3.DropDownItems.Add(new ToolStripMenuItem((h == CellHAlign.General)
                ? "Automatic"
                : h.ToString(), null, (object? _, EventArgs _) =>
            {
                SetAlignment(h);
            })
            {
                Checked = (style.HAlign == h)
            });
        }

        toolStripMenuItem3.DropDownItems.Add(new ToolStripSeparator());
        toolStripMenuItem3.DropDownItems.Add(new ToolStripMenuItem("Wrap text", null, (object? _, EventArgs _) =>
        {
            ToggleWrap();
        })
        {
            Checked = style.Wrap
        });
        menu.Items.Add(toolStripMenuItem3);
        menu.Items.Add(ColorMenu("Fill color", (Color c) =>
        {
            SetFillColor(c);
        }, flag));
        menu.Items.Add(ColorMenu("Text color", (Color c) =>
        {
            SetTextColor(c);
        }, flag));
        Item(style.Border ? "Remove borders" : "Add borders", ToggleBorder, "", flag);
        Item("Clear formats", ClearFormats, "", flag);
        AddFeatureMenuItems(menu, flag);
        menu.Items.Add(new ToolStripSeparator());
        Item("Sort A to Z", () =>
        {
            SortSelection(ascending: true);
        }, "", flag);
        Item("Sort Z to A", () =>
        {
            SortSelection(ascending: false);
        }, "", flag);
        Item("AutoSum", AutoSum, "Alt+=", flag);
        Item((Sheet.FrozenRows > 0 || Sheet.FrozenColumns > 0) ? "Unfreeze panes" : "Freeze panes", FreezePanes);
        Item("AutoFit columns", () =>
        {
            AutoFitColumns(SelectedRange.Left, Math.Min(SelectedRange.Right, Math.Max(SelectedRange.Left, Sheet.UsedRange.Right)));
        });
        if (CanUndo || CanRedo)
        {
            menu.Items.Add(new ToolStripSeparator());
            Item(CanUndo ? ("Undo " + UndoText) : "Undo", () =>
            {
                Undo();
            }, "Ctrl+Z", CanUndo);
            Item("Redo", () =>
            {
                Redo();
            }, "Ctrl+Y", CanRedo);
        }

        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            BeginInvoke(menu.Dispose);
        };
        menu.Show(this, p);
        void Item(string text2, Action a, string keys = "", bool enabled = true)
        {
            menu.Items.Add(new ToolStripMenuItem(text2, null, (object? _, EventArgs _) =>
            {
                a();
            })
            {
                ShortcutKeyDisplayString = keys,
                Enabled = enabled
            });
        }
    }

    private ToolStripMenuItem ColorMenu(string text, Action<Color> set, bool enabled)
    {
        ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem(text)
        {
            Enabled = enabled
        };
        toolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem("None", null, (object? _, EventArgs _) =>
        {
            set(Color.Empty);
        }));
        for (int num = 0; num < 8; num++)
        {
            Color color = ChartPalette.Series(num, dark: false);
            Color c2 = (text.StartsWith("Fill") ? ColorUtil.Blend(Color.White, color, 0.35f) : color);
            Bitmap image = new Bitmap(S(14), S(14));
            using (Graphics graphics = Graphics.FromImage(image))
            {
                graphics.Clear(c2);
            }

            toolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem($"Color {num + 1}", image, (object? _, EventArgs _) =>
            {
                set(c2);
            }));
        }

        return toolStripMenuItem;
    }

    private void ShowSheetMenu(int index, Point p)
    {
        XContextMenuStrip menu = new XContextMenuStrip();
        Worksheet sheet = _book.Sheets[index];
        menu.Items.Add(new ToolStripMenuItem("Insert sheet", null, (object? _, EventArgs _) =>
        {
            AddSheet();
        })
        {
            Enabled = !_readOnly
        });
        menu.Items.Add(new ToolStripMenuItem("Rename", null, (object? _, EventArgs _) =>
        {
            Rectangle item = _tabRects.FirstOrDefault(((int Index, Rectangle Bounds) x) => x.Index == index).Bounds;
            if (!item.IsEmpty)
            {
                RenameSheetInline(index, item);
            }
        })
        {
            Enabled = !_readOnly
        });
        menu.Items.Add(new ToolStripMenuItem("Delete", null, (object? _, EventArgs _) =>
        {
            if (XMessageBox.Show(
                FindForm(),
                "Delete \"" + sheet.Name + "\"? This can't be undone.",
                "Delete sheet",
                MessageBoxButtons.OKCancel,
                MessageBoxIcon.Exclamation) == DialogResult.OK)
            {
                _book.RemoveSheet(sheet);
                ClearUndo();
                _sheetIndex = Math.Min(_sheetIndex, _book.Sheets.Count - 1);
                OnSheetChanged();
            }
        })
        {
            Enabled = (!_readOnly && _book.Sheets.Count > 1)
        });
        menu.Items.Add(new ToolStripMenuItem("Move left", null, (object? _, EventArgs _) =>
        {
            _book.MoveSheet(sheet, index - 1);
            _sheetIndex = index - 1;
            OnSheetChanged();
        })
        {
            Enabled = (index > 0)
        });
        menu.Items.Add(new ToolStripMenuItem("Move right", null, (object? _, EventArgs _) =>
        {
            _book.MoveSheet(sheet, index + 1);
            _sheetIndex = index + 1;
            OnSheetChanged();
        })
        {
            Enabled = (index < _book.Sheets.Count - 1)
        });
        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            BeginInvoke(menu.Dispose);
        };
        menu.Show(this, p);
    }

    public void OpenFile(string path)
    {
        if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase)
            || Path.GetExtension(path).Equals(".txt", StringComparison.OrdinalIgnoreCase))
        {
            Workbook workbook = new Workbook();
            Worksheet worksheet = workbook.Sheets[0];
            string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
            worksheet.Name = ((fileNameWithoutExtension != null && fileNameWithoutExtension.Length > 0)
                ? fileNameWithoutExtension
                : "Sheet1");
            SpreadsheetIO.LoadCsv(workbook.Sheets[0], File.ReadAllText(path));
            Workbook = workbook;
        }
        else
        {
            Workbook = SpreadsheetIO.LoadXlsx(path);
        }
    }

    public void SaveFile(string path)
    {
        CommitEdit();
        if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            File.WriteAllText(path, SpreadsheetIO.ToCsv(Sheet), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }
        else
        {
            SpreadsheetIO.SaveXlsx(_book, path);
        }
    }
}
