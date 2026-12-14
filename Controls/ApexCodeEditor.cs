using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using XUI.Native;
using XUI.Syntax;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Code editor with syntax highlighting, line numbers, selection, find/replace/go-to, folding, and theme-aware palette.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XCodeEditorDesigner))]
[DefaultProperty(nameof(Text)), DefaultEvent(nameof(TextChanged))]
[Docking(DockingBehavior.Ask)]
[Description("Syntax-highlighting code editor for dozens of languages with find/replace and formatting.")]
public partial class XCodeEditor : XControl
{
    private readonly CodeDocument _doc = new();
    private LanguageDefinition _lang = LanguageRegistry.PlainText;
    private SyntaxHighlighter _hl;
    private readonly List<int> _startStates = [0];
    private int _validStates;
    private int _editedThrough;

    private TextPos _caret;
    private TextPos _anchor;
    private int _desiredVCol = -1;
    private int _topRow;
    private int _scrollX;
    private bool _overwrite;

    private Font? _codeFont;
    private float _zoom = 1f;
    private Font _renderFont = null!;
    private float _charW;
    private int _lineH;

    private int _tabSize = 4;
    private bool _insertSpaces = true;
    private bool _showLineNumbers = true;
    private bool _highlightLine = true;
    private bool _showWhitespace;
    private bool _readOnly;
    private bool _autoIndent = true;
    private bool _autoClose = true;
    private bool _matchBrackets = true;
    private bool _matchSelection = true;
    private bool _showIndentGuides = true;
    private Color _back;
    private Color _gutterBack;
    private Color _lineNumber;
    private Color _lineNumberCurrent;
    private Color _currentLine;
    private Color _selection;
    private Color _caretColor;
    private Color _whitespace;
    private Color _bracket;
    private Color _selMatch;
    private Color _findMatch;
    private Color _indentGuide;
    private readonly SyntaxPalette _palette = new();

    private readonly XScrollBar _vbar = new() { Orientation = Orientation.Vertical };
    private readonly XScrollBar _hbar = new() { Orientation = Orientation.Horizontal };
    private CodeFindBar? _findBar;

    private bool _caretCreated;
    private IntPtr _caretBitmap;
    private bool _selectingLines;
    private bool _dragging;
    private long _lastClickTicks;
    private Point _lastClickPos;
    private int _clickCount;
    private Regex? _highlightRegex;

    public XCodeEditor()
    {
        _hl = LanguageRegistry.Highlighter(_lang);
        _palette.Changed = Invalidate;
        _doc.Changed += OnDocChanged;
        SetStyle(ControlStyles.Selectable, true);
        Cursor = Cursors.IBeam;
        _vbar.Scroll += (_, _) =>
        {
            _topRow = _vbar.Value;
            UpdateCaret();
            Invalidate();
        };
        _hbar.Scroll += (_, _) =>
        {
            _scrollX = _hbar.Value;
            UpdateCaret();
            Invalidate();
        };
        _vbar.Cursor = _hbar.Cursor = Cursors.Default;
        Controls.Add(_vbar);
        Controls.Add(_hbar);
        AnimationDuration = 0;
        UpdateMetrics();
    }

    protected override Size DefaultSize => new(480, 320);

    #region Events

    public event EventHandler? CaretPositionChanged;

    public event EventHandler? LanguageChanged;
    public event EventHandler? ModifiedChanged;

    #endregion

    #region Properties

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(false), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _doc.Text;
        set
        {
            _doc.Text = value ?? "";
            _caret = _anchor = default;
            _topRow = _scrollX = 0;
            UpdateScrollBars();
            UpdateCaret();
            OnTextChanged(EventArgs.Empty);
        }
    }

    [Browsable(false)]
    public CodeDocument Document => _doc;

    [Browsable(false)]
    public int LineCount => _doc.LineCount;

    [Browsable(false)]
    public bool IsModified => _doc.IsModified;

    [Browsable(false)]
    public bool CanUndo => _doc.CanUndo;

    [Browsable(false)]
    public bool CanRedo => _doc.CanRedo;

    [Category("Behavior"), DefaultValue("Plain Text"), TypeConverter(typeof(LanguageNameConverter))]
    [Description("Syntax highlighting language. Set automatically by LoadFile.")]
    public string Language
    {
        get => _lang.Name;
        set => LanguageDefinition = LanguageRegistry.Find(value);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LanguageDefinition LanguageDefinition
    {
        get => _lang;
        set
        {
            _lang = value ?? LanguageRegistry.PlainText;
            _hl = LanguageRegistry.Highlighter(_lang);
            _validStates = 0;
            _editedThrough = int.MaxValue;
            Invalidate();
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Appearance"), Description("Code font. Default: Cascadia Code, else Consolas.")]
    public Font CodeFont
    {
        get => _codeFont ?? DefaultCodeFont;
        set
        {
            _codeFont = value;
            UpdateMetrics();
        }
    }

    private bool ShouldSerializeCodeFont() => _codeFont != null;

    private void ResetCodeFont()
    {
        _codeFont = null;
        UpdateMetrics();
    }

    private static Font? _defaultCodeFont;

    private static Font DefaultCodeFont => _defaultCodeFont ??= FontFamily.Families.Any(f => f.Name == "Cascadia Code")
        ? new Font("Cascadia Code", 10f) : new Font("Consolas", 10.5f);

    [Category("Appearance"), DefaultValue(1f), Description("Text zoom (Ctrl+wheel).")]
    public float Zoom
    {
        get => _zoom;
        set
        {
            _zoom = Math.Clamp(value, 0.5f, 4f);
            UpdateMetrics();
        }
    }

    [Category("Behavior"), DefaultValue(4)]
    public int TabSize
    {
        get => _tabSize;
        set
        {
            _tabSize = Math.Clamp(value, 1, 16);
            UpdateScrollBars();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Tab key inserts spaces.")]
    public bool InsertSpaces
    {
        get => _insertSpaces;
        set => _insertSpaces = value;
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowLineNumbers
    {
        get => _showLineNumbers;
        set
        {
            _showLineNumbers = value;
            UpdateScrollBars();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool HighlightCurrentLine
    {
        get => _highlightLine;
        set
        {
            _highlightLine = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ShowWhitespace
    {
        get => _showWhitespace;
        set
        {
            _showWhitespace = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowIndentGuides
    {
        get => _showIndentGuides;
        set
        {
            _showIndentGuides = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AutoIndent
    {
        get => _autoIndent;
        set => _autoIndent = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Typing an opening bracket/quote inserts the closing one.")]
    public bool AutoClosePairs
    {
        get => _autoClose;
        set => _autoClose = value;
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool HighlightMatchingBrackets
    {
        get => _matchBrackets;
        set
        {
            _matchBrackets = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Highlight other occurrences of the selected word.")]
    public bool HighlightSelectionMatches
    {
        get => _matchSelection;
        set
        {
            _matchSelection = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Insert key toggles overwrite.")]
    public bool OverwriteMode
    {
        get => _overwrite;
        set
        {
            _overwrite = value;
            RecreateCaret();
        }
    }

    [Category("Syntax Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Description("Per-token colors. Empty = theme palette.")]
    public SyntaxPalette SyntaxColors => _palette;

    private bool ShouldSerializeSyntaxColors() => _palette.IsCustomized;
    private void ResetSyntaxColors() => _palette.Reset();

    [Category("Colors")]
    public Color EditorBackColor
    {
        get => _back;
        set
        {
            _back = value;
            RecreateCaret();
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color GutterBackColor
    {
        get => _gutterBack;
        set
        {
            _gutterBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color LineNumberColor
    {
        get => _lineNumber;
        set
        {
            _lineNumber = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color CurrentLineNumberColor
    {
        get => _lineNumberCurrent;
        set
        {
            _lineNumberCurrent = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color CurrentLineColor
    {
        get => _currentLine;
        set
        {
            _currentLine = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SelectionColor
    {
        get => _selection;
        set
        {
            _selection = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color CaretColor
    {
        get => _caretColor;
        set
        {
            _caretColor = value;
            RecreateCaret();
        }
    }

    [Category("Colors")]
    public Color WhitespaceColor
    {
        get => _whitespace;
        set
        {
            _whitespace = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color BracketMatchColor
    {
        get => _bracket;
        set
        {
            _bracket = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SelectionMatchColor
    {
        get => _selMatch;
        set
        {
            _selMatch = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color FindMatchColor
    {
        get => _findMatch;
        set
        {
            _findMatch = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color IndentGuideColor
    {
        get => _indentGuide;
        set
        {
            _indentGuide = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeEditorBackColor() => !_back.IsEmpty;
    private bool ShouldSerializeGutterBackColor() => !_gutterBack.IsEmpty;
    private bool ShouldSerializeLineNumberColor() => !_lineNumber.IsEmpty;
    private bool ShouldSerializeCurrentLineNumberColor() => !_lineNumberCurrent.IsEmpty;
    private bool ShouldSerializeCurrentLineColor() => !_currentLine.IsEmpty;
    private bool ShouldSerializeSelectionColor() => !_selection.IsEmpty;
    private bool ShouldSerializeCaretColor() => !_caretColor.IsEmpty;
    private bool ShouldSerializeWhitespaceColor() => !_whitespace.IsEmpty;
    private bool ShouldSerializeBracketMatchColor() => !_bracket.IsEmpty;
    private bool ShouldSerializeSelectionMatchColor() => !_selMatch.IsEmpty;
    private bool ShouldSerializeFindMatchColor() => !_findMatch.IsEmpty;
    private bool ShouldSerializeIndentGuideColor() => !_indentGuide.IsEmpty;
    private void ResetEditorBackColor() => EditorBackColor = Color.Empty;
    private void ResetGutterBackColor() => GutterBackColor = Color.Empty;
    private void ResetLineNumberColor() => LineNumberColor = Color.Empty;
    private void ResetCurrentLineNumberColor() => CurrentLineNumberColor = Color.Empty;
    private void ResetCurrentLineColor() => CurrentLineColor = Color.Empty;
    private void ResetSelectionColor() => SelectionColor = Color.Empty;
    private void ResetCaretColor() => CaretColor = Color.Empty;
    private void ResetWhitespaceColor() => WhitespaceColor = Color.Empty;
    private void ResetBracketMatchColor() => BracketMatchColor = Color.Empty;
    private void ResetSelectionMatchColor() => SelectionMatchColor = Color.Empty;
    private void ResetFindMatchColor() => FindMatchColor = Color.Empty;
    private void ResetIndentGuideColor() => IndentGuideColor = Color.Empty;

    private Color BackC => _back.Or(Theme.IsDark ? ColorUtil.Darken(Theme.Window, 0.12f) : Theme.Surface);
    private Color ForeC => Theme.Text;

    private Color TokenColor(TokenKind k) => k == TokenKind.Text ? ForeC : _palette[k].Or(SyntaxPalette.ForTheme(Theme)[k].Or(ForeC));

    #endregion

    #region Selection API

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextPos CaretPosition
    {
        get => _caret;
        set => SetCaret(_doc.Clamp(value), false);
    }

    [Browsable(false)]
    public TextPos SelectionStart => TextPos.Min(_caret, _anchor);

    [Browsable(false)]
    public TextPos SelectionEnd => TextPos.Max(_caret, _anchor);

    [Browsable(false)]
    public bool HasSelection => _caret != _anchor;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SelectedText
    {
        get => HasSelection ? _doc.GetText(SelectionStart, SelectionEnd) : "";
        set
        {
            if (!_readOnly)
            {
                Replace(SelectionStart, SelectionEnd, value ?? "");
            }
        }
    }

    public void Select(TextPos anchor, TextPos caret)
    {
        _anchor = _doc.Clamp(anchor);
        SetCaret(_doc.Clamp(caret), true);
    }

    public void SelectAll()
    {
        ClearSecondaryCarets();
        Select(default, _doc.End);
    }

    public void GoToLine(int oneBasedLine)
    {
        var p = _doc.Clamp(new TextPos(oneBasedLine - 1, 0));
        ClearSecondaryCarets();
        SetCaret(p, false);
        _topRow = Math.Max(0, RowOf(p) - VisibleLines / 3);
        UpdateScrollBars();
        Invalidate();
    }

    #endregion

    #region File / text helpers

    /// <summary>
    /// Loads a file (encoding auto-detected) and picks the language from its name.
    /// </summary>
    public void LoadFile(string path)
    {
        Text = File.ReadAllText(path);
        LanguageDefinition = LanguageRegistry.FromFileName(path);
        _doc.MarkSaved();
        ModifiedChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SaveFile(string path)
    {
        File.WriteAllText(path, _doc.Text, new UTF8Encoding(false));
        _doc.MarkSaved();
        ModifiedChanged?.Invoke(this, EventArgs.Empty);
    }

    public void AppendText(string text)
    {
        var end = _doc.End;
        Replace(end, end, text);
    }

    #endregion

    #region Document change tracking

    private void OnDocChanged(object? sender, DocumentChangedEventArgs e)
    {
        // keep per-line start states aligned; mark from the edited line onward as needing re-tokenizing
        int first = e.FirstLine;
        if (_startStates.Count < first + 1)
        {
            while (_startStates.Count < first + 1)
            {
                _startStates.Add(0);
            }
        }

        if (e.RemovedLines > 0)
        {
            _startStates.RemoveRange(first + 1, Math.Min(e.RemovedLines, _startStates.Count - first - 1));
        }

        for (int i = 0; i < e.InsertedLines; i++)
        {
            _startStates.Insert(first + 1, -1);
        }

        while (_startStates.Count < _doc.LineCount)
        {
            _startStates.Add(-1);
        }

        if (_startStates.Count > _doc.LineCount)
        {
            _startStates.RemoveRange(_doc.LineCount, _startStates.Count - _doc.LineCount);
        }

        _validStates = Math.Min(_validStates, first);
        _editedThrough = first + e.InsertedLines;
        _maxLineDirty = true;
        ShiftFolds(e);
    }

    private int StartState(int line)
    {
        if (line == 0)
        {
            return 0;
        }

        var tmp = new List<Token>();
        while (_validStates < line)
        {
            int i = _validStates;
            tmp.Clear();
            int end = _hl.Tokenize(_doc[i], Math.Max(0, _startStates[i]), tmp);
            _validStates++;
            if (_startStates[_validStates] == end && _validStates > _editedThrough)
            {
                _validStates = _doc.LineCount - 1; // rest of the file is unchanged
                break;
            }

            _startStates[_validStates] = end;
        }

        return Math.Max(0, _startStates[line]);
    }

    private List<Token> Tokens(int line)
    {
        var list = new List<Token>();
        _hl.Tokenize(_doc[line], StartState(line), list);
        return list;
    }

    private bool _maxLineDirty = true;
    private int _maxVisualWidth;

    private int MaxVisualWidth()
    {
        if (!_maxLineDirty)
        {
            return _maxVisualWidth;
        }

        int max = 0;
        for (int i = 0; i < _doc.LineCount; i++)
        {
            var l = _doc[i];
            int w = l.Contains('\t') ? VCol(l, l.Length) : l.Length;
            if (w > max)
            {
                max = w;
            }
        }

        _maxLineDirty = false;
        return _maxVisualWidth = max;
    }

    #endregion

    #region Metrics & layout

    private void UpdateMetrics()
    {
        var f = CodeFont;
        _renderFont = new Font(f.FontFamily, f.Size * _zoom, f.Style);
        _charW = TextRenderer.MeasureText("MMMMMMMMMMMMMMMMMMMM", _renderFont, Size.Empty, TextFormatFlags.NoPadding).Width / 20f;
        _lineH = (int)Math.Ceiling(_renderFont.GetHeight(DeviceDpi)) + S(2);
        RecreateCaret();
        UpdateScrollBars();
        Invalidate();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateMetrics();
    }

    private int GutterWidth => (_showLineNumbers
        ? (int)(Math.Max(3, _doc.LineCount.ToString(CultureInfo.InvariantCulture).Length) * _charW) + S(28)
        : S(10)) + FoldColumnWidth;
    private int TextLeft => GutterWidth + S(4);
    private int BarSize => S(14);
    private Rectangle TextArea => Rectangle.FromLTRB(
        GutterWidth,
        0,
        Width - BarSize - MinimapWidth,
        Height - (_hbar.Visible ? BarSize : 0));
    private int VisibleLines => Math.Max(1, TextArea.Height / Math.Max(1, _lineH));

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollBars();
    }

    private void UpdateScrollBars()
    {
        if (_lineH == 0)
        {
            return;
        }

        int bs = BarSize;
        int maxW = _wordWrap ? 0 : (int)(MaxVisualWidth() * _charW) + S(40);
        int textW = Width - bs - MinimapWidth - TextLeft;
        _hbar.Visible = !_wordWrap && maxW > textW;
        if (_wordWrap)
        {
            _scrollX = 0;
        }

        _vbar.SetBounds(Width - bs, 0, bs, Height - (_hbar.Visible ? bs : 0));
        _hbar.SetBounds(GutterWidth, Height - bs, Math.Max(0, Width - bs - MinimapWidth - GutterWidth), bs);
        _vbar.Maximum = Math.Max(0, RowCount - 1 + VisibleLines / 2);
        _vbar.LargeChange = VisibleLines;
        _vbar.Value = Math.Clamp(_topRow, 0, _vbar.MaxValue);
        _topRow = _vbar.Value;
        _hbar.Maximum = Math.Max(0, maxW);
        _hbar.LargeChange = Math.Max(1, textW);
        _hbar.SmallChange = (int)Math.Max(1, _charW * 4);
        _hbar.Value = Math.Clamp(_scrollX, 0, _hbar.MaxValue);
        _scrollX = _hbar.Value;
    }

    private int VCol(string line, int col)
    {
        int v = 0;
        for (int i = 0; i < col && i < line.Length; i++)
        {
            v = line[i] == '\t' ? (v / _tabSize + 1) * _tabSize : v + 1;
        }

        return v + Math.Max(0, col - line.Length);
    }

    private int ColFromVCol(string line, int vcol)
    {
        int v = 0;
        for (int i = 0; i < line.Length; i++)
        {
            int next = line[i] == '\t' ? (v / _tabSize + 1) * _tabSize : v + 1;
            if (vcol < (v + next + 1) / 2)
            {
                return i;
            }

            v = next;
        }

        return line.Length;
    }

    private Point PosToClient(TextPos p)
    {
        int r = RowOf(p);
        var row = RowAt(r);
        string text = _doc[row.Line];
        int col = row.Line == p.Line ? Math.Clamp(p.Col, row.Start, row.End) : text.Length; // hidden lines sit at the fold header's end
        return new Point((int)RowX(row, text, col), (r - _topRow) * _lineH);
    }

    private TextPos ClientToPos(Point pt)
    {
        int r = Math.Clamp(_topRow + (int)Math.Floor(pt.Y / (double)_lineH), 0, RowCount - 1);
        var row = RowAt(r);
        return new TextPos(row.Line, ColOnRow(row, _doc[row.Line], pt.X));
    }

    #endregion

    #region Caret

    private void RecreateCaret()
    {
        if (!Focused || !IsHandleCreated)
        {
            return;
        }

        DestroyCaretInternal();
        int w = _overwrite ? Math.Max(2, (int)_charW) : Math.Max(2, S(2));
        var c = _caretColor.Or(Theme.IsDark ? Color.White : Color.Black);
        var b = BackC;
        using var bmp = new Bitmap(w, _lineH);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(c.R ^ b.R, c.G ^ b.G, c.B ^ b.B));
        }

        _caretBitmap = bmp.GetHbitmap();
        _caretCreated = NativeMethods.CreateCaret(Handle, _caretBitmap, w, _lineH);
        UpdateCaret();
        if (_caretCreated)
        {
            NativeMethods.ShowCaret(Handle);
        }
    }

    private void DestroyCaretInternal()
    {
        if (_caretCreated)
        {
            NativeMethods.DestroyCaret();
            _caretCreated = false;
        }

        if (_caretBitmap != IntPtr.Zero)
        {
            NativeMethods.DeleteObject(_caretBitmap);
            _caretBitmap = IntPtr.Zero;
        }
    }

    private void UpdateCaret()
    {
        if (!_caretCreated)
        {
            return;
        }

        var p = PosToClient(_caret);
        var ta = TextArea;
        bool visible = p.Y >= 0 && p.Y < ta.Bottom && p.X >= TextLeft - 1 && p.X < ta.Right;
        NativeMethods.SetCaretPos(visible ? p.X : -1000, visible ? p.Y : -1000);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        RecreateCaret();
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        DestroyCaretInternal();
        HideCompletion();
        Invalidate();
    }

    private void SetCaret(TextPos p, bool keepAnchor, bool keepDesired = false)
    {
        if (_completion is { Visible: true })
        {
            HideCompletion();
        }

        if (_collapsed.Count > 0)
        {
            RevealLine(p.Line);
        }

        _caret = p;
        if (!keepAnchor)
        {
            _anchor = p;
        }

        if (!keepDesired)
        {
            _desiredVCol = -1;
        }

        EnsureVisible(p);
        UpdateCaret();
        Invalidate();
        CaretPositionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EnsureVisible(TextPos p)
    {
        int vis = VisibleLines;
        int r = RowOf(p);
        if (r < _topRow)
        {
            _topRow = r;
        }
        else if (r >= _topRow + vis)
        {
            _topRow = r - vis + 1;
        }

        if (_wordWrap)
        {
            _scrollX = 0;
            UpdateScrollBars();
            return;
        }

        int x = (int)(VCol(_doc[p.Line], p.Col) * _charW);
        int textW = TextArea.Width - S(8);
        if (x < _scrollX)
        {
            _scrollX = Math.Max(0, x - S(40));
        }
        else if (x > _scrollX + textW - S(20))
        {
            _scrollX = x - textW + S(60);
        }

        UpdateScrollBars();
    }

    #endregion

    #region Editing core

    private void Replace(TextPos a, TextPos b, string text, bool mergeable = false)
    {
        var end = _doc.Replace(a, b, text, _caret, _anchor, mergeable);
        _caret = _anchor = end;
        _desiredVCol = -1;
        AfterEdit();
    }

    private void AfterEdit()
    {
        UpdateScrollBars();
        EnsureVisible(_caret);
        UpdateCaret();
        Invalidate();
        OnTextChanged(EventArgs.Empty);
        CaretPositionChanged?.Invoke(this, EventArgs.Empty);
        if (_doc.IsModified != _wasModified)
        {
            _wasModified = _doc.IsModified;
            ModifiedChanged?.Invoke(this, EventArgs.Empty);
        }

        _findBar?.RefreshCount();
    }

    private bool _wasModified;

    private void InsertText(string text, bool mergeable = false)
    {
        if (_readOnly)
        {
            return;
        }

        Replace(SelectionStart, SelectionEnd, text, mergeable);
    }

    private string IndentUnit => _insertSpaces ? new string(' ', _tabSize) : "\t";

    private static string LeadingWhitespace(string s)
    {
        int i = 0;
        while (i < s.Length && (s[i] == ' ' || s[i] == '\t'))
        {
            i++;
        }

        return s[..i];
    }

    public void Undo()
    {
        if (_readOnly)
        {
            return;
        }

        ClearSecondaryCarets();
        var r = _doc.Undo();
        if (r == null)
        {
            return;
        }

        _anchor = _doc.Clamp(r.Value.anchor);
        _caret = _doc.Clamp(r.Value.caret);
        AfterEdit();
    }

    public void Redo()
    {
        if (_readOnly)
        {
            return;
        }

        ClearSecondaryCarets();
        var r = _doc.Redo();
        if (r == null)
        {
            return;
        }

        _caret = _anchor = _doc.Clamp(r.Value);
        AfterEdit();
    }

    public void Copy()
    {
        if (_extra.Count > 0 && Selections.Any(s => !s.IsEmpty))
        {
            Clipboard.SetText(MultiCopyText());
            return;
        }

        string text = HasSelection ? SelectedText : _doc[_caret.Line] + _doc.NewLine;
        if (text.Length > 0)
        {
            Clipboard.SetText(text);
        }
    }

    public void Cut()
    {
        if (_readOnly)
        {
            return;
        }

        Copy();
        if (_extra.Count > 0)
        {
            EditAll((c, a) => c == a ? null : (a, c, "", 0));
            return;
        }

        if (HasSelection)
        {
            InsertText("");
        }
        else
        {
            DeleteLines(_caret.Line, _caret.Line);
        }
    }

    public void Paste()
    {
        if (_readOnly || !Clipboard.ContainsText())
        {
            return;
        }

        _doc.BreakUndoGroup();
        var clip = Clipboard.GetText().Replace("\r\n", "\n").Replace("\n", _doc.NewLine);
        if (_extra.Count > 0)
        {
            MultiPaste(clip);
            return;
        }

        InsertText(clip);
    }

    private void DeleteLines(int first, int last)
    {
        var a = new TextPos(first, 0);
        var b = last + 1 < _doc.LineCount ? new TextPos(last + 1, 0) : _doc.End;
        if (last + 1 >= _doc.LineCount && first > 0)
        {
            a = new TextPos(first - 1, _doc[first - 1].Length);
        }

        Replace(a, b, "");
        SetCaret(_doc.Clamp(new TextPos(Math.Min(first, _doc.LineCount - 1), 0)), false);
    }

    private (int first, int last) SelectedLines()
    {
        var s = SelectionStart;
        var e = SelectionEnd;
        int last = e.Line > s.Line && e.Col == 0 ? e.Line - 1 : e.Line;
        return (s.Line, last);
    }

    private void ReplaceLines(int first, int last, IList<string> newLines, TextPos caret, TextPos anchor)
    {
        var a = new TextPos(first, 0);
        var b = new TextPos(last, _doc[last].Length);
        _doc.BreakUndoGroup();
        _doc.Replace(a, b, string.Join(_doc.NewLine, newLines), _caret, _anchor);
        _anchor = _doc.Clamp(anchor);
        _caret = _doc.Clamp(caret);
        AfterEdit();
    }

    private void IndentSelection(bool outdent)
    {
        var (first, last) = SelectedLines();
        var lines = new List<string>();
        int deltaFirst = 0;
        int deltaLast = 0;
        for (int i = first; i <= last; i++)
        {
            string l = _doc[i];
            string nl;
            if (outdent)
            {
                int remove = 0;
                if (l.StartsWith('\t'))
                {
                    remove = 1;
                }
                else
                {
                    while (remove < _tabSize && remove < l.Length && l[remove] == ' ')
                    {
                        remove++;
                    }
                }

                nl = l[remove..];
            }
            else
            {
                nl = l.Length == 0 ? l : IndentUnit + l;
            }

            if (i == _anchor.Line)
            {
                deltaFirst = nl.Length - l.Length;
            }

            if (i == _caret.Line)
            {
                deltaLast = nl.Length - l.Length;
            }

            lines.Add(nl);
        }

        ReplaceLines(first, last, lines,
            new TextPos(_caret.Line, Math.Max(0, _caret.Col + deltaLast)),
            new TextPos(_anchor.Line, Math.Max(0, _anchor.Col + deltaFirst)));
    }

    /// <summary>
    /// Toggles line comments on the selected lines (block comment for languages without line comments).
    /// </summary>
    public void ToggleComment()
    {
        if (_readOnly)
        {
            return;
        }

        var (first, last) = SelectedLines();
        string? prefix = _lang.ToggleCommentPrefix;
        if (prefix == null)
        {
            if (_lang.BlockComments.FirstOrDefault() is not { } bc)
            {
                return;
            }

            var s = new TextPos(first, 0);
            var e = new TextPos(last, _doc[last].Length);
            var text = _doc.GetText(s, e);
            var t = text.Trim();
            string result = t.StartsWith(bc.Start, StringComparison.Ordinal) && t.EndsWith(bc.End, StringComparison.Ordinal)
                ? text.Replace(bc.Start + " ", "").Replace(" " + bc.End, "").Replace(bc.Start, "").Replace(bc.End, "")
                : bc.Start + " " + text + " " + bc.End;
            _doc.BreakUndoGroup();
            Replace(s, e, result);
            return;
        }

        var src = Enumerable.Range(first, last - first + 1).Select(i => _doc[i]).ToList();
        bool allCommented = src.Where(l => l.Trim().Length > 0).All(l => l.TrimStart().StartsWith(prefix, StringComparison.Ordinal));
        int minIndent = src.Where(l => l.Trim().Length > 0).Select(l => LeadingWhitespace(l).Length).DefaultIfEmpty(0).Min();
        var lines = src.Select(l =>
        {
            if (l.Trim().Length == 0)
            {
                return l;
            }

            if (allCommented)
            {
                int idx = l.IndexOf(prefix, StringComparison.Ordinal);
                int len = prefix.Length + (idx + prefix.Length < l.Length && l[idx + prefix.Length] == ' ' ? 1 : 0);
                return l.Remove(idx, len);
            }

            return l.Insert(minIndent, prefix + " ");
        }).ToList();
        int shift = allCommented ? -(prefix.Length + 1) : prefix.Length + 1;
        ReplaceLines(
            first,
            last,
            lines,
            new TextPos(_caret.Line, Math.Max(0, _caret.Col + shift)),
            new TextPos(_anchor.Line, Math.Max(0, _anchor.Col + shift)));
    }

    private void MoveLines(int dir)
    {
        var (first, last) = SelectedLines();
        if (dir < 0 && first == 0 || dir > 0 && last >= _doc.LineCount - 1)
        {
            return;
        }

        var block = Enumerable.Range(first, last - first + 1).Select(i => _doc[i]).ToList();
        int f2 = dir < 0 ? first - 1 : first;
        int l2 = dir < 0 ? last : last + 1;
        var lines = dir < 0 ? block.Append(_doc[first - 1]).ToList() : new[] { _doc[last + 1] }.Concat(block).ToList();
        ReplaceLines(f2, l2, lines, new TextPos(_caret.Line + dir, _caret.Col), new TextPos(_anchor.Line + dir, _anchor.Col));
    }

    private void DuplicateLines()
    {
        if (HasSelection && _caret.Line == _anchor.Line)
        {
            var text = SelectedText;
            var end = SelectionEnd;
            _doc.BreakUndoGroup();
            _doc.Replace(end, end, text, _caret, _anchor);
            _anchor = end;
            _caret = CodeDocument.EndOf(end, text);
            AfterEdit();
            return;
        }

        var (first, last) = SelectedLines();
        var block = Enumerable.Range(first, last - first + 1).Select(i => _doc[i]).ToList();
        int n = block.Count;
        ReplaceLines(
            first,
            last,
            block.Concat(block).ToList(),
            new TextPos(_caret.Line + n, _caret.Col),
            new TextPos(_anchor.Line + n, _anchor.Col));
    }

    private void NewLine()
    {
        if (_readOnly)
        {
            return;
        }

        _doc.BreakUndoGroup();
        string line = _doc[_caret.Line];
        string indent = _autoIndent ? LeadingWhitespace(line) : "";
        string before = line[..Math.Min(_caret.Col, line.Length)].TrimEnd();
        string after = line[Math.Min(_caret.Col, line.Length)..].TrimStart();
        bool opens = _lang.BlockOpen.Length > 0 && before.EndsWith(_lang.BlockOpen, StringComparison.Ordinal)
                     || before.EndsWith('(') || before.EndsWith('[')
                     || _lang.IndentAfter.Any(t => before.EndsWith(t, StringComparison.OrdinalIgnoreCase));
        if (_lang.Markup
            && before.EndsWith('>')
            && !before.EndsWith("/>", StringComparison.Ordinal)
            && !before.TrimStart().StartsWith("</", StringComparison.Ordinal)
            && after.StartsWith("</", StringComparison.Ordinal))
        {
            opens = true;
        }

        bool closesNext = after.Length > 0
            && (after[0] == ')'
                || after[0] == ']'
                || (_lang.BlockClose.Length > 0 && after.StartsWith(_lang.BlockClose, StringComparison.Ordinal))
                || (_lang.Markup && after.StartsWith("</", StringComparison.Ordinal)));
        string nl = _doc.NewLine;
        if (opens && _autoIndent && closesNext)
        {
            var start = SelectionStart;
            // trim whitespace after the caret on the same line
            var end = new TextPos(_caret.Line, line.Length - after.Length);
            string inner = indent + IndentUnit;
            Replace(start, TextPos.Max(end, SelectionEnd), nl + inner + nl + indent);
            SetCaret(new TextPos(start.Line + 1, inner.Length), false);
            return;
        }

        InsertText(nl + indent + (opens && _autoIndent ? IndentUnit : ""));
    }

    private void Backspace(bool word)
    {
        if (_readOnly)
        {
            return;
        }

        if (HasSelection)
        {
            InsertText("");
            return;
        }

        if (_caret == default)
        {
            return;
        }

        var start = word
            ? WordLeft(_caret)
            : _caret.Col > 0 ? new TextPos(_caret.Line, _caret.Col - 1) : new TextPos(_caret.Line - 1, _doc[_caret.Line - 1].Length);
        string line = _doc[_caret.Line];
        if (!word && _caret.Col > 0)
        {
            // smart unindent inside leading spaces
            string lead = LeadingWhitespace(line);
            if (_insertSpaces && _caret.Col <= lead.Length && lead.All(c => c == ' '))
            {
                int to = (_caret.Col - 1) / _tabSize * _tabSize;
                start = new TextPos(_caret.Line, to);
            }
            // delete an auto-closed pair together
            else if (_caret.Col < line.Length
                && _autoClose
                && _lang.AutoClosePairs.Any(p => p[0] == line[_caret.Col - 1] && p[1] == line[_caret.Col]))
            {
                Replace(start, new TextPos(_caret.Line, _caret.Col + 1), "");
                return;
            }
        }

        Replace(start, _caret, "");
    }

    private void DeleteForward(bool word)
    {
        if (_readOnly)
        {
            return;
        }

        if (HasSelection)
        {
            InsertText("");
            return;
        }

        var end = word ? WordRight(_caret) : _caret.Col < _doc[_caret.Line].Length ? new TextPos(_caret.Line, _caret.Col + 1)
            : _caret.Line + 1 < _doc.LineCount ? new TextPos(_caret.Line + 1, 0) : _caret;
        if (end != _caret)
        {
            Replace(_caret, end, "");
        }
    }

    private void TypeChar(char c)
    {
        if (_readOnly)
        {
            return;
        }

        string line = _doc[_caret.Line];
        char next = _caret.Col < line.Length ? line[_caret.Col] : '\0';

        // over-type a closing char that was auto-inserted
        if (!HasSelection && _autoClose && next == c && _lang.AutoClosePairs.Any(p => p.Length == 2 && p[1] == c))
        {
            SetCaret(new TextPos(_caret.Line, _caret.Col + 1), false);
            return;
        }

        var pair = _autoClose ? _lang.AutoClosePairs.FirstOrDefault(p => p.Length == 2 && p[0] == c) : null;
        if (pair != null)
        {
            if (HasSelection)
            {
                var s = SelectionStart;
                var e = SelectionEnd;
                var text = SelectedText;
                _doc.BreakUndoGroup();
                Replace(s, e, c + text + pair[1]);
                Select(new TextPos(s.Line, s.Col + 1), CodeDocument.EndOf(new TextPos(s.Line, s.Col + 1), text));
                return;
            }

            bool quote = pair[0] == pair[1];
            char prev = _caret.Col > 0 ? line[_caret.Col - 1] : '\0';
            bool ok = (next == '\0' || char.IsWhiteSpace(next) || ")]};,>".Contains(next))
                && !(quote && (char.IsLetterOrDigit(prev) || prev == c));
            if (ok)
            {
                Replace(_caret, _caret, c.ToString() + pair[1], mergeable: false);
                SetCaret(new TextPos(_caret.Line, _caret.Col - 1), false);
                return;
            }
        }

        if (_overwrite && !HasSelection && next != '\0')
        {
            Replace(_caret, new TextPos(_caret.Line, _caret.Col + 1), c.ToString(), mergeable: true);
            return;
        }

        InsertText(c.ToString(), mergeable: true);

        // auto-outdent a closing brace typed on an otherwise blank line
        if (_autoIndent && _lang.BlockClose.Length == 1 && c == _lang.BlockClose[0])
        {
            string l = _doc[_caret.Line];
            if (l.Trim() == c.ToString() && _caret.Line > 0)
            {
                string target = MatchingIndentFor(_caret.Line);
                if (target != LeadingWhitespace(l))
                {
                    _doc.BreakUndoGroup();
                    Replace(new TextPos(_caret.Line, 0), new TextPos(_caret.Line, l.Length), target + c);
                }
            }
        }

        if (_autoComplete)
        {
            if (IsIdentifierChar(c))
            {
                ShowOrRefreshCompletion(false);
            }
            else
            {
                HideCompletion();
            }
        }
    }

    private string MatchingIndentFor(int line)
    {
        int depth = 0;
        for (int i = line - 1; i >= 0 && i > line - 2000; i--)
        {
            var toks = Tokens(i);
            var l = _doc[i];
            for (int t = toks.Count - 1; t >= 0; t--)
            {
                if (toks[t].Kind != TokenKind.Punctuation)
                {
                    continue;
                }

                char ch = l[toks[t].Start];
                if (ch == _lang.BlockClose[0])
                {
                    depth++;
                }
                else if (_lang.BlockOpen.Length > 0 && ch == _lang.BlockOpen[0])
                {
                    if (depth == 0)
                    {
                        return LeadingWhitespace(l);
                    }

                    depth--;
                }
            }
        }

        return "";
    }

    #endregion

    #region Navigation

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    private TextPos WordLeft(TextPos p)
    {
        if (p.Col == 0)
        {
            return p.Line > 0 ? new TextPos(p.Line - 1, _doc[p.Line - 1].Length) : p;
        }

        string l = _doc[p.Line];
        int i = p.Col;
        while (i > 0 && char.IsWhiteSpace(l[i - 1]))
        {
            i--;
        }

        if (i > 0 && IsWordChar(l[i - 1]))
        {
            while (i > 0 && IsWordChar(l[i - 1]))
            {
                i--;
            }
        }
        else if (i > 0)
        {
            while (i > 0 && !IsWordChar(l[i - 1]) && !char.IsWhiteSpace(l[i - 1]))
            {
                i--;
            }
        }

        return new TextPos(p.Line, i);
    }

    private TextPos WordRight(TextPos p)
    {
        string l = _doc[p.Line];
        if (p.Col >= l.Length)
        {
            return p.Line + 1 < _doc.LineCount ? new TextPos(p.Line + 1, 0) : p;
        }

        int i = p.Col;
        if (IsWordChar(l[i]))
        {
            while (i < l.Length && IsWordChar(l[i]))
            {
                i++;
            }
        }
        else if (!char.IsWhiteSpace(l[i]))
        {
            while (i < l.Length && !IsWordChar(l[i]) && !char.IsWhiteSpace(l[i]))
            {
                i++;
            }
        }

        while (i < l.Length && char.IsWhiteSpace(l[i]))
        {
            i++;
        }

        return new TextPos(p.Line, i);
    }

    private (TextPos, TextPos) WordAt(TextPos p)
    {
        string l = _doc[p.Line];
        int s = Math.Min(p.Col, l.Length);
        int e = s;
        // the caret right after a word (also at the end of the line) means that word
        if ((s >= l.Length || !IsWordChar(l[s])) && s > 0 && IsWordChar(l[s - 1]))
        {
            s--;
            e = s;
        }

        if (s < l.Length && IsWordChar(l[s]))
        {
            while (s > 0 && IsWordChar(l[s - 1]))
            {
                s--;
            }

            while (e < l.Length && IsWordChar(l[e]))
            {
                e++;
            }
        }
        else if (e < l.Length)
        {
            e++;
        }

        return (new TextPos(p.Line, s), new TextPos(p.Line, e));
    }

    private void MoveVertical(int lines, bool select)
    {
        // by visual rows (wrapped continuations, folds skipped), keeping the column the caret started from
        int r = RowOf(_caret);
        var row = RowAt(r);
        string text = _doc[row.Line];
        if (_desiredVCol < 0)
        {
            _desiredVCol = (int)Math.Round((RowX(row, text, Math.Clamp(_caret.Col, row.Start, row.End)) - TextLeft + _scrollX) / _charW);
        }

        int targetRow = Math.Clamp(r + lines, 0, RowCount - 1);
        TextPos target;
        if (targetRow == r)
        {
            target = lines < 0
                ? new TextPos(row.Line, row.Start)
                : (row.Last && row.Line == _doc.LineCount - 1 ? _doc.End : new TextPos(row.Line, row.End));
        }
        else
        {
            var tr = RowAt(targetRow);
            target = new TextPos(tr.Line, ColOnRow(tr, _doc[tr.Line], TextLeft - _scrollX + _desiredVCol * _charW));
        }

        SetCaret(target, select, keepDesired: true);
    }

    #endregion

    #region Keyboard

    protected override bool IsInputKey(Keys keyData)
    {
        var k = keyData & Keys.KeyCode;
        return k is Keys.Left
            or Keys.Right
            or Keys.Up
            or Keys.Down
            or Keys.Tab
            or Keys.Enter
            or Keys.Home
            or Keys.End
            or Keys.PageUp
            or Keys.PageDown
            or Keys.Escape
               || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        if (_completion is { Visible: true })
        {
            switch (e.KeyCode)
            {
                case Keys.Up:
                    _completion.MoveSelection(-1);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.Down:
                    _completion.MoveSelection(1);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.PageUp:
                    _completion.MoveSelection(-_completion.PageSize);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.PageDown:
                    _completion.MoveSelection(_completion.PageSize);
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.Enter:
                case Keys.Tab:
                    CommitCompletion();
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                case Keys.Escape:
                    HideCompletion();
                    e.Handled = e.SuppressKeyPress = true;
                    return;
            }
        }

        if (e.Control && e.KeyCode == Keys.Space)
        {
            ShowCompletion();
            e.Handled = e.SuppressKeyPress = true;
            return;
        }

        bool shift = e.Shift;
        bool ctrl = e.Control;
        bool alt = e.Alt;
        bool handled = true;
        if (FoldAndCaretKeys(e))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Left:
                if (!shift && HasSelection && !ctrl)
                {
                    SetCaret(SelectionStart, false);
                }
                else
                {
                    SetCaret(
                        ctrl
                            ? WordLeft(_caret)
                            : _caret.Col > 0
                                ? new TextPos(_caret.Line, _caret.Col - 1)
                                : _caret.Line > 0 ? new TextPos(_caret.Line - 1, _doc[_caret.Line - 1].Length) : _caret,
                        shift);
                }

                break;
            case Keys.Right:
                if (!shift && HasSelection && !ctrl)
                {
                    SetCaret(SelectionEnd, false);
                }
                else
                {
                    SetCaret(
                        ctrl
                            ? WordRight(_caret)
                            : _caret.Col < _doc[_caret.Line].Length
                                ? new TextPos(_caret.Line, _caret.Col + 1)
                                : _caret.Line + 1 < _doc.LineCount ? new TextPos(_caret.Line + 1, 0) : _caret,
                        shift);
                }

                break;
            case Keys.Up when alt:
                MoveLines(-1);
                break;
            case Keys.Down when alt:
                MoveLines(1);
                break;
            case Keys.Up when ctrl:
                _topRow = Math.Max(0, _topRow - 1);
                UpdateScrollBars();
                UpdateCaret();
                Invalidate();
                break;
            case Keys.Down when ctrl:
                _topRow = Math.Min(_vbar.MaxValue, _topRow + 1);
                UpdateScrollBars();
                UpdateCaret();
                Invalidate();
                break;
            case Keys.Up:
                MoveVertical(-1, shift);
                break;
            case Keys.Down:
                MoveVertical(1, shift);
                break;
            case Keys.PageUp:
                MoveVertical(-VisibleLines + 1, shift);
                break;
            case Keys.PageDown:
                MoveVertical(VisibleLines - 1, shift);
                break;
            case Keys.Home when ctrl:
                SetCaret(default, shift);
                break;
            case Keys.End when ctrl:
                SetCaret(_doc.End, shift);
                break;
            case Keys.Home:
                {
                    int first = LeadingWhitespace(_doc[_caret.Line]).Length;
                    SetCaret(new TextPos(_caret.Line, _caret.Col == first ? 0 : first), shift);
                    break;
                }

            case Keys.End:
                SetCaret(new TextPos(_caret.Line, _doc[_caret.Line].Length), shift);
                break;
            case Keys.Back:
                Backspace(ctrl);
                if (_completion is { Visible: true })
                {
                    ShowOrRefreshCompletion(false);
                }

                break;
            case Keys.Delete when shift:
                Cut();
                break;
            case Keys.Delete:
                DeleteForward(ctrl);
                break;
            case Keys.Insert when ctrl:
                Copy();
                break;
            case Keys.Insert when shift:
                Paste();
                break;
            case Keys.Insert:
                OverwriteMode = !_overwrite;
                break;
            case Keys.Enter when ctrl && shift:
                {
                    if (_readOnly)
                    {
                        break;
                    }

                    string indent = LeadingWhitespace(_doc[_caret.Line]);
                    var p = new TextPos(_caret.Line, 0);
                    Replace(p, p, indent + _doc.NewLine);
                    SetCaret(new TextPos(p.Line, indent.Length), false);
                    break;
                }

            case Keys.Enter when ctrl:
                SetCaret(new TextPos(_caret.Line, _doc[_caret.Line].Length), false);
                NewLine();
                break;
            case Keys.Enter:
                NewLine();
                break;
            case Keys.Tab when !ctrl:
                if (_readOnly)
                {
                    break;
                }

                if (shift || (HasSelection && _caret.Line != _anchor.Line))
                {
                    IndentSelection(shift);
                }
                else
                {
                    string unit = _insertSpaces ? new string(' ', _tabSize - VCol(_doc[_caret.Line], _caret.Col) % _tabSize) : "\t";
                    _doc.BreakUndoGroup();
                    InsertText(unit);
                }

                break;
            case Keys.Escape:
                if (_findBar is { Visible: true })
                {
                    CloseFind();
                }
                else if (HasSelection)
                {
                    SetCaret(_caret, false);
                }
                else
                {
                    handled = false;
                }

                break;
            case Keys.A when ctrl:
                SelectAll();
                break;
            case Keys.C when ctrl:
                Copy();
                break;
            case Keys.X when ctrl:
                Cut();
                break;
            case Keys.V when ctrl:
                Paste();
                break;
            case Keys.Z when ctrl && shift:
                Redo();
                break;
            case Keys.Z when ctrl:
                Undo();
                break;
            case Keys.Y when ctrl:
                Redo();
                break;
            case Keys.D when ctrl:
                if (!_readOnly)
                {
                    DuplicateLines();
                }

                break;
            case Keys.K when ctrl && shift:
                if (!_readOnly)
                {
                    var (f, l) = SelectedLines();
                    DeleteLines(f, l);
                }

                break;
            case Keys.L when ctrl:
                {
                    var (f, l) = SelectedLines();
                    Select(new TextPos(f, 0), l + 1 < _doc.LineCount ? new TextPos(l + 1, 0) : new TextPos(l, _doc[l].Length));
                    break;
                }

            case Keys.OemQuestion when ctrl:
                ToggleComment();
                break;
            case Keys.Divide when ctrl:
                ToggleComment();
                break;
            case Keys.F when ctrl && alt:
            case Keys.F when shift && alt:
                FormatDocument();
                break;
            case Keys.F when ctrl:
                ShowFind(false);
                break;
            case Keys.H when ctrl:
                ShowFind(true);
                break;
            case Keys.G when ctrl:
                ShowGoTo();
                break;
            case Keys.F3:
                FindNext(!shift);
                break;
            case Keys.D0 when ctrl:
                Zoom = 1f;
                break;
            case Keys.Oemplus when ctrl:
                Zoom += 0.1f;
                break;
            case Keys.OemMinus when ctrl:
                Zoom -= 0.1f;
                break;
            default:
                handled = false;
                break;
        }

        if (handled)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e.Handled || char.IsControl(e.KeyChar))
        {
            return;
        }

        if ((ModifierKeys & (Keys.Control | Keys.Alt)) == Keys.Control)
        {
            return;
        }

        if (_extra.Count > 0)
        {
            string s = e.KeyChar.ToString();
            EditAll((c, a) => (TextPos.Min(c, a), TextPos.Max(c, a), s, 0));
            e.Handled = true;
            return;
        }

        TypeChar(e.KeyChar);
        e.Handled = true;
    }

    #endregion

    #region Mouse

    private bool InGutter(Point p) => p.X < GutterWidth;

    private int _hotFoldLine = -1;

    /// <summary>
    /// The fold header whose gutter marker is under the point (-1 = none).
    /// </summary>
    private int FoldMarkerAt(Point p)
    {
        if (!_folding || p.X < GutterWidth - S(4) - FoldColumnWidth || p.X >= GutterWidth - S(2))
        {
            return -1;
        }

        int r = _topRow + (int)Math.Floor(p.Y / (double)_lineH);
        if (r < 0 || r >= RowCount)
        {
            return -1;
        }

        var row = RowAt(r);
        if (row.Start != 0)
        {
            return -1;
        }

        return _foldRanges.Any(f => f.Start == row.Line) ? row.Line : -1;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (MinimapBounds.Contains(e.Location))
        {
            _minimapDragging = true;
            Capture = true;
            MinimapScrollTo(e.Y);
            return;
        }

        int marker = FoldMarkerAt(e.Location);
        if (marker >= 0)
        {
            ToggleFold(marker);
            return;
        }

        var badge = _foldBadges.FirstOrDefault(b => b.Bounds.Contains(e.Location));
        if (badge.Bounds.Width > 0)
        {
            foreach (var f in _collapsed.Where(f => f.Start == badge.Line).ToList())
            {
                Expand(f);
            }

            return;
        }

        var pos = ClientToPos(e.Location);
        var mods = ModifierKeys;
        if (_multiCaret && !InGutter(e.Location))
        {
            if (mods.HasFlag(Keys.Control) && mods.HasFlag(Keys.Alt))
            {
                _doc.BreakUndoGroup();
                AddCaret(pos);
                return;
            }

            if (mods.HasFlag(Keys.Alt) && !mods.HasFlag(Keys.Control))
            {
                // Alt+drag: a column (box) selection, one caret per line
                _columnSelecting = true;
                _columnStart = pos;
                _columnStartV = Math.Max(0, (int)Math.Round((e.X - TextLeft + _scrollX) / _charW));
                Capture = true;
                UpdateColumnSelection(e.Location);
                return;
            }
        }

        ClearSecondaryCarets();
        long now = Environment.TickCount64;
        bool near = Math.Abs(e.X - _lastClickPos.X) <= SystemInformation.DoubleClickSize.Width
            && Math.Abs(e.Y - _lastClickPos.Y) <= SystemInformation.DoubleClickSize.Height;
        _clickCount = now - _lastClickTicks <= SystemInformation.DoubleClickTime && near ? _clickCount + 1 : 1;
        _lastClickTicks = now;
        _lastClickPos = e.Location;
        _doc.BreakUndoGroup();

        if (InGutter(e.Location))
        {
            _selectingLines = true;
            if (mods.HasFlag(Keys.Shift))
            {
                _anchor = new TextPos(Math.Min(_anchor.Line, pos.Line), 0);
            }
            else
            {
                _anchor = new TextPos(pos.Line, 0);
            }

            SetCaret(pos.Line + 1 < _doc.LineCount ? new TextPos(pos.Line + 1, 0) : new TextPos(pos.Line, _doc[pos.Line].Length), true);
            return;
        }

        if (_clickCount == 2)
        {
            var (s, en) = WordAt(pos);
            Select(s, en);
            return;
        }

        if (_clickCount >= 3)
        {
            Select(
                new TextPos(pos.Line, 0),
                pos.Line + 1 < _doc.LineCount ? new TextPos(pos.Line + 1, 0) : new TextPos(pos.Line, _doc[pos.Line].Length));
            _clickCount = 0;
            return;
        }

        _dragging = true;
        SetCaret(pos, mods.HasFlag(Keys.Shift));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_minimapDragging)
        {
            MinimapScrollTo(e.Y);
            return;
        }

        int hot = FoldMarkerAt(e.Location);
        if (hot != _hotFoldLine)
        {
            _hotFoldLine = hot;
            Invalidate(new Rectangle(0, 0, GutterWidth, Height));
        }

        bool overBadge = _foldBadges.Any(b => b.Bounds.Contains(e.Location));
        Cursor = InGutter(e.Location) || MinimapBounds.Contains(e.Location) || overBadge ? Cursors.Arrow : Cursors.IBeam;
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var ta = TextArea;
        if (_columnSelecting)
        {
            UpdateColumnSelection(new Point(e.X, Math.Clamp(e.Y, 0, ta.Bottom - 1)));
            return;
        }

        if (!_dragging && !_selectingLines)
        {
            return;
        }

        // auto-scroll while dragging outside the text area
        if (e.Y < 0)
        {
            _topRow = Math.Max(0, _topRow - 1);
        }
        else if (e.Y > ta.Bottom)
        {
            _topRow = Math.Min(_vbar.MaxValue, _topRow + 1);
        }

        var pos = ClientToPos(new Point(e.X, Math.Clamp(e.Y, 0, ta.Bottom - 1)));
        if (_selectingLines)
        {
            if (pos.Line >= _anchor.Line)
            {
                SetCaret(pos.Line + 1 < _doc.LineCount ? new TextPos(pos.Line + 1, 0) : new TextPos(pos.Line, _doc[pos.Line].Length), true);
            }
            else
            {
                SetCaret(new TextPos(pos.Line, 0), true);
            }
        }
        else
        {
            SetCaret(pos, true);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        // SpellingMouseUp(e); // TODO: restore spelling partial
        if (_minimapDragging || _columnSelecting)
        {
            Capture = false;
            Invalidate();
        }

        _dragging = _selectingLines = _minimapDragging = _columnSelecting = false;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hotFoldLine >= 0)
        {
            _hotFoldLine = -1;
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (ModifierKeys.HasFlag(Keys.Control))
        {
            Zoom += e.Delta > 0 ? 0.1f : -0.1f;
            return;
        }

        if (ModifierKeys.HasFlag(Keys.Shift))
        {
            if (!_wordWrap)
            {
                _scrollX = Math.Clamp(_scrollX - Math.Sign(e.Delta) * (int)(_charW * 8), 0, Math.Max(0, _hbar.MaxValue));
            }
        }
        else
        {
            _topRow = Math.Clamp(_topRow - Math.Sign(e.Delta) * SystemInformation.MouseWheelScrollLines, 0, _vbar.MaxValue);
        }

        UpdateScrollBars();
        UpdateCaret();
        Invalidate();
    }

    #endregion

    #region Painting

    protected override void OnThemeChanged()
    {
        RecreateCaret();
        base.OnThemeChanged();
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Default;
        var back = BackC;
        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        int gw = GutterWidth;
        var ta = TextArea;
        using (var b = new SolidBrush(_gutterBack.Or(back)))
        {
            g.FillRectangle(b, 0, 0, gw, Height);
        }

        if (_foldsDirty && _folding)
        {
            HookFoldIdle(); // fold markers refresh when the editor goes idle (no timers)
        }

        _foldBadges.Clear();

        int rowCount = RowCount;
        int firstRow = Math.Clamp(_topRow, 0, Math.Max(0, rowCount - 1));
        int lastRow = Math.Min(rowCount - 1, _topRow + VisibleLines + 1);
        var sels = Selections;
        var selS = SelectionStart;
        var selE = SelectionEnd;
        var selColor = _selection.Or(Focused ? ColorUtil.WithAlpha(t.Selection, 110) : ColorUtil.WithAlpha(t.TextMuted, 60));
        var flags = TextFormatFlags.NoPadding
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.SingleLine
            | TextFormatFlags.PreserveGraphicsClipping;

        // selection-word and find highlights
        Regex? wordRx = null;
        if (_matchSelection && HasSelection && selS.Line == selE.Line && _extra.Count == 0)
        {
            var w = SelectedText;
            if (w.Length is > 0 and < 100 && w.All(IsWordChar))
            {
                wordRx = new Regex(@"\b" + Regex.Escape(w) + @"\b");
            }
        }

        var findRx = _findBar is { Visible: true } ? _highlightRegex : null;
        var bracketPair = _matchBrackets && Focused && _extra.Count == 0 ? FindBracketPair() : null;
        var caretColor = _caretColor.Or(t.IsDark ? Color.White : Color.Black);

        var state = g.Save();
        g.SetClip(Rectangle.FromLTRB(gw, 0, ta.Right, ta.Bottom));
        int tokLine = -1;
        List<Token> toks = [];
        for (int row = firstRow; row <= lastRow; row++)
        {
            var rw = RowAt(row);
            int line = rw.Line;
            int y = (row - _topRow) * _lineH;
            string text = _doc[line];
            if (line != tokLine)
            {
                toks = text.Length > 0 ? Tokens(line) : [];
                tokLine = line;
            }

            if (_highlightLine && line == _caret.Line && !HasSelection && _extra.Count == 0)
            {
                using (var b = new SolidBrush(_currentLine.Or(ColorUtil.WithAlpha(t.Text, Focused ? 14 : 7))))
                {
                    g.FillRectangle(b, gw, y, ta.Right - gw, _lineH);
                }
            }

            float X(int col) => RowX(rw, text, col);
            void Span(Color color, int a, int bcol, bool lineBreak = false)
            {
                int s = Math.Max(a, rw.Start);
                int en = Math.Min(bcol, rw.End);
                if (en < s)
                {
                    return;
                }

                float x2 = X(en) + (lineBreak && rw.Last ? _charW * 0.6f : 0);
                FillSpan(g, color, X(s), x2, y);
            }

            if (findRx != null)
            {
                foreach (Match m in findRx.Matches(text))
                {
                    if (m.Length > 0)
                    {
                        Span(_findMatch.Or(ColorUtil.WithAlpha(t.Warning, 90)), m.Index, m.Index + m.Length);
                    }
                }
            }

            if (wordRx != null)
            {
                foreach (Match m in wordRx.Matches(text))
                {
                    if (!(line == selS.Line && m.Index == selS.Col))
                    {
                        Span(_selMatch.Or(ColorUtil.WithAlpha(t.Accent, 45)), m.Index, m.Index + m.Length);
                    }
                }
            }

            foreach (var sel in sels)
            {
                if (sel.IsEmpty || line < sel.Start.Line || line > sel.End.Line)
                {
                    continue;
                }

                int a = line == sel.Start.Line ? sel.Start.Col : 0;
                int bcol = line == sel.End.Line ? sel.End.Col : text.Length;
                Span(selColor, a, bcol, lineBreak: line < sel.End.Line);
            }

            if (bracketPair is { } bp)
            {
                foreach (var p in new[] { bp.Item1, bp.Item2 })
                {
                    if (p.Line == line && p.Col >= rw.Start && p.Col < rw.End)
                    {
                        using var bb = new SolidBrush(_bracket.Or(ColorUtil.WithAlpha(t.Accent, 70)));
                        g.FillRectangle(bb, X(p.Col), y + 1, _charW, _lineH - 2);
                    }
                }
            }

            if (_showIndentGuides && text.Length > 0 && rw.Start == 0)
            {
                int lead = VCol(text, LeadingWhitespace(text).Length);
                using var gp = new Pen(_indentGuide.Or(ColorUtil.WithAlpha(t.Text, 28)));
                for (int v = _tabSize; v < lead; v += _tabSize)
                {
                    float gx = TextLeft + v * _charW - _scrollX;
                    g.DrawLine(gp, gx, y, gx, y + _lineH);
                }
            }

            DrawLineText(g, rw, text, y, flags, toks);
            // PaintSpelling(g, rw, text, y); // TODO: restore spelling partial

            if (_showWhitespace)
            {
                var wc = _whitespace.Or(ColorUtil.WithAlpha(t.TextMuted, 90));
                using var wb = new SolidBrush(wc);
                for (int i = rw.Start; i < rw.End; i++)
                {
                    if (text[i] == ' ')
                    {
                        g.FillRectangle(wb, X(i) + _charW / 2 - 1, y + _lineH / 2 - 1, 2, 2);
                    }
                    else if (text[i] == '\t')
                    {
                        using (var wp = new Pen(wc))
                        {
                            g.DrawLine(wp, X(i) + 2, y + _lineH / 2, X(i + 1) - 3, y + _lineH / 2);
                        }
                    }
                }
            }

            if (!rw.Last && _wordWrap)
            {
                // a quiet wrap mark at the row end
                using var wp = new Pen(ColorUtil.WithAlpha(t.TextMuted, 110));
                float wx = ta.Right - S(10);
                g.DrawLine(wp, wx, y + _lineH / 2f, wx + S(5), y + _lineH / 2f);
            }

            if (rw.Last && _collapsed.Count > 0 && IsFolded(line))
            {
                PaintFoldBadge(g, t, line, X(text.Length), y);
            }

            // secondary carets (the main caret is the system caret)
            if (_extra.Count > 0)
            {
                using (var cb = new SolidBrush(caretColor))
                {
                    foreach (var (ec, _) in _extra)
                    {
                        if (ec.Line == line && RowOf(ec) == row)
                        {
                            g.FillRectangle(cb, X(ec.Col), y, Math.Max(2, S(2)), _lineH);
                        }
                    }
                }
            }
        }

        g.Restore(state);

        // gutter: line numbers on each line's first row, fold markers on headers
        if (_showLineNumbers || _folding)
        {
            var numColor = _lineNumber.Or(ColorUtil.WithAlpha(t.TextMuted, 170));
            var curColor = _lineNumberCurrent.Or(t.Text);
            var headers = _folding ? _foldRanges.Select(f => f.Start).ToHashSet() : null;
            for (int row = firstRow; row <= lastRow; row++)
            {
                var rw = RowAt(row);
                if (rw.Start != 0)
                {
                    continue;
                }

                int y = (row - _topRow) * _lineH;
                if (_showLineNumbers)
                {
                    var r = new Rectangle(0, y, gw - S(14) - FoldColumnWidth, _lineH);
                    TextRenderer.DrawText(g, (rw.Line + 1).ToString(CultureInfo.InvariantCulture), _renderFont, r, rw.Line == _caret.Line
                        ? curColor
                        : numColor,
                        flags | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }

                if (headers != null && headers.Contains(rw.Line))
                {
                    PaintFoldMarker(g, t, rw.Line, y, rw.Line == _hotFoldLine);
                }
            }
        }

        PaintMinimap(g, t, back);
        if (_hbar.Visible)
        {
            using (var b = new SolidBrush(back))
            {
                g.FillRectangle(b, Width - BarSize, Height - BarSize, BarSize, BarSize);
            }
        }

        if (DesignMode && _doc.LineCount == 1 && _doc[0].Length == 0)
        {
            TextRenderer.DrawText(
                g,
                $"XCodeEditor · {_lang.Name}",
                Font,
                ta,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void FillSpan(Graphics g, Color c, float x1, float x2, int y)
    {
        if (x2 <= x1)
        {
            return;
        }

        using var b = new SolidBrush(c);
        g.FillRectangle(b, x1, y, x2 - x1, _lineH);
    }

    private void DrawLineText(Graphics g, Row rw, string text, int y, TextFormatFlags flags, List<Token> tokens)
    {
        if (text.Length == 0 || rw.End <= rw.Start)
        {
            return;
        }

        int pos = 0;
        void Draw(int start, int end, TokenKind kind)
        {
            start = Math.Max(start, rw.Start);
            end = Math.Min(end, rw.End);
            if (end <= start)
            {
                return;
            }

            var seg = text.AsSpan(start, end - start);
            float x = RowX(rw, text, start);
            if (x > Width)
            {
                return;
            }

            int vStart = VCol(text, start);
            string s = seg.Contains('\t') ? ExpandTabs(seg.ToString(), vStart) : seg.ToString();
            if (x + s.Length * _charW < GutterWidth)
            {
                return;
            }

            TextRenderer.DrawText(g, s, _renderFont, new Point((int)Math.Round(x), y + 1), TokenColor(kind), flags);
        }

        foreach (var tk in tokens)
        {
            if (tk.Start > pos)
            {
                Draw(pos, tk.Start, TokenKind.Text);
            }

            Draw(tk.Start, Math.Min(text.Length, tk.Start + tk.Length), tk.Kind);
            pos = Math.Max(pos, tk.Start + tk.Length);
        }

        if (pos < text.Length)
        {
            Draw(pos, text.Length, TokenKind.Text);
        }
    }

    private string ExpandTabs(string s, int vStart)
    {
        var sb = new StringBuilder();
        int v = vStart;
        foreach (char c in s)
        {
            if (c == '\t')
            {
                int next = (v / _tabSize + 1) * _tabSize;
                sb.Append(' ', next - v);
                v = next;
            }
            else
            {
                sb.Append(c);
                v++;
            }
        }

        return sb.ToString();
    }

    private bool IsCodeBracket(int line, int col, List<Token> toks) =>
        toks.Any(t => t.Kind == TokenKind.Punctuation && t.Start == col);

    private (TextPos, TextPos)? FindBracketPair()
    {
        const string open = "([{";
        const string close = ")]}";
        string text = _doc[_caret.Line];
        var toks = Tokens(_caret.Line);
        foreach (int col in new[] { _caret.Col - 1, _caret.Col })
        {
            if (col < 0 || col >= text.Length || !IsCodeBracket(_caret.Line, col, toks))
            {
                continue;
            }

            char c = text[col];
            int oi = open.IndexOf(c);
            int ci = close.IndexOf(c);
            if (oi < 0 && ci < 0)
            {
                continue;
            }

            bool forward = oi >= 0;
            char me = c;
            char other = forward ? close[oi] : open[ci];
            int depth = 0;
            for (int l = _caret.Line; forward
                ? l < Math.Min(_doc.LineCount, _caret.Line + 3000)
                : l >= Math.Max(0, _caret.Line - 3000); l += forward ? 1 : -1)
            {
                string lt = _doc[l];
                var lts = l == _caret.Line ? toks : Tokens(l);
                var puncts = lts.Where(t => t.Kind == TokenKind.Punctuation).Select(t => t.Start);
                var ordered = forward ? puncts.OrderBy(x => x) : puncts.OrderByDescending(x => x);
                foreach (int p in ordered)
                {
                    if (l == _caret.Line && (forward ? p <= col : p >= col))
                    {
                        continue;
                    }

                    if (lt[p] == me)
                    {
                        depth++;
                    }
                    else if (lt[p] == other)
                    {
                        if (depth == 0)
                        {
                            return (new TextPos(_caret.Line, col), new TextPos(l, p));
                        }

                        depth--;
                    }
                }
            }
        }

        return null;
    }

    #endregion

    #region Find / replace

    /// <summary>
    /// Builds the search regex used by find, replace and highlighting.
    /// </summary>
    public static Regex? BuildSearch(string query, bool matchCase, bool wholeWord, bool useRegex)
    {
        if (string.IsNullOrEmpty(query))
        {
            return null;
        }

        string pattern = useRegex ? query : Regex.Escape(query);
        if (wholeWord)
        {
            pattern = @"\b" + pattern + @"\b";
        }

        try
        {
            return new Regex(pattern, matchCase ? RegexOptions.None : RegexOptions.IgnoreCase);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private string _lastQuery = "";
    private bool _lastCase;
    private bool _lastWord;
    private bool _lastRegex;

    internal void SetSearch(string query, bool matchCase, bool wholeWord, bool useRegex)
    {
        _lastQuery = query;
        _lastCase = matchCase;
        _lastWord = wholeWord;
        _lastRegex = useRegex;
        _highlightRegex = BuildSearch(query, matchCase, wholeWord, useRegex);
        Invalidate();
    }

    internal int CountMatches()
    {
        if (_highlightRegex == null)
        {
            return 0;
        }

        int n = 0;
        for (int i = 0; i < _doc.LineCount && n < 100000; i++)
        {
            n += _highlightRegex.Matches(_doc[i]).Count;
        }

        return n;
    }

    /// <summary>
    /// Selects the next (or previous) match of the last search, wrapping around.
    /// </summary>
    public bool FindNext(bool forward = true)
    {
        var rx = BuildSearch(_lastQuery, _lastCase, _lastWord, _lastRegex);
        if (rx == null)
        {
            return false;
        }

        var from = forward ? SelectionEnd : SelectionStart;
        int count = _doc.LineCount;
        for (int k = 0; k <= count; k++)
        {
            int line = forward ? (from.Line + k) % count : ((from.Line - k) % count + count) % count;
            var matches = rx.Matches(_doc[line]).Where(m => m.Length > 0);
            Match? hit = forward
                ? matches.FirstOrDefault(m => k > 0 || m.Index >= from.Col)
                : matches.LastOrDefault(m => k > 0 || m.Index + m.Length <= from.Col);
            if (k == count && hit != null && forward && hit.Index >= from.Col)
            {
                hit = null;
            }

            if (hit != null)
            {
                Select(new TextPos(line, hit.Index), new TextPos(line, hit.Index + hit.Length));
                if (!forward)
                {
                    var a = _anchor;
                    _anchor = _caret;
                    _caret = a;
                    UpdateCaret();
                }

                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Find with explicit options (selects the match).
    /// </summary>
    public bool Find(string query, bool matchCase = false, bool wholeWord = false, bool useRegex = false, bool forward = true)
    {
        SetSearch(query, matchCase, wholeWord, useRegex);
        return FindNext(forward);
    }

    public bool ReplaceNext(string replacement)
    {
        if (_readOnly)
        {
            return false;
        }

        var rx = BuildSearch(_lastQuery, _lastCase, _lastWord, _lastRegex);
        if (rx == null)
        {
            return false;
        }

        if (HasSelection && SelectionStart.Line == SelectionEnd.Line)
        {
            var m = rx.Match(SelectedText);
            if (m.Success && m.Index == 0 && m.Length == SelectedText.Length)
            {
                _doc.BreakUndoGroup();
                InsertText(_lastRegex ? m.Result(replacement) : replacement);
            }
        }

        return FindNext(true);
    }

    public int ReplaceAll(string replacement)
    {
        if (_readOnly)
        {
            return 0;
        }

        var rx = BuildSearch(_lastQuery, _lastCase, _lastWord, _lastRegex);
        if (rx == null)
        {
            return 0;
        }

        int n = 0;
        var lines = new List<string>(_doc.LineCount);
        for (int i = 0; i < _doc.LineCount; i++)
        {
            lines.Add(rx.Replace(_doc[i], m =>
            {
                n++;
                return _lastRegex ? m.Result(replacement) : replacement;
            }));
        }

        if (n > 0)
        {
            ReplaceLines(0, _doc.LineCount - 1, lines, _doc.Clamp(_caret), _doc.Clamp(_caret));
        }

        return n;
    }

    private CodeFindBar FindBar
    {
        get
        {
            if (_findBar == null)
            {
                _findBar = new CodeFindBar(this) { Visible = false };
                Controls.Add(_findBar);
                _findBar.BringToFront();
            }

            return _findBar;
        }
    }

    public void ShowFind(bool replace)
    {
        var bar = FindBar;
        string seed = HasSelection && SelectionStart.Line == SelectionEnd.Line ? SelectedText : bar.Query;
        bar.Open(replace ? CodeFindBarMode.Replace : CodeFindBarMode.Find, seed);
        PositionFindBar();
    }

    public void ShowGoTo()
    {
        FindBar.Open(CodeFindBarMode.GoTo, (_caret.Line + 1).ToString(CultureInfo.InvariantCulture));
        PositionFindBar();
    }

    internal void CloseFind()
    {
        if (_findBar == null)
        {
            return;
        }

        _findBar.Visible = false;
        _highlightRegex = null;
        Focus();
        Invalidate();
    }

    private void PositionFindBar()
    {
        if (_findBar == null)
        {
            return;
        }

        var sz = _findBar.GetPreferredSize(Size.Empty);
        _findBar.SetBounds(Width - BarSize - sz.Width - S(8), S(4), sz.Width, sz.Height);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        PositionFindBar();
    }

    #endregion

    #region Formatting

    /// <summary>
    /// Formats the whole document: JSON pretty-print, XML re-indent, brace-language re-indent,
    /// or (for others) trailing-whitespace cleanup. One undo step.
    /// </summary>
    public bool FormatDocument()
    {
        if (_readOnly)
        {
            return false;
        }

        string? result = null;
        try
        {
            result = _lang.Formatter switch
            {
                "json" => FormatJson(_doc.Text),
                "xml" => FormatXml(_doc.Text),
                "braces" => FormatBraces(),
                _ => string.Join(_doc.NewLine, _doc.Lines.Select(l => l.TrimEnd())),
            };
        }
        catch (Exception ex) when (ex is JsonException or XmlException)
        {
            return false; // invalid document: leave it alone
        }

        if (result == null || result == _doc.Text)
        {
            return result != null;
        }

        int line = _caret.Line;
        _doc.BreakUndoGroup();
        _doc.Replace(default, _doc.End, result, _caret, _anchor);
        _caret = _anchor = _doc.Clamp(new TextPos(line, LeadingWhitespace(_doc[Math.Min(line, _doc.LineCount - 1)]).Length));
        AfterEdit();
        return true;
    }

    private string FormatJson(string text)
    {
        using var doc = JsonDocument.Parse(text, new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        });
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions
        {
            Indented = true,
            IndentCharacter = _insertSpaces ? ' ' : '\t',
            IndentSize = _insertSpaces ? _tabSize : 1,
            NewLine = _doc.NewLine,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }))
        {
            doc.WriteTo(w);
        }

        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private string FormatXml(string text)
    {
        var x = XDocument.Parse(text, LoadOptions.None);
        var settings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = IndentUnit,
            NewLineChars = _doc.NewLine,
            OmitXmlDeclaration = x.Declaration == null,
            Encoding = new UTF8Encoding(false),
        };
        var sb = new StringBuilder();
        using (var w = XmlWriter.Create(sb, settings))
        {
            x.Save(w);
        }

        string result = sb.ToString();
        // XmlWriter reports utf-16 for a StringBuilder; keep the original declaration's encoding text
        if (x.Declaration != null)
        {
            result = Regex.Replace(result, @"^<\?xml[^>]*\?>", x.Declaration.ToString());
        }

        return result;
    }

    private string FormatBraces()
    {
        const string opens = "{[(";
        const string closes = "}])";
        var output = new List<string>(_doc.LineCount);
        int level = 0;
        for (int i = 0; i < _doc.LineCount; i++)
        {
            string line = _doc[i];
            int startState = StartState(i);
            if (startState != 0)
            {
                output.Add(line.TrimEnd()); // inside a block comment / multi-line string: keep as is
                var t0 = new List<Token>();
                _hl.Tokenize(line, startState, t0);
                level = Math.Max(0, level + Delta(line, t0));
                continue;
            }

            string trimmed = line.Trim();
            var toks = new List<Token>();
            _hl.Tokenize(line, 0, toks);
            int lead = 0;
            int firstNonWs = line.Length - line.TrimStart().Length;
            foreach (var tk in toks.Where(t => t.Kind == TokenKind.Punctuation).OrderBy(t => t.Start))
            {
                if (tk.Start != firstNonWs + lead)
                {
                    break;
                }

                if (closes.Contains(line[tk.Start]))
                {
                    lead++;
                }
                else
                {
                    break;
                }
            }

            bool directive = toks.Count > 0 && toks[0].Kind == TokenKind.Preprocessor && toks[0].Start == firstNonWs;
            int indentLevel = Math.Max(0, level - lead);
            output.Add(trimmed.Length == 0
                ? ""
                : directive && trimmed.StartsWith('#') && _lang.Name is "C" or "C++" ? trimmed : Repeat(IndentUnit, indentLevel) + trimmed);
            level = Math.Max(0, level + Delta(line, toks));
        }

        return string.Join(_doc.NewLine, output);

        static int Delta(string line, List<Token> toks)
        {
            int d = 0;
            foreach (var tk in toks)
            {
                if (tk.Kind != TokenKind.Punctuation)
                {
                    continue;
                }

                char c = line[tk.Start];
                if (opens.Contains(c))
                {
                    d++;
                }
                else if (closes.Contains(c))
                {
                    d--;
                }
            }

            return d;
        }

        static string Repeat(string s, int n) => n <= 0 ? "" : string.Concat(Enumerable.Repeat(s, n));
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing && _foldIdleHooked)
        {
            Application.Idle -= OnFoldIdle;
            _foldIdleHooked = false;
        }

        if (disposing)
        {
            DestroyCaretInternal();
        }

        base.Dispose(disposing);
    }
}
