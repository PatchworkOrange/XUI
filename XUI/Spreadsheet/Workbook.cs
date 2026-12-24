namespace XUI.Spreadsheet;

public sealed class Workbook
{
    private readonly HashSet<(Worksheet, CellAddress)> _dirty = new HashSet<(Worksheet, CellAddress)>();

    private bool _full = true;

    private bool _graphDirty = true;

    private readonly Dictionary<(Worksheet, CellAddress), List<(Worksheet, CellAddress)>> _cellDeps = new Dictionary<(Worksheet, CellAddress), List<(Worksheet, CellAddress)>>();

    private readonly List<(Worksheet Sheet, CellRange Range, (Worksheet, CellAddress) Dependent)> _rangeDeps = new List<(Worksheet, CellRange, (Worksheet, CellAddress))>();

    private readonly HashSet<(Worksheet, CellAddress)> _volatile = new HashSet<(Worksheet, CellAddress)>();

    private static readonly HashSet<string> s_volatile = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "TODAY",
        "NOW",
        "RAND",
        "RANDBETWEEN" };

    private readonly List<DefinedName> _names = new List<DefinedName>();

    private readonly List<Worksheet> _sheets = new List<Worksheet>();

    private int _gen;

    private int _suspend;

    private bool _pending;

    public int LastRecalcCount { get; internal set; }

    public int Version { get; private set; }

    public IReadOnlyList<DefinedName> Names => _names;

    public IReadOnlyList<Worksheet> Sheets => _sheets;

    public bool AutoCalculate { get; set; } = true;

    public event EventHandler? Changed;

    internal void MarkDirty(Worksheet s, CellAddress a, bool formulaChanged)
    {
        _dirty.Add((s, a));
        if (formulaChanged)
        {
            _graphDirty = true;
        }

        Version++;
    }

    internal void MarkFull()
    {
        _full = true;
        _graphDirty = true;
        Version++;
    }

    private void ClearDirty()
    {
        _dirty.Clear();
        _full = false;
    }

    internal void EndUpdateQuiet()
    {
        if (_suspend > 0)
        {
            _suspend--;
        }

        _pending = false;
    }

    internal void RecalculateChanged()
    {
        Version++;
        if (_full)
        {
            Recalculate();
            return;
        }

        if (_dirty.Count == 0)
        {
            LastRecalcCount = 0;
            return;
        }

        if (_graphDirty)
        {
            BuildGraph();
        }

        HashSet<(Worksheet, CellAddress)> hashSet = new HashSet<(Worksheet, CellAddress)>(_volatile);
        Queue<(Worksheet, CellAddress)> queue = new Queue<(Worksheet, CellAddress)>(_dirty);
        foreach (var item3 in _dirty)
        {
            if (item3.Item1._cells.TryGetValue(item3.Item2, out Cell? value) && value.Tree != null)
            {
                hashSet.Add(item3);
            }
        }

        while (queue.Count > 0)
        {
            (Worksheet, CellAddress) key = queue.Dequeue();
            if (_cellDeps.TryGetValue(key, out var value2))
            {
                foreach (var item4 in value2)
                {
                    if (hashSet.Add(item4))
                    {
                        queue.Enqueue(item4);
                    }
                }
            }

            foreach (var (worksheet, cellRange, item) in _rangeDeps)
            {
                if (worksheet == key.Item1 && cellRange.Contains(key.Item2) && hashSet.Add(item))
                {
                    queue.Enqueue(item);
                }
            }
        }

        _dirty.Clear();
        LastRecalcCount = 0;
        _gen++;
        foreach (Worksheet sheet in _sheets)
        {
            foreach (var (item2, cell2) in sheet._cells)
            {
                if (cell2.Tree != null && !hashSet.Contains((sheet, item2)))
                {
                    cell2.CalcGen = _gen;
                }
            }
        }

        foreach (var (worksheet2, key2) in hashSet)
        {
            if (worksheet2._cells.TryGetValue(key2, out Cell? value3) && value3.Tree != null)
            {
                Calc(worksheet2, value3);
            }
        }
    }

    private void BuildGraph()
    {
        _cellDeps.Clear();
        _rangeDeps.Clear();
        _volatile.Clear();
        foreach (Worksheet sheet in _sheets)
        {
            foreach (var (item, cell2) in sheet._cells)
            {
                (Worksheet s, CellAddress a) me;
                if (!(cell2.Tree == null))
                {
                    me = (s: sheet, a: item);
                    Walk(cell2.Tree, sheet, 0);
                }

                void Walk(Node n, Worksheet ctx, int depth)
                {
                    if (!(n is RefNode refNode))
                    {
                        if (!(n is RangeNode rangeNode))
                        {
                            if (!(n is NameNode nameNode))
                            {
                                if (n is FuncNode funcNode)
                                {
                                    if (s_volatile.Contains(funcNode.Name))
                                    {
                                        _volatile.Add(me);
                                    }

                                    {
                                        foreach (Node arg in funcNode.Args)
                                        {
                                            Walk(arg, ctx, depth);
                                        }

                                        return;
                                    }
                                }

                                if (!(n is UnaryNode unaryNode))
                                {
                                    if (!(n is PercentNode percentNode))
                                    {
                                        if (!(n is ParenNode parenNode))
                                        {
                                            if (n is BinaryNode binaryNode)
                                            {
                                                Walk(binaryNode.Left, ctx, depth);
                                                Walk(binaryNode.Right, ctx, depth);
                                            }
                                        }
                                        else
                                        {
                                            Walk(parenNode.Inner, ctx, depth);
                                        }
                                    }
                                    else
                                    {
                                        Walk(percentNode.Operand, ctx, depth);
                                    }
                                }
                                else
                                {
                                    Walk(unaryNode.Operand, ctx, depth);
                                }
                            }
                            else if (depth < 8)
                            {
                                DefinedName? definedName = FindName(nameNode.Name);
                                if (definedName is not null)
                                {
                                    try
                                    {
                                        Walk(FormulaParser.Parse(definedName.RefersTo.TrimStart('=')), ctx, depth + 1);
                                    }
                                    catch (FormatException)
                                    {
                                    }
                                }
                            }
                        }
                        else
                        {
                            Worksheet? worksheet = ((rangeNode.From.Sheet == null) ? ctx : FindSheet(rangeNode.From.Sheet));
                            if (worksheet != null)
                            {
                                _rangeDeps.Add((worksheet, new CellRange(
                                    new CellAddress(rangeNode.From.Row, rangeNode.From.Col),
                                    new CellAddress(rangeNode.To.Row, rangeNode.To.Col)), me));
                            }
                        }
                    }
                    else
                    {
                        Worksheet? worksheet2 = ((refNode.Sheet == null) ? ctx : FindSheet(refNode.Sheet));
                        if (worksheet2 != null)
                        {
                            (Worksheet, CellAddress) key = (worksheet2, new CellAddress(refNode.Row, refNode.Col));
                            if (!_cellDeps.TryGetValue(key, out var value))
                            {
                                value = (_cellDeps[key] = new List<(Worksheet, CellAddress)>());
                            }

                            value.Add(me);
                        }
                    }
                }
            }
        }

        _graphDirty = false;
    }

    public void DefineName(string name, string refersTo)
    {
        name = name.Trim();
        if (!IsValidName(name))
        {
            throw new ArgumentException("\"" + name + "\" can't be a name (use letters, digits, _ and ., starting with a letter, and not like a cell address).");
        }

        _names.RemoveAll((DefinedName n) => n.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        _names.Add(new DefinedName(name, refersTo.TrimStart('=')));
        MarkFull();
        OnChanged();
    }

    public void RemoveName(string name)
    {
        if (_names.RemoveAll((DefinedName n) => n.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            MarkFull();
            OnChanged();
        }
    }

    public DefinedName? FindName(string name)
    {
        return _names.FirstOrDefault((DefinedName n) => n.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsValidName(string name)
    {
        int length = name.Length;
        CellAddress a;
        return length > 0
            && length <= 255
            && (char.IsLetter(name[0]) || name[0] == '_')
            && name.All((char ch) => char.IsLetterOrDigit(ch) || ch == '.' || ch == '_')
            && !CellAddress.TryParse(name, out a)
            && !name.Equals("TRUE", StringComparison.OrdinalIgnoreCase)
            && !name.Equals("FALSE", StringComparison.OrdinalIgnoreCase);
    }

    public (Worksheet Sheet, CellRange Range)? ResolveName(string name, Worksheet context)
    {
        DefinedName? definedName = FindName(name);
        if (definedName is null)
        {
            return null;
        }

        try
        {
            Node node = FormulaParser.Parse(definedName.RefersTo);
            if (node is RefNode cell)
            {
                Worksheet? sheet = cell.Sheet == null ? context : FindSheet(cell.Sheet);
                return sheet == null ? null : (sheet, CellRange.Of(new CellAddress(cell.Row, cell.Col)));
            }

            if (node is RangeNode range)
            {
                Worksheet? sheet = range.From.Sheet == null ? context : FindSheet(range.From.Sheet);
                return sheet == null ? null : (sheet, new CellRange(
                    new CellAddress(range.From.Row, range.From.Col),
                    new CellAddress(range.To.Row, range.To.Col)));
            }
        }
        catch (FormatException)
        {
        }

        return null;
    }

    private void RenameInNames(string oldName, string newName)
    {
        for (int i = 0; i < _names.Count; i++)
        {
            try
            {
                Node n = FormulaParser.Rewrite(FormulaParser.Parse(_names[i].RefersTo), (RefNode r) => (r.Sheet != null
                    && r.Sheet.Equals(oldName, StringComparison.OrdinalIgnoreCase)) ? r with
                    {
                        Sheet = newName
                    } : r);
                _names[i] = _names[i] with
                {
                    RefersTo = FormulaParser.Write(n)
                };
            }
            catch (FormatException)
            {
            }
        }
    }

    internal void AdjustNames(Worksheet target, bool rows, int at, int delta)
    {
        for (int i = 0; i < _names.Count; i++)
        {
            try
            {
                Node n = AdjustNode(FormulaParser.Parse(_names[i].RefersTo), _sheets[0], target, rows, at, delta);
                _names[i] = _names[i] with
                {
                    RefersTo = FormulaParser.Write(n)
                };
            }
            catch (FormatException)
            {
            }
        }
    }

    internal void SetNamesSilently(IEnumerable<DefinedName> names)
    {
        _names.Clear();
        _names.AddRange(names);
        MarkFull();
    }

    public Workbook()
    {
        AddSheet();
    }

    public Worksheet AddSheet(string? name = null)
    {
        if (name == null)
        {
            name = NextName();
        }

        if (FindSheet(name) != null)
        {
            throw new ArgumentException("There's already a sheet called \"" + name + "\".");
        }

        Worksheet worksheet = new Worksheet(this, name);
        _sheets.Add(worksheet);
        MarkFull();
        OnChanged();
        return worksheet;
    }

    private string NextName()
    {
        int num = _sheets.Count + 1;
        while (FindSheet("Sheet" + num) != null)
        {
            num++;
        }

        return "Sheet" + num;
    }

    public Worksheet? FindSheet(string name)
    {
        return _sheets.FirstOrDefault((Worksheet s) => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public void RemoveSheet(Worksheet s)
    {
        if (_sheets.Count > 1 && _sheets.Remove(s))
        {
            MarkFull();
            OnChanged();
        }
    }

    public void MoveSheet(Worksheet s, int index)
    {
        if (_sheets.Remove(s))
        {
            _sheets.Insert(Math.Clamp(index, 0, _sheets.Count), s);
            OnChanged();
        }
    }

    internal void InsertSheet(int index, Worksheet s)
    {
        _sheets.Insert(Math.Clamp(index, 0, _sheets.Count), s);
        OnChanged();
    }

    public void BeginUpdate()
    {
        _suspend++;
    }

    public void EndUpdate()
    {
        if (_suspend > 0 && --_suspend == 0 && _pending)
        {
            OnChanged();
        }
    }

    internal void OnChanged()
    {
        if (_suspend > 0)
        {
            _pending = true;
            return;
        }

        _pending = false;
        if (AutoCalculate)
        {
            RecalculateChanged();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Recalculate()
    {
        ClearDirty();
        LastRecalcCount = 0;
        _gen++;
        foreach (Worksheet sheet in _sheets)
        {
            foreach (Cell item in sheet._cells.Values.ToList())
            {
                if (item.Tree != null)
                {
                    Calc(sheet, item);
                }
            }
        }
    }

    internal object? Calc(Worksheet sheet, Cell c)
    {
        if (c.Tree == null)
        {
            return c._value;
        }

        if (c.CalcGen == _gen)
        {
            return c._value;
        }

        if (c.Calculating)
        {
            return CellError.Circular;
        }

        c.Calculating = true;
        LastRecalcCount++;
        try
        {
            object? obj = new Evaluator(this, sheet).Eval(c.Tree);
            c._value = ((obj is RangeValue rangeValue) ? rangeValue.First() : obj);
            if (c._value is double d && (double.IsNaN(d) || double.IsInfinity(d)))
            {
                c._value = CellError.Num;
            }
        }
        catch (Exception)
        {
            c._value = CellError.Value;
        }
        finally
        {
            c.Calculating = false;
            c.CalcGen = _gen;
        }

        return c._value;
    }

    internal object? ValueOf(Worksheet sheet, int row, int col)
    {
        if (!sheet._cells.TryGetValue(new CellAddress(row, col), out Cell? value))
        {
            return null;
        }

        return (value.Tree != null) ? Calc(sheet, value) : value._value;
    }

    public object? Evaluate(string formula, Worksheet? sheet = null)
    {
        Worksheet sheet2 = sheet ?? _sheets[0];
        object? obj = new Evaluator(this, sheet2).Eval(FormulaParser.Parse(formula.TrimStart('=')));
        return (obj is RangeValue rangeValue) ? rangeValue.First() : obj;
    }

    internal void AdjustReferences(Worksheet target, bool rows, int at, int delta)
    {
        AdjustNames(target, rows, at, delta);
        foreach (Worksheet sheet in _sheets)
        {
            foreach (Cell value in sheet._cells.Values)
            {
                if (!(value.Tree == null))
                {
                    Node node = AdjustNode(value.Tree, sheet, target, rows, at, delta);
                    if (!(node == value.Tree))
                    {
                        value.Tree = node;
                        value._formula = FormulaParser.Write(node);
                    }
                }
            }
        }
    }

    private static Node AdjustNode(Node n, Worksheet own, Worksheet target, bool rows, int at, int delta)
    {
        RangeNode rangeNode2;
        int num;
        int num2;
        bool num3;
        if (!(n is RefNode refNode))
        {
            if (!(n is RangeNode rangeNode))
            {
                if (n is UnaryNode unaryNode)
                {
                    UnaryNode unaryNode2 = unaryNode;
                    Node node = AdjustNode(unaryNode2.Operand, own, target, rows, at, delta);
                    return (node == unaryNode2.Operand) ? unaryNode2 : unaryNode2 with
                    {
                        Operand = node
                    };
                }

                if (n is PercentNode percentNode)
                {
                    PercentNode percentNode2 = percentNode;
                    Node node2 = AdjustNode(percentNode2.Operand, own, target, rows, at, delta);
                    return (node2 == percentNode2.Operand) ? percentNode2 : percentNode2 with
                    {
                        Operand = node2
                    };
                }

                if (n is ParenNode parenNode)
                {
                    ParenNode parenNode2 = parenNode;
                    Node node3 = AdjustNode(parenNode2.Inner, own, target, rows, at, delta);
                    return (node3 == parenNode2.Inner) ? parenNode2 : parenNode2 with
                    {
                        Inner = node3
                    };
                }

                if (n is BinaryNode binaryNode)
                {
                    BinaryNode binaryNode2 = binaryNode;
                    Node node4 = AdjustNode(binaryNode2.Left, own, target, rows, at, delta);
                    Node node5 = AdjustNode(binaryNode2.Right, own, target, rows, at, delta);
                    return (node4 == binaryNode2.Left && node5 == binaryNode2.Right) ? binaryNode2 : binaryNode2 with
                    {
                        Left = node4,
                        Right = node5
                    };
                }

                if (n is FuncNode funcNode)
                {
                    FuncNode funcNode2 = funcNode;
                    List<Node> list = funcNode2.Args.Select((Node a) => AdjustNode(a, own, target, rows, at, delta)).ToList();
                    return list.SequenceEqual(funcNode2.Args) ? funcNode2 : funcNode2 with
                    {
                        Args = list
                    };
                }
            }
            else
            {
                rangeNode2 = rangeNode;
                if (Hits(rangeNode2.From))
                {
                    num = Key(rangeNode2.From);
                    num2 = Key(rangeNode2.To);
                    if (!rows)
                    {
                        if (rangeNode2.From.Col == 0)
                        {
                            num3 = rangeNode2.To.Col == 16383;
                            goto IL_0184;
                        }
                    }
                    else if (rangeNode2.From.Row == 0)
                    {
                        num3 = rangeNode2.To.Row == 1048575;
                        goto IL_0184;
                    }

                    goto IL_0196;
                }
            }
        }
        else
        {
            RefNode refNode2 = refNode;
            if (Hits(refNode2))
            {
                Node result;
                if (Deleted(Key(refNode2)))
                {
                    result = new ErrNode(CellError.Ref);
                }
                else
                {
                    result = ((Key(refNode2) >= at) ? With(refNode2, Move(Key(refNode2))) : refNode2);
                }

                return result;
            }
        }

        return n;
    IL_0184:
        if (num3)
        {
            return rangeNode2;
        }

        goto IL_0196;
    IL_0196:
        if (delta < 0)
        {
            int num4 = at;
            int num5 = at - delta - 1;
            if (num >= num4 && num2 <= num5)
            {
                return new ErrNode(CellError.Ref);
            }

            int k;
            if (num > num5)
            {
                k = num + delta;
            }
            else
            {
                k = ((num >= num4) ? num4 : num);
            }

            int k2;
            if (num2 > num5)
            {
                k2 = num2 + delta;
            }
            else
            {
                k2 = ((num2 >= num4) ? (num4 - 1) : num2);
            }

            return new RangeNode(With(rangeNode2.From, k), With(rangeNode2.To, k2));
        }

        return new RangeNode(
            With(rangeNode2.From, (num >= at) ? (num + delta) : num),
            With(rangeNode2.To, (num2 >= at) ? (num2 + delta) : num2));
        bool Deleted(int num6)
        {
            return delta < 0 && num6 >= at && num6 < at - delta;
        }

        bool Hits(RefNode r)
        {
            return ((r.Sheet == null) ? own : own.Workbook.FindSheet(r.Sheet)) == target;
        }

        int Key(RefNode r)
        {
            return rows ? r.Row : r.Col;
        }

        int Move(int num6)
        {
            return (num6 >= at) ? (num6 + delta) : num6;
        }

        RefNode With(RefNode r, int num6)
        {
            return rows ? r with
            {
                Row = num6
            } : r with
            {
                Col = num6
            };
        }
    }

    internal void RenameReferences(string oldName, string newName)
    {
        MarkFull();
        RenameInNames(oldName, newName);
        foreach (Worksheet sheet in _sheets)
        {
            foreach (Cell value in sheet._cells.Values)
            {
                if (!(value.Tree == null))
                {
                    value._formula = FormulaParser.Write(value.Tree = FormulaParser.Rewrite(value.Tree, (RefNode r) => (r.Sheet != null
                        && r.Sheet.Equals(oldName, StringComparison.OrdinalIgnoreCase)) ? r with
                        {
                            Sheet = newName
                        } : r));
                }
            }
        }
    }
}
