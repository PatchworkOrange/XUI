using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using XUI.Drawing;
using XUI.Syntax;
using XUI.Theming;

namespace XUI.Controls;

public partial class XCodeEditor
{
    private bool _wordWrap;
    private bool _folding = true;
    private bool _minimap;
    private bool _multiCaret = true;

    #region Properties

    [Category("Appearance"), DefaultValue(false), Description("Wrap long lines at the window edge (continuation rows keep the line's indent).")]
    public bool WordWrap
    {
        get => _wordWrap;
        set
        {
            _wordWrap = value;
            if (value)
            {
                _scrollX = 0;
            }

            InvalidateRows();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Fold markers in the gutter: braces, tags, #region, or indentation (Python, YAML).")]
    public bool EnableFolding
    {
        get => _folding;
        set
        {
            _folding = value;
            if (!value)
            {
                _collapsed.Clear();
            }

            _foldsDirty = true;
            InvalidateRows();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("A miniature of the document beside the scroll bar; click or drag it to scroll.")]
    public bool ShowMinimap
    {
        get => _minimap;
        set
        {
            _minimap = value;
            InvalidateRows();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Ctrl+Alt+click adds carets, Alt+drag selects a column, Shift+Alt+. adds the next occurrence.")]
    public bool AllowMultipleCarets
    {
        get => _multiCaret;
        set
        {
            _multiCaret = value;
            if (!value)
            {
                ClearSecondaryCarets();
            }
        }
    }

    /// <summary>
    /// Every selection, primary last (each with a caret and an anchor; equal ends = a plain caret).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<CodeSelection> Selections => _extra
        .Select(x => new CodeSelection(x.Caret, x.Anchor))
        .Append(new CodeSelection(_caret, _anchor))
        .ToList();

    [Browsable(false)]
    public int CaretCount => _extra.Count + 1;

    #endregion
    #region Visual rows (folding + wrap)

    private readonly List<Row> _rows = [];

    private int[] _lineRow = [];
    private bool _rowsDirty = true;
    private int _wrapCols;

    /// <summary>
    /// Rows are just lines when nothing wraps or folds (no table needed).
    /// </summary>
    private bool IdentityRows => !_wordWrap && _collapsed.Count == 0;

    private void InvalidateRows()
    {
        _rowsDirty = true;
        _maxLineDirty = true;
        UpdateScrollBars();
        UpdateCaret();
        Invalidate();
    }

    private int WrapColumns => Math.Max(8, (int)((TextArea.Width - S(16)) / Math.Max(1f, _charW)));

    private void EnsureRows()
    {
        if (IdentityRows)
        {
            return;
        }

        int cols = _wordWrap ? WrapColumns : 0;
        if (!_rowsDirty && cols == _wrapCols && _lineRow.Length == _doc.LineCount)
        {
            return;
        }

        _wrapCols = cols;
        _rowsDirty = false;
        _rows.Clear();
        int n = _doc.LineCount;
        if (_lineRow.Length != n)
        {
            _lineRow = new int[n];
        }

        var collapsedAt = new Dictionary<int, int>();
        foreach (var f in _collapsed)
        {
            collapsedAt[f.Start] = Math.Max(collapsedAt.GetValueOrDefault(f.Start, f.End), f.End);
        }

        int line = 0;
        while (line < n)
        {
            _lineRow[line] = _rows.Count;
            AddSegments(line);
            if (collapsedAt.TryGetValue(line, out int end) && end > line)
            {
                int header = _rows.Count - 1;
                for (int l = line + 1; l <= Math.Min(end, n - 1); l++)
                {
                    _lineRow[l] = header;
                }

                line = end + 1;
                continue;
            }

            line++;
        }
    }

    private void AddSegments(int line)
    {
        string text = _doc[line];
        if (!_wordWrap || text.Length == 0 || VCol(text, text.Length) <= _wrapCols)
        {
            _rows.Add(new Row(line, 0, text.Length, 0, true));
            return;
        }

        int lead = Math.Min(VCol(text, LeadingWhitespace(text).Length), _wrapCols / 2);
        int start = 0;
        bool first = true;
        while (start < text.Length)
        {
            int indent = first ? 0 : lead;
            int room = _wrapCols - indent;
            int startV = VCol(text, start);
            int end = start;
            while (end < text.Length && VCol(text, end + 1) - startV <= room)
            {
                end++;
            }

            if (end >= text.Length)
            {
                _rows.Add(new Row(line, start, text.Length, indent, true));
                break;
            }

            // break after the last space in the row, else hard-break
            int brk = end;
            while (brk > start && text[brk - 1] != ' ')
            {
                brk--;
            }

            if (brk <= start + 1)
            {
                brk = Math.Max(start + 1, end);
            }

            _rows.Add(new Row(line, start, brk, indent, false));
            start = brk;
            first = false;
        }
    }

    /// <summary>
    /// Number of visual rows (lines minus folded ones, plus wrapped continuations).
    /// </summary>
    [Browsable(false)]
    public int RowCount
    {
        get
        {
            if (IdentityRows)
            {
                return _doc.LineCount;
            }

            EnsureRows();
            return _rows.Count;
        }
    }

    private Row RowAt(int r)
    {
        if (IdentityRows)
        {
            int l = Math.Clamp(r, 0, _doc.LineCount - 1);
            return new Row(l, 0, _doc[l].Length, 0, true);
        }

        EnsureRows();
        return _rows[Math.Clamp(r, 0, _rows.Count - 1)];
    }

    /// <summary>
    /// The visual row a position shows on (a hidden line shows on its fold's header row).
    /// </summary>
    private int RowOf(TextPos p)
    {
        if (IdentityRows)
        {
            return Math.Clamp(p.Line, 0, _doc.LineCount - 1);
        }

        EnsureRows();
        int line = Math.Clamp(p.Line, 0, _doc.LineCount - 1);
        int r = _lineRow[line];
        if (_rows[r].Line != line)
        {
            return r; // hidden inside a fold
        }

        while (!_rows[r].Last && p.Col >= _rows[r].End)
        {
            r++;
        }

        return r;
    }

    private int FirstRowOfLine(int line)
    {
        if (IdentityRows)
        {
            return Math.Clamp(line, 0, _doc.LineCount - 1);
        }

        EnsureRows();
        return _lineRow[Math.Clamp(line, 0, _lineRow.Length - 1)];
    }

    /// <summary>
    /// X of a column on a row (tabs expand from the row's start; continuation rows keep the line's indent).
    /// </summary>
    private float RowX(
        Row row,
        string text,
        int col) => TextLeft + (VCol(text, col) - VCol(text, row.Start) + row.Indent) * _charW - _scrollX;

    private int ColOnRow(Row row, string text, float x)
    {
        int vcol = (int)Math.Round((x - TextLeft + _scrollX) / _charW) - row.Indent + VCol(text, row.Start);
        int col = ColFromVCol(text, Math.Max(0, vcol));
        int max = row.Last ? row.End : Math.Max(row.Start, row.End - 1);
        return Math.Clamp(col, row.Start, max);
    }

    #endregion

    #region Folding

    private readonly List<FoldRange> _collapsed = [];

    private List<FoldRange> _foldRanges = [];
    private bool _foldsDirty = true;
    private bool _foldIdleHooked;
    private static readonly Regex s_regionStart = new(
        @"^\s*(#\s*region\b|//\s*#?region\b|<!--\s*#?region\b|#pragma\s+region\b)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex s_regionEnd = new(
        @"^\s*(#\s*endregion\b|//\s*#?endregion\b|<!--\s*#?endregion\b|#pragma\s+endregion\b)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly HashSet<string> s_voidTags = new(StringComparer.OrdinalIgnoreCase) {
        "area",
        "base",
        "br",
        "col",
        "embed",
        "hr",
        "img",
        "input",
        "link",
        "meta",
        "source",
        "track",
        "wbr",
        "!doctype" };
    private static readonly Regex s_tag = new(@"<(/?)([A-Za-z!][\w:.-]*)([^<>]*?)(/?)>", RegexOptions.Compiled);

    /// <summary>
    /// All foldable ranges (one per header line, the outermost).
    /// </summary>
    public IReadOnlyList<FoldRange> GetFoldRanges()
    {
        RefreshFolds();
        return _foldRanges;
    }

    /// <summary>
    /// Collapsed ranges.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<FoldRange> CollapsedRanges => _collapsed;

    public bool IsFolded(int line) => _collapsed.Any(f => f.Start == line);

    /// <summary>
    /// Collapses or expands the fold that starts on (or else contains) a line.
    /// </summary>
    public bool ToggleFold(int line)
    {
        var f = FoldFor(line);
        if (f == null)
        {
            return false;
        }

        if (_collapsed.Contains(f.Value))
        {
            Expand(f.Value);
        }
        else
        {
            Collapse(f.Value);
        }

        return true;
    }

    public void FoldAll()
    {
        RefreshFolds();
        _collapsed.Clear();
        // the outermost ranges only (inner ones are hidden anyway)
        int coveredTo = -1;
        foreach (var f in _foldRanges)
        {
            if (f.Start > coveredTo)
            {
                _collapsed.Add(f);
                coveredTo = f.End;
            }
        }

        AfterFoldChange();
    }

    public void UnfoldAll()
    {
        _collapsed.Clear();
        AfterFoldChange();
    }

    private FoldRange? FoldFor(int line)
    {
        RefreshFolds();
        var start = _foldRanges.Where(f => f.Start == line).Select(f => (FoldRange?)f).FirstOrDefault();
        if (start != null)
        {
            return start;
        }

        // innermost containing range
        return _foldRanges
            .Where(f => f.Start < line && f.End >= line)
            .OrderByDescending(f => f.Start)
            .Select(f => (FoldRange?)f)
            .FirstOrDefault();
    }

    private void Collapse(FoldRange f)
    {
        if (_collapsed.Contains(f))
        {
            return;
        }

        _collapsed.Add(f);
        _collapsed.Sort((a, b) => a.Start.CompareTo(b.Start));
        // carets inside the hidden part move to the header
        bool Hidden(TextPos p) => p.Line > f.Start && p.Line <= f.End;
        if (Hidden(_caret) || Hidden(_anchor))
        {
            _caret = _anchor = new TextPos(f.Start, _doc[f.Start].Length);
            CaretPositionChanged?.Invoke(this, EventArgs.Empty);
        }

        _extra.RemoveAll(x => Hidden(x.Caret) || Hidden(x.Anchor));
        AfterFoldChange();
    }

    private void Expand(FoldRange f)
    {
        _collapsed.Remove(f);
        AfterFoldChange();
    }

    private void AfterFoldChange()
    {
        _rowsDirty = true;
        UpdateScrollBars();
        EnsureVisible(_caret);
        UpdateCaret();
        Invalidate();
        FoldingChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? FoldingChanged;

    /// <summary>
    /// Opens folds hiding a line (navigation, find and selection never land inside a collapsed fold).
    /// </summary>
    private void RevealLine(int line)
    {
        if (_collapsed.RemoveAll(f => line > f.Start && line <= f.End) > 0)
        {
            _rowsDirty = true;
            UpdateScrollBars();
            FoldingChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Keeps collapsed folds on their lines across edits; an edit inside a fold opens it.
    /// </summary>
    private void ShiftFolds(DocumentChangedEventArgs e)
    {
        _foldsDirty = true;
        _rowsDirty = true;
        HookFoldIdle();
        if (_collapsed.Count == 0)
        {
            return;
        }

        int delta = e.InsertedLines - e.RemovedLines;
        int first = e.FirstLine;
        int lastOld = first + e.RemovedLines;
        for (int i = _collapsed.Count - 1; i >= 0; i--)
        {
            var f = _collapsed[i];
            if (f.End < first)
            {
                continue;
            }

            if (f.Start > lastOld)
            {
                _collapsed[i] = new FoldRange(f.Start + delta, f.End + delta);
                continue;
            } // wholly after the edit

            if (f.Start == first && e.RemovedLines == 0 && e.InsertedLines == 0)
            {
                continue; // typing on the header line
            }

            _collapsed.RemoveAt(i);
        }
    }

    private void HookFoldIdle()
    {
        if (_foldIdleHooked || !_folding)
        {
            return;
        }

        _foldIdleHooked = true;
        Application.Idle += OnFoldIdle;
    }

    private void OnFoldIdle(object? sender, EventArgs e)
    {
        Application.Idle -= OnFoldIdle;
        _foldIdleHooked = false;
        if (IsDisposed)
        {
            return;
        }

        RefreshFolds();
        Invalidate();
    }

    private void RefreshFolds()
    {
        if (!_foldsDirty)
        {
            return;
        }

        _foldsDirty = false;
        _foldRanges = _folding ? ComputeFolds() : [];
        // collapsed folds follow their header: same start, the range's current end; gone if the header no longer folds
        var byStart = _foldRanges.ToDictionary(f => f.Start);
        bool changed = false;
        for (int i = _collapsed.Count - 1; i >= 0; i--)
        {
            if (byStart.TryGetValue(_collapsed[i].Start, out var now))
            {
                if (now != _collapsed[i])
                {
                    _collapsed[i] = now;
                    changed = true;
                }
            }
            else
            {
                _collapsed.RemoveAt(i);
                changed = true;
            }
        }

        if (changed)
        {
            _rowsDirty = true;
            UpdateScrollBars();
        }
    }

    private List<FoldRange> ComputeFolds()
    {
        int n = _doc.LineCount;
        var found = new Dictionary<int, int>(); // start → end (the longest per start)
        void Add(int s, int e)
        {
            if (e > s && (!found.TryGetValue(s, out var old) || e > old))
            {
                found[s] = e;
            }
        }

        // #region markers everywhere
        var regions = new Stack<int>();
        for (int i = 0; i < n; i++)
        {
            var l = _doc[i];
            if (l.Length == 0 || l.IndexOf("region", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            if (s_regionEnd.IsMatch(l))
            {
                if (regions.Count > 0)
                {
                    Add(regions.Pop(), i);
                }
            }
            else if (s_regionStart.IsMatch(l))
            {
                regions.Push(i);
            }
        }

        if (_lang.Markup)
        {
            TagFolds(Add);
        }
        else if (_lang.BlockOpen == "{" && _lang.Formatter != "indent")
        {
            BraceFolds(Add);
        }
        else
        {
            IndentFolds(Add);
        }

        return found.Select(kv => new FoldRange(kv.Key, kv.Value)).OrderBy(f => f.Start).ToList();
    }

    private void BraceFolds(Action<int, int> add)
    {
        var stack = new Stack<(char Open, int Line)>();
        for (int i = 0; i < _doc.LineCount; i++)
        {
            string l = _doc[i];
            if (l.IndexOfAny(['{', '}', '[', ']']) < 0)
            {
                continue;
            }

            foreach (var t in Tokens(i))
            {
                if (t.Kind != TokenKind.Punctuation)
                {
                    continue;
                }

                for (int k = t.Start; k < t.Start + t.Length && k < l.Length; k++)
                {
                    char c = l[k];
                    if (c is '{' or '[')
                    {
                        stack.Push((c, i));
                    }
                    else if (c is '}' or ']' && stack.Count > 0)
                    {
                        var (open, line) = stack.Pop();
                        if (open == (c == '}' ? '{' : '['))
                        {
                            add(OpenerLine(line), i);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// A brace alone on its line (Allman style) folds from the line above, so the header shows the signature.
    /// </summary>
    private int OpenerLine(int line) => line > 0 && _doc[line].Trim() is "{" or "[" && _doc[line - 1].Trim().Length > 0 ? line - 1 : line;

    private void IndentFolds(Action<int, int> add)
    {
        int n = _doc.LineCount;
        int Indent(int i)
        {
            string l = _doc[i];
            return l.Trim().Length == 0 ? -1 : VCol(l, LeadingWhitespace(l).Length);
        }

        var stack = new Stack<(int Line, int Indent)>();
        int lastNonBlank = -1;
        for (int i = 0; i <= n; i++)
        {
            int ind = i < n ? Indent(i) : 0;
            if (ind < 0)
            {
                continue;
            }

            while (stack.Count > 0 && ind <= stack.Peek().Indent)
            {
                var (s, _) = stack.Pop();
                add(s, lastNonBlank);
            }

            if (i < n)
            {
                // a header is a line followed (after blanks) by a deeper one
                int j = i + 1;
                while (j < n && Indent(j) < 0)
                {
                    j++;
                }

                if (j < n && Indent(j) > ind)
                {
                    stack.Push((i, ind));
                }

                lastNonBlank = i;
            }
        }
    }

    private void TagFolds(Action<int, int> add)
    {
        var stack = new Stack<(string Name, int Line)>();
        bool inComment = false;
        int commentStart = 0;
        for (int i = 0; i < _doc.LineCount; i++)
        {
            string l = _doc[i];
            int pos = 0;
            while (true)
            {
                if (inComment)
                {
                    int end = l.IndexOf("-->", pos, StringComparison.Ordinal);
                    if (end < 0)
                    {
                        break;
                    }

                    inComment = false;
                    pos = end + 3;
                    add(commentStart, i);
                    continue;
                }

                int c = l.IndexOf("<!--", pos, StringComparison.Ordinal);
                var m = s_tag.Match(l, pos);
                if (c >= 0 && (!m.Success || c < m.Index))
                {
                    inComment = true;
                    commentStart = i;
                    pos = c + 4;
                    continue;
                }

                if (!m.Success)
                {
                    break;
                }

                pos = m.Index + m.Length;
                string name = m.Groups[2].Value;
                if (m.Groups[4].Value == "/" || s_voidTags.Contains(name) || name.StartsWith('!') || name.StartsWith('?'))
                {
                    continue;
                }

                if (m.Groups[1].Value == "/")
                {
                    // pop to the matching name (tolerates unclosed tags)
                    if (stack.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
                    {
                        while (stack.Count > 0)
                        {
                            var top = stack.Pop();
                            if (string.Equals(top.Name, name, StringComparison.OrdinalIgnoreCase))
                            {
                                add(top.Line, i);
                                break;
                            }
                        }
                    }
                }
                else
                {
                    stack.Push((name, i));
                }
            }
        }
    }

    #endregion

    #region Multiple carets

    private readonly List<(TextPos Caret, TextPos Anchor)> _extra = [];

    private bool _columnSelecting;
    private TextPos _columnStart;
    private int _columnStartV;

    public void ClearSecondaryCarets()
    {
        if (_extra.Count == 0)
        {
            return;
        }

        _extra.Clear();
        Invalidate();
    }

    /// <summary>
    /// Adds a caret (or removes it if one is already there).
    /// </summary>
    public void AddCaret(TextPos p)
    {
        p = _doc.Clamp(p);
        RevealLine(p.Line);
        if (_caret == p && _anchor == p && _extra.Count > 0)
        {
            var last = _extra[^1];
            _extra.RemoveAt(_extra.Count - 1);
            _caret = last.Caret;
            _anchor = last.Anchor;
            Invalidate();
            return;
        }

        int existing = _extra.FindIndex(x => x.Caret == p && x.Anchor == p);
        if (existing >= 0)
        {
            _extra.RemoveAt(existing);
            Invalidate();
            return;
        }

        _extra.Add((_caret, _anchor));
        _caret = _anchor = p;
        NormalizeSelections();
        EnsureVisible(_caret);
        UpdateCaret();
        Invalidate();
        CaretPositionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Selects the word at the caret, or adds the next occurrence of the selection (Shift+Alt+.).
    /// </summary>
    public bool SelectNextOccurrence()
    {
        if (!HasSelection)
        {
            var (s, e) = WordAt(_caret);
            if (s == e)
            {
                return false;
            }

            Select(s, e);
            return true;
        }

        var text = SelectedText;
        if (text.Length == 0 || text.Contains('\n'))
        {
            return false;
        }

        var all = Selections;
        var from = all.Max(x => x.End);
        var hit = FindText(text, from) ?? FindText(text, default);
        if (hit == null)
        {
            return false;
        }

        var (hs, he) = hit.Value;
        if (all.Any(x => x.Start == hs))
        {
            return false; // every occurrence is selected
        }

        RevealLine(hs.Line);
        _extra.Add((_caret, _anchor));
        _anchor = hs;
        _caret = he;
        NormalizeSelections();
        EnsureVisible(_caret);
        UpdateCaret();
        Invalidate();
        CaretPositionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Selects every occurrence of the selection (or of the word at the caret) (Shift+Alt+;).
    /// </summary>
    public int SelectAllOccurrences()
    {
        if (!HasSelection && !SelectNextOccurrence())
        {
            return 0;
        }

        var text = SelectedText;
        if (text.Length == 0 || text.Contains('\n'))
        {
            return 0;
        }

        var hits = new List<(TextPos, TextPos)>();
        TextPos from = default;
        while (FindText(text, from) is { } h && hits.Count < 10000)
        {
            hits.Add(h);
            from = h.Item2;
            if (h.Item2 == h.Item1)
            {
                break;
            }
        }

        if (hits.Count == 0)
        {
            return 0;
        }

        _extra.Clear();
        foreach (var (s, e) in hits.Take(hits.Count - 1))
        {
            RevealLine(s.Line);
            _extra.Add((e, s));
        }

        _anchor = hits[^1].Item1;
        _caret = hits[^1].Item2;
        RevealLine(_caret.Line);
        EnsureVisible(_caret);
        UpdateCaret();
        Invalidate();
        CaretPositionChanged?.Invoke(this, EventArgs.Empty);
        return hits.Count;
    }

    private (TextPos, TextPos)? FindText(string text, TextPos from)
    {
        for (int l = from.Line; l < _doc.LineCount; l++)
        {
            int i = _doc[l].IndexOf(text, l == from.Line ? Math.Min(from.Col, _doc[l].Length) : 0, StringComparison.Ordinal);
            if (i >= 0)
            {
                return (new TextPos(l, i), new TextPos(l, i + text.Length));
            }
        }

        return null;
    }

    /// <summary>
    /// Sorted, overlapping selections merged; the primary keeps its place.
    /// </summary>
    private void NormalizeSelections()
    {
        if (_extra.Count == 0)
        {
            return;
        }

        var all = _extra.Select(x => (x.Caret, x.Anchor, Primary: false)).Append((Caret: _caret, Anchor: _anchor, Primary: true))
            .OrderBy(x => TextPos.Min(x.Caret, x.Anchor)).ToList();
        var merged = new List<(TextPos Caret, TextPos Anchor, bool Primary)>();
        foreach (var s in all)
        {
            if (merged.Count > 0)
            {
                var prev = merged[^1];
                var pe = TextPos.Max(prev.Caret, prev.Anchor);
                var ss = TextPos.Min(s.Caret, s.Anchor);
                bool prevEmpty = prev.Caret == prev.Anchor;
                bool sEmpty = s.Caret == s.Anchor;
                if (ss < pe || ss == pe && (prevEmpty || sEmpty))
                {
                    var start = TextPos.Min(TextPos.Min(prev.Caret, prev.Anchor), ss);
                    var end = TextPos.Max(pe, TextPos.Max(s.Caret, s.Anchor));
                    bool forward = s.Caret >= s.Anchor;
                    merged[^1] = (forward ? end : start, forward ? start : end, prev.Primary || s.Primary);
                    continue;
                }
            }

            merged.Add(s);
        }

        int p = merged.FindIndex(x => x.Primary);
        if (p < 0)
        {
            p = merged.Count - 1;
        }

        _caret = merged[p].Caret;
        _anchor = merged[p].Anchor;
        _extra.Clear();
        for (int i = 0; i < merged.Count; i++)
        {
            if (i != p)
            {
                _extra.Add((merged[i].Caret, merged[i].Anchor));
            }
        }
    }

    /// <summary>
    /// Applies an edit at every selection as one undo step. <paramref name="edit"/> returns the range to replace, the
    /// new text and where the caret ends relative to the end of that text (0 = right after it).
    /// </summary>
    private void EditAll(Func<TextPos, TextPos, (TextPos A, TextPos B, string Text, int Back)?> edit)
    {
        if (_readOnly)
        {
            return;
        }

        var sels = _extra.Select(x => (x.Caret, x.Anchor, Primary: false)).Append((Caret: _caret, Anchor: _anchor, Primary: true))
            .OrderByDescending(x => TextPos.Min(x.Caret, x.Anchor)).ToList();
        var done = new List<(TextPos Caret, bool Primary)>();
        _doc.BeginGroup();
        try
        {
            foreach (var (caret, anchor, primary) in sels)
            {
                var r = edit(caret, anchor);
                if (r == null)
                {
                    done.Add((caret, primary));
                    continue;
                }

                var (a, b, text, back) = r.Value;
                if (a > b)
                {
                    (a, b) = (b, a);
                }

                var end = _doc.Replace(a, b, text, _caret, _anchor);
                for (int i = 0; i < done.Count; i++)
                {
                    done[i] = (ShiftPos(done[i].Caret, b, end), done[i].Primary);
                }

                done.Add((new TextPos(end.Line, Math.Max(0, end.Col - back)), primary));
            }
        }
        finally
        {
            _doc.EndGroup();
        }

        _extra.Clear();
        foreach (var (c, primary) in done)
        {
            if (primary)
            {
                _caret = _anchor = _doc.Clamp(c);
            }
            else
            {
                _extra.Add((_doc.Clamp(c), _doc.Clamp(c)));
            }
        }

        NormalizeSelections();
        _desiredVCol = -1;
        AfterEdit();
    }

    private static TextPos ShiftPos(TextPos p, TextPos oldEnd, TextPos newEnd)
    {
        if (p < oldEnd)
        {
            return p;
        }

        if (p.Line == oldEnd.Line)
        {
            return new TextPos(newEnd.Line, newEnd.Col + (p.Col - oldEnd.Col));
        }

        return new TextPos(p.Line + (newEnd.Line - oldEnd.Line), p.Col);
    }

    /// <summary>
    /// Moves every caret; <paramref name="select"/> keeps each anchor.
    /// </summary>
    private void MoveAll(Func<TextPos, TextPos> move, bool select)
    {
        for (int i = 0; i < _extra.Count; i++)
        {
            var (c, a) = _extra[i];
            var nc = _doc.Clamp(move(c));
            _extra[i] = (nc, select ? a : nc);
        }

        var p = _doc.Clamp(move(_caret));
        _caret = p;
        if (!select)
        {
            _anchor = p;
        }

        NormalizeSelections();
        EnsureVisible(_caret);
        UpdateCaret();
        Invalidate();
        CaretPositionChanged?.Invoke(this, EventArgs.Empty);
    }

    private TextPos RowMove(TextPos p, int rows)
    {
        int r = RowOf(p);
        var row = RowAt(r);
        string text = _doc[row.Line];
        float x = RowX(row, text, Math.Clamp(p.Col, row.Start, row.End));
        int target = Math.Clamp(r + rows, 0, RowCount - 1);
        if (target == r)
        {
            return rows < 0 ? new TextPos(p.Line, 0) : new TextPos(p.Line, _doc[p.Line].Length);
        }

        var tr = RowAt(target);
        return new TextPos(tr.Line, ColOnRow(tr, _doc[tr.Line], x));
    }

    /// <summary>
    /// Keyboard handling while several carets are active; false = not a multi-caret key.
    /// </summary>
    private bool MultiKeyDown(KeyEventArgs e)
    {
        bool shift = e.Shift;
        bool ctrl = e.Control;
        string nl = _doc.NewLine;
        switch (e.KeyCode)
        {
            case Keys.Escape:
                ClearSecondaryCarets();
                return true;
            case Keys.Left:
                MoveAll(
                    p => ctrl
                        ? WordLeft(p)
                        : p.Col > 0 ? new TextPos(p.Line, p.Col - 1) : p.Line > 0 ? new TextPos(p.Line - 1, _doc[p.Line - 1].Length) : p,
                    shift);
                return true;
            case Keys.Right:
                MoveAll(
                    p => ctrl
                        ? WordRight(p)
                        : p.Col < _doc[p.Line].Length
                            ? new TextPos(p.Line, p.Col + 1)
                            : p.Line + 1 < _doc.LineCount ? new TextPos(p.Line + 1, 0) : p,
                    shift);
                return true;
            case Keys.Up when !ctrl && !e.Alt:
                MoveAll(p => RowMove(p, -1), shift);
                return true;
            case Keys.Down when !ctrl && !e.Alt:
                MoveAll(p => RowMove(p, 1), shift);
                return true;
            case Keys.Home:
                MoveAll(p =>
                {
                    int f = LeadingWhitespace(_doc[p.Line]).Length;
                    return new TextPos(p.Line, p.Col == f ? 0 : f);
                }, shift);
                return true;
            case Keys.End:
                MoveAll(p => new TextPos(p.Line, _doc[p.Line].Length), shift);
                return true;
            case Keys.Back:
                EditAll((c, a) =>
                {
                    if (c != a)
                    {
                        return (a, c, "", 0);
                    }

                    if (c == default)
                    {
                        return null;
                    }

                    var s = ctrl
                        ? WordLeft(c)
                        : c.Col > 0 ? new TextPos(c.Line, c.Col - 1) : new TextPos(c.Line - 1, _doc[c.Line - 1].Length);
                    return (s, c, "", 0);
                });
                return true;
            case Keys.Delete:
                EditAll((c, a) =>
                {
                    if (c != a)
                    {
                        return (a, c, "", 0);
                    }

                    var end = ctrl
                        ? WordRight(c)
                        : c.Col < _doc[c.Line].Length
                            ? new TextPos(c.Line, c.Col + 1)
                            : c.Line + 1 < _doc.LineCount ? new TextPos(c.Line + 1, 0) : c;
                    return end == c ? null : (c, end, "", 0);
                });
                return true;
            case Keys.Enter when !ctrl:
                EditAll((c, a) => (TextPos.Min(c, a), TextPos.Max(c, a), nl + (_autoIndent
                    ? LeadingWhitespace(_doc[TextPos.Min(c, a).Line])
                    : ""), 0));
                return true;
            case Keys.Tab when !ctrl && !shift:
                EditAll((c, a) => (TextPos.Min(c, a), TextPos.Max(c, a), _insertSpaces
                    ? new string(' ', _tabSize - VCol(_doc[TextPos.Min(c, a).Line], TextPos.Min(c, a).Col) % _tabSize)
                    : "\t", 0));
                return true;
            case Keys.C when ctrl:
            case Keys.Insert when ctrl:
                Copy();
                return true;
            case Keys.X when ctrl:
                Cut();
                return true;
            case Keys.V when ctrl:
            case Keys.Insert when shift:
                Paste();
                return true;
            case Keys.A when ctrl:
                ClearSecondaryCarets();
                SelectAll();
                return true;
            case Keys.Z when ctrl:
                ClearSecondaryCarets();
                if (shift)
                {
                    Redo();
                }
                else
                {
                    Undo();
                }

                return true;
            case Keys.Y when ctrl:
                ClearSecondaryCarets();
                Redo();
                return true;
        }

        return false;
    }

    /// <summary>
    /// Selected text of every selection, joined by line breaks (Copy with several carets).
    /// </summary>
    private string MultiCopyText() => string.Join(
        _doc.NewLine,
        Selections.OrderBy(s => s.Start).Select(s => s.IsEmpty ? "" : _doc.GetText(s.Start, s.End)));

    private void MultiPaste(string text)
    {
        var parts = CodeDocument.Split(text.TrimEnd('\r', '\n'));
        int n = CaretCount;
        // one clipboard line per caret, in document order, when the counts match
        var order = Selections.OrderBy(s => s.Start).Select(s => s.Start).ToList();
        EditAll((c, a) =>
        {
            var s = TextPos.Min(c, a);
            string piece = parts.Length == n ? parts[order.IndexOf(s) is var i and >= 0 ? i : 0] : text;
            return (s, TextPos.Max(c, a), piece, 0);
        });
    }

    private void UpdateColumnSelection(Point pt)
    {
        int row = Math.Clamp(_topRow + (int)Math.Floor(pt.Y / (double)_lineH), 0, RowCount - 1);
        int line = RowAt(row).Line;
        int v = Math.Max(0, (int)Math.Round((pt.X - TextLeft + _scrollX) / _charW));
        int l1 = Math.Min(_columnStart.Line, line);
        int l2 = Math.Max(_columnStart.Line, line);
        _extra.Clear();
        TextPos? primary = null;
        TextPos? primaryAnchor = null;
        for (int l = l1; l <= l2; l++)
        {
            if (!IdentityRows && _rows[_lineRow[l]].Line != l)
            {
                continue; // folded away
            }

            string text = _doc[l];
            var a = new TextPos(l, ColFromVCol(text, _columnStartV));
            var c = new TextPos(l, ColFromVCol(text, v));
            if (l == line)
            {
                primary = c;
                primaryAnchor = a;
                continue;
            }

            _extra.Add((c, a));
        }

        _caret = primary ?? _caret;
        _anchor = primaryAnchor ?? _anchor;
        EnsureVisible(_caret);
        UpdateCaret();
        Invalidate();
        CaretPositionChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    private bool _chordM;

    /// <summary>
    /// Folding chords (Ctrl+M then M / L / O / P), fold keys, multi-caret keys and Alt+Z; true when handled.
    /// </summary>
    private bool FoldAndCaretKeys(KeyEventArgs e)
    {
        bool shift = e.Shift;
        bool ctrl = e.Control;
        bool alt = e.Alt;
        if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu)
        {
            return false;
        }

        if (_chordM)
        {
            _chordM = false;
            if (!ctrl)
            {
                return true;
            }

            switch (e.KeyCode)
            {
                case Keys.M:
                    ToggleFold(_caret.Line);
                    break;
                case Keys.L:
                    if (_collapsed.Count > 0)
                    {
                        UnfoldAll();
                    }
                    else
                    {
                        FoldAll();
                    }

                    break;
                case Keys.O:
                    FoldAll();
                    break;
                case Keys.P:
                    UnfoldAll();
                    break;
            }

            return true;
        }

        if (ctrl && !shift && !alt && e.KeyCode == Keys.M && _folding)
        {
            _chordM = true;
            return true;
        }

        if (ctrl && shift && e.KeyCode == Keys.OemOpenBrackets && _folding)
        {
            if (FoldFor(_caret.Line) is { } f && !_collapsed.Contains(f))
            {
                Collapse(f);
            }

            return true;
        }

        if (ctrl && shift && e.KeyCode == Keys.OemCloseBrackets)
        {
            var open = _collapsed.Where(f => f.Start == _caret.Line).ToList();
            foreach (var f in open)
            {
                Expand(f);
            }

            return true;
        }

        if (alt && !ctrl && !shift && e.KeyCode == Keys.Z)
        {
            WordWrap = !_wordWrap;
            return true;
        }

        if (_multiCaret && ctrl && alt && e.KeyCode is Keys.Up or Keys.Down)
        {
            AddCaret(RowMove(_caret, e.KeyCode == Keys.Up ? -1 : 1));
            return true;
        }

        if (_multiCaret && shift && alt && e.KeyCode == Keys.OemPeriod)
        {
            SelectNextOccurrence();
            return true;
        }

        if (_multiCaret && shift && alt && e.KeyCode == Keys.OemSemicolon)
        {
            SelectAllOccurrences();
            return true;
        }

        if (_extra.Count > 0)
        {
            if (MultiKeyDown(e))
            {
                return true;
            }

            ClearSecondaryCarets(); // any other command works on the main caret
        }

        return false;
    }

    #region Minimap

    private int MinimapWidth => _minimap ? S(96) : 0;

    private Rectangle MinimapBounds => _minimap
        ? new Rectangle(Width - BarSize - MinimapWidth, 0, MinimapWidth, Height - (_hbar.Visible ? BarSize : 0))
        : Rectangle.Empty;
    private float MiniRowH => Math.Max(2f, S(2f));

    private bool _minimapDragging;

    /// <summary>
    /// Minimap scroll: rows that don't fit scroll proportionally with the editor.
    /// </summary>
    private float MinimapOffset()
    {
        float total = RowCount * MiniRowH;
        float h = MinimapBounds.Height;
        if (total <= h)
        {
            return 0;
        }

        int maxTop = Math.Max(1, _vbar.MaxValue);
        return Math.Clamp(_topRow / (float)maxTop, 0, 1) * (total - h);
    }

    private void PaintMinimap(Graphics g, XTheme t, Color back)
    {
        var r = MinimapBounds;
        if (r.IsEmpty)
        {
            return;
        }

        using (var b = new SolidBrush(ColorUtil.Blend(back, t.Text, t.IsDark ? 0.03f : 0.025f)))
        {
            g.FillRectangle(b, r);
        }

        using (var p = new Pen(ColorUtil.WithAlpha(t.Text, 20)))
        {
            g.DrawLine(p, r.Left, r.Top, r.Left, r.Bottom);
        }

        float mh = MiniRowH;
        float cw = Math.Max(1f, S(1.1f));
        float off = MinimapOffset();
        int firstRow = Math.Max(0, (int)(off / mh));
        int lastRow = Math.Min(RowCount - 1, (int)((off + r.Height) / mh) + 1);
        var state = g.Save();
        g.SetClip(r);
        var brushes = new Dictionary<int, SolidBrush>();
        SolidBrush BrushFor(Color c)
        {
            int k = c.ToArgb();
            if (!brushes.TryGetValue(k, out var b))
            {
                brushes[k] = b = new SolidBrush(ColorUtil.WithAlpha(c, 170));
            }

            return b;
        }

        int lastLine = -1;
        List<Token>? toks = null;
        for (int row = firstRow; row <= lastRow; row++)
        {
            var rw = RowAt(row);
            string text = _doc[rw.Line];
            if (rw.Line != lastLine)
            {
                toks = Tokens(rw.Line);
                lastLine = rw.Line;
            }

            float y = r.Top + row * mh - off;
            int vs = VCol(text, rw.Start);
            void Run(int s, int e, TokenKind k)
            {
                s = Math.Max(s, rw.Start);
                e = Math.Min(e, rw.End);
                int i = s;
                while (i < e)
                {
                    while (i < e && char.IsWhiteSpace(text[i]))
                    {
                        i++;
                    }

                    int j = i;
                    while (j < e && !char.IsWhiteSpace(text[j]))
                    {
                        j++;
                    }

                    if (j > i)
                    {
                        float x = r.Left + S(6) + (VCol(text, i) - vs + rw.Indent) * cw;
                        if (x > r.Right)
                        {
                            return;
                        }

                        g.FillRectangle(
                            BrushFor(TokenColor(k)),
                            x,
                            y,
                            Math.Max(1f, (VCol(text, j) - VCol(text, i)) * cw),
                            Math.Max(1f, mh - 0.6f));
                    }

                    i = j;
                }
            }

            int pos = 0;
            foreach (var tk in toks!)
            {
                if (tk.Start > pos)
                {
                    Run(pos, tk.Start, TokenKind.Text);
                }

                Run(tk.Start, tk.Start + tk.Length, tk.Kind);
                pos = Math.Max(pos, tk.Start + tk.Length);
            }

            if (pos < text.Length)
            {
                Run(pos, text.Length, TokenKind.Text);
            }
        }

        foreach (var b in brushes.Values)
        {
            b.Dispose();
        }

        // the visible part of the document
        float vy = r.Top + _topRow * mh - off;
        float vh = VisibleLines * mh;
        using (var vb = new SolidBrush(ColorUtil.WithAlpha(t.Text, _minimapDragging ? 40 : 24)))
        {
            g.FillRectangle(vb, r.Left + 1, vy, r.Width - 1, vh);
        }

        // carets
        using (var cb = new SolidBrush(ColorUtil.WithAlpha(t.Accent, 220)))
        {
            foreach (var s in Selections)
            {
                g.FillRectangle(cb, r.Left + 1, r.Top + RowOf(s.Caret) * mh - off, r.Width - 1, Math.Max(1f, mh));
            }
        }

        g.Restore(state);
    }

    private void MinimapScrollTo(int y)
    {
        var r = MinimapBounds;
        float row = (y - r.Top + MinimapOffset()) / MiniRowH;
        _topRow = Math.Clamp((int)(row - VisibleLines / 2f), 0, _vbar.MaxValue);
        UpdateScrollBars();
        UpdateCaret();
        Invalidate();
    }

    #endregion

    #region Gutter fold markers and badges

    private int FoldColumnWidth => _folding ? S(16) : 0;

    private readonly List<(int Line, RectangleF Bounds)> _foldBadges = [];

    private Rectangle FoldMarkerRect(int y) => new(GutterWidth - S(4) - FoldColumnWidth, y, FoldColumnWidth, _lineH);

    private void PaintFoldMarker(Graphics g, XTheme t, int line, int y, bool hot)
    {
        bool collapsed = IsFolded(line);
        var r = FoldMarkerRect(y);
        var color = collapsed ? t.Text : ColorUtil.WithAlpha(t.TextMuted, hot ? 230 : 150);
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Painter.Chevron(
            g,
            color,
            new RectangleF(r.X, r.Y, r.Width, r.Height),
            S(8f),
            collapsed ? ArrowDirection.Right : ArrowDirection.Down,
            S(1.4f));
        g.SmoothingMode = old;
    }

    private void PaintFoldBadge(Graphics g, XTheme t, int line, float x, int y)
    {
        var size = TextRenderer.MeasureText("⋯", _renderFont, Size.Empty, TextFormatFlags.NoPadding);
        var r = new RectangleF(x + S(6), y + S(2), size.Width + S(10), _lineH - S(4));
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 22), r, S(3f), CornerShape);
        Painter.DrawShape(g, ColorUtil.WithAlpha(t.Text, 70), 1f, r, S(3f), CornerShape);
        g.SmoothingMode = old;
        TextRenderer.DrawText(
            g,
            "⋯",
            _renderFont,
            Rectangle.Round(r),
            t.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        _foldBadges.Add((line, r));
    }

    #endregion
}
