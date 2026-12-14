using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace XUI.Spreadsheet;

public sealed partial class Worksheet
{
    internal readonly HashSet<int> _hiddenRows = new HashSet<int>();

    internal readonly HashSet<int> _hiddenCols = new HashSet<int>();

    internal readonly HashSet<int> _filteredRows = new HashSet<int>();

    internal HashSet<int>? _hiddenUnion;

    internal readonly List<CellRange> _merges = new List<CellRange>();

    internal readonly Dictionary<CellAddress, string> _notes = new Dictionary<CellAddress, string>();

    internal readonly List<DataValidation> _validations = new List<DataValidation>();

    internal readonly List<ConditionalFormat> _formats = new List<ConditionalFormat>();

    internal readonly Dictionary<int, HashSet<string>> _filters = new Dictionary<int, HashSet<string>>();

    internal CellRange? _filterRange;

    private int _cfStamp = -1;

    private readonly Dictionary<ConditionalFormat, (List<double> Sorted, double Avg, Dictionary<string, int> Counts)> _cfStats = new Dictionary<ConditionalFormat, (List<double>, double, Dictionary<string, int>)>();

    internal readonly Dictionary<CellAddress, Cell> _cells = new Dictionary<CellAddress, Cell>();

    internal readonly SortedDictionary<int, int> _colWidths = new SortedDictionary<int, int>();

    internal readonly SortedDictionary<int, int> _rowHeights = new SortedDictionary<int, int>();

    private string _name;

    private int _frozenRows;

    private int _frozenCols;

    public IReadOnlyCollection<int> HiddenRows => HiddenRowSet();

    public IReadOnlyCollection<int> HiddenColumns => _hiddenCols;

    public IReadOnlyList<CellRange> MergedRanges => _merges;

    public IReadOnlyDictionary<CellAddress, string> Notes => _notes;

    public IReadOnlyList<DataValidation> Validations => _validations;

    public IReadOnlyList<ConditionalFormat> ConditionalFormats => _formats;

    public CellRange? AutoFilterRange => _filterRange;

    public IReadOnlyDictionary<int, HashSet<string>> ColumnFilters => _filters;

    public Workbook Workbook
 { get; }

    public string Name
    {
        get
        {
            return _name;
        }
        set
        {
            string v = (value ?? "").Trim();
            if (v.Length == 0 || Workbook.Sheets.Any((Worksheet s) => s != this && s.Name.Equals(v, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException("There's already a sheet called \"" + v + "\".");
            }

            Workbook.RenameReferences(_name, v);
            _name = v;
            Workbook.OnChanged();
        }
    }

    public int DefaultColumnWidth { get; set; } = 90;

    public int DefaultRowHeight { get; set; } = 24;

    public int FrozenRows
    {
        get
        {
            return _frozenRows;
        }
        set
        {
            _frozenRows = Math.Max(0, value);
            Workbook.OnChanged();
        }
    }

    public int FrozenColumns
    {
        get
        {
            return _frozenCols;
        }
        set
        {
            _frozenCols = Math.Max(0, value);
            Workbook.OnChanged();
        }
    }

    public bool ShowGridLines { get; set; } = true;

    internal static string DateFormat => ToExcelDate(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern);

    internal static string CurrencyFormat
    {
        get
        {
            NumberFormatInfo numberFormat = CultureInfo.CurrentCulture.NumberFormat;
            string text = (numberFormat.CurrencySymbol.Any(char.IsLetter)
                ? ("\"" + numberFormat.CurrencySymbol + "\"")
                : numberFormat.CurrencySymbol);
            int currencyPositivePattern = numberFormat.CurrencyPositivePattern;
            return (currencyPositivePattern == 1 || currencyPositivePattern == 3)
                ? ("#,##0.00" + ((numberFormat.CurrencyPositivePattern == 3) ? " " : "") + text)
                : (text + ((numberFormat.CurrencyPositivePattern == 2) ? " " : "") + "#,##0.00");
        }
    }

    public CellRange UsedRange
    {
        get
        {
            if (_cells.Count == 0)
            {
                return new CellRange(0, 0, 0, 0);
            }

            return new CellRange(
                _cells.Keys.Min((CellAddress k) => k.Row),
                _cells.Keys.Min((CellAddress k) => k.Col),
                _cells.Keys.Max((CellAddress k) => k.Row),
                _cells.Keys.Max((CellAddress k) => k.Col));
        }
    }

    public IEnumerable<KeyValuePair<CellAddress, Cell>> Cells => _cells;

    public bool IsRowHidden(int row)
    {
        return _hiddenRows.Contains(row) || _filteredRows.Contains(row);
    }

    public bool IsColumnHidden(int col)
    {
        return _hiddenCols.Contains(col);
    }

    internal HashSet<int> HiddenRowSet()
    {
        if (_filteredRows.Count == 0)
        {
            return _hiddenRows;
        }

        HashSet<int> hiddenUnion = _hiddenUnion;
        HashSet<int> hashSet = hiddenUnion;
        if (hashSet == null)
        {
            HashSet<int> hashSet2 = new HashSet<int>();
            foreach (int hiddenRow in _hiddenRows)
            {
                hashSet2.Add(hiddenRow);
            }

            foreach (int filteredRow in _filteredRows)
            {
                hashSet2.Add(filteredRow);
            }

            hashSet = (_hiddenUnion = hashSet2);
        }

        return hashSet;
    }

    public void SetRowsHidden(int first, int last, bool hidden)
    {
        for (int i = first; i <= last && i < 1048576; i++)
        {
            if (hidden)
            {
                _hiddenRows.Add(i);
            }
            else
            {
                _hiddenRows.Remove(i);
            }
        }

        _hiddenUnion = null;
        Workbook.OnChanged();
    }

    public void SetColumnsHidden(int first, int last, bool hidden)
    {
        for (int i = first; i <= last && i < 16384; i++)
        {
            if (hidden)
            {
                _hiddenCols.Add(i);
            }
            else
            {
                _hiddenCols.Remove(i);
            }
        }

        Workbook.OnChanged();
    }

    public CellRange? GetMergeAt(CellAddress a)
    {
        foreach (CellRange merge in _merges)
        {
            if (merge.Contains(a))
            {
                return merge;
            }
        }

        return null;
    }

    public void Merge(CellRange r)
    {
        if (r.IsSingle)
        {
            return;
        }

        _merges.RemoveAll((CellRange m) => Overlaps(m, r));
        foreach (CellAddress item in _cells.Keys.Where((CellAddress k) => r.Contains(k) && k != r.TopLeft).ToList())
        {
            Cell cell = _cells[item];
            cell._value = null;
            cell._formula = null;
            cell.Tree = null;
            if (cell.IsEmpty)
            {
                _cells.Remove(item);
            }

            Workbook.MarkDirty(this, item, formulaChanged: true);
        }

        _merges.Add(r);
        Workbook.OnChanged();
    }

    public void Unmerge(CellRange r)
    {
        if (_merges.RemoveAll((CellRange m) => Overlaps(m, r)) > 0)
        {
            Workbook.OnChanged();
        }
    }

    internal static bool Overlaps(CellRange a, CellRange b)
    {
        return a.Left <= b.Right && b.Left <= a.Right && a.Top <= b.Bottom && b.Top <= a.Bottom;
    }

    public string? GetNote(CellAddress a)
    {
        return _notes.GetValueOrDefault(a);
    }

    public void SetNote(CellAddress a, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            _notes.Remove(a);
        }
        else
        {
            _notes[a] = text;
        }

        Workbook.OnChanged();
    }

    public void AddValidation(DataValidation v)
    {
        _validations.RemoveAll((DataValidation x) => x.Range == v.Range);
        _validations.Add(v);
        Workbook.OnChanged();
    }

    public void RemoveValidation(CellRange r)
    {
        if (_validations.RemoveAll((DataValidation v) => Overlaps(v.Range, r)) > 0)
        {
            Workbook.OnChanged();
        }
    }

    public DataValidation? GetValidation(CellAddress a)
    {
        return _validations.LastOrDefault((DataValidation v) => v.Range.Contains(a));
    }

    public List<string> GetListItems(DataValidation v)
    {
        if (v.Value1.StartsWith('='))
        {
            try
            {
                Node n = FormulaParser.Parse(v.Value1.Substring(1));
                object obj = new Evaluator(Workbook, this).Eval(n);
                if (obj is RangeValue rangeValue)
                {
                    return (from x in rangeValue.All()
                            select Evaluator.Text(x.V) into s
                            where s.Length > 0
                            select s).ToList();
                }

                int num = 1;
                List<string> list = new List<string>(num);
                CollectionsMarshal.SetCount(list, num);
                CollectionsMarshal.AsSpan(list)[0] = Evaluator.Text(obj);
                return list;
            }
            catch (FormatException)
            {
                return new List<string>();
            }
        }

        return v.Value1.Split(new char[2] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }

    public string? Validate(CellAddress a, string input)
    {
        DataValidation v = GetValidation(a);
        if (v == null || v.Type == ValidationType.Any)
        {
            return null;
        }

        if (input.Length == 0)
        {
            return v.AllowBlank ? null : Msg("This cell can't be empty.");
        }

        if (input.StartsWith('=') && v.Type != ValidationType.Custom)
        {
            return null;
        }

        switch (v.Type)
        {
            case ValidationType.List:
                return GetListItems(v).Any((string i) => i.Equals(input.Trim(), StringComparison.CurrentCultureIgnoreCase))
                    ? null
                    : Msg("Pick a value from the list.");
            case ValidationType.WholeNumber:
            case ValidationType.Decimal:
            case ValidationType.Date:
                {
                    double? num3;
                    if (v.Type != ValidationType.Date)
                    {
                        num3 = (double.TryParse(input.TrimEnd('%'), NumberStyles.Any, CultureInfo.CurrentCulture, out var result)
                            ? new double?(result / (double)((!input.EndsWith('%')) ? 1 : 100))
                            : ((double?)null));
                    }
                    else
                    {
                        num3 = (DateTime.TryParse(input, CultureInfo.CurrentCulture, DateTimeStyles.None, out var result2)
                            ? new double?(result2.ToOADate())
                            : ((double?)null));
                    }

                    string value2;
                    if (v.Type == ValidationType.WholeNumber)
                    {
                        value2 = "a whole number";
                    }
                    else
                    {
                        value2 = ((v.Type == ValidationType.Date) ? "a date" : "a number");
                    }

                    if (!num3.HasValue || (v.Type == ValidationType.WholeNumber && num3 != Math.Floor(num3.Value)))
                    {
                        return Msg($"Enter {value2} {Range()}.");
                    }

                    double? num4 = Num(v.Value1);
                    double? num5 = Num(v.Value2);
                    if (!num4.HasValue)
                    {
                        return null;
                    }

                    return Compare(num3.Value, num4.Value, num5 ?? num4.Value) ? null : Msg($"Enter {value2} {Range()}.");
                }

            case ValidationType.TextLength:
                {
                    double? num = Num(v.Value1);
                    double? num2 = Num(v.Value2);
                    if (!num.HasValue)
                    {
                        return null;
                    }

                    return Compare(input.Length, num.Value, num2 ?? num.Value)
                        ? null
                        : Msg("The text must be " + Range() + " characters long.");
                }

            case ValidationType.Custom:
                {
                    string formula = FormulaParser.Offset(v.Value1.TrimStart('='), a.Row - v.Range.Top, a.Col - v.Range.Left);
                    Cell cell = (_cells.TryGetValue(a, out Cell value) ? value.Clone() : null);
                    Workbook.BeginUpdate();
                    SetInput(a, input);
                    object v2;
                    try
                    {
                        v2 = Workbook.Evaluate(formula, this);
                    }
                    catch (FormatException)
                    {
                        v2 = true;
                    }

                    if (cell != null)
                    {
                        _cells[a] = cell;
                    }
                    else
                    {
                        _cells.Remove(a);
                    }

                    Workbook.MarkDirty(this, a, formulaChanged: true);
                    Workbook.EndUpdateQuiet();
                    object obj = Evaluator.Bool(v2);
                    return (obj is bool && (bool)obj) ? null : Msg("That value isn't allowed here.");
                }

            default:
                return null;
        }

        bool Compare(double x, double lo, double hi)
        {
            ValidationOperator validationOperator = v.Operator;
            if (1 == 0)
            {
            }

            bool result3 = validationOperator switch
            {
                ValidationOperator.Between => x >= lo && x <= hi,
                ValidationOperator.NotBetween => x < lo || x > hi,
                ValidationOperator.Equal => x == lo,
                ValidationOperator.NotEqual => x != lo,
                ValidationOperator.Greater => x > lo,
                ValidationOperator.Less => x < lo,
                ValidationOperator.GreaterOrEqual => x >= lo,
                _ => x <= lo,
            };
            if (1 == 0)
            {
            }

            return result3;
        }

        string Msg(string fallback)
        {
            return (v.ErrorMessage.Length > 0) ? v.ErrorMessage : fallback;
        }

        double? Num(string s)
        {
            if (s.StartsWith('='))
            {
                try
                {
                    return Evaluator.Num(Workbook.Evaluate(s.Substring(1), this)) as double?;
                }
                catch (FormatException)
                {
                    return null;
                }
            }

            if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out var result3))
            {
                return result3;
            }

            if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out var result4))
            {
                return result4.ToOADate();
            }

            return null;
        }

        string Range()
        {
            ValidationOperator validationOperator = v.Operator;
            if (1 == 0)
            {
            }

            string result3 = validationOperator switch
            {
                ValidationOperator.Between => "between " + v.Value1.TrimStart('=') + " and " + v.Value2.TrimStart('='),
                ValidationOperator.NotBetween => "not between " + v.Value1.TrimStart('=') + " and " + v.Value2.TrimStart('='),
                ValidationOperator.Equal => "equal to " + v.Value1.TrimStart('='),
                ValidationOperator.NotEqual => "not " + v.Value1.TrimStart('='),
                ValidationOperator.Greater => "greater than " + v.Value1.TrimStart('='),
                ValidationOperator.Less => "less than " + v.Value1.TrimStart('='),
                ValidationOperator.GreaterOrEqual => "at least " + v.Value1.TrimStart('='),
                _ => "at most " + v.Value1.TrimStart('='),
            };
            if (1 == 0)
            {
            }

            return result3;
        }
    }

    public void AddConditionalFormat(ConditionalFormat f)
    {
        _formats.Add(f);
        Workbook.OnChanged();
    }

    public void RemoveConditionalFormats(CellRange r)
    {
        if (_formats.RemoveAll((ConditionalFormat f) => Overlaps(f.Range, r)) > 0)
        {
            Workbook.OnChanged();
        }
    }

    private (List<double> Sorted, double Avg, Dictionary<string, int> Counts) Stats(ConditionalFormat f)
    {
        if (_cfStamp != Workbook.Version)
        {
            _cfStats.Clear();
            _cfStamp = Workbook.Version;
        }

        if (_cfStats.TryGetValue(f, out (List<double>, double, Dictionary<string, int>) value))
        {
            return value;
        }

        List<double> list = new List<double>();
        Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
        foreach (var (a, cell2) in _cells)
        {
            if (f.Range.Contains(a) && cell2.Value != null)
            {
                if (cell2.Value is double item)
                {
                    list.Add(item);
                }

                string key = Evaluator.Text(cell2.Value);
                dictionary[key] = dictionary.GetValueOrDefault(key) + 1;
            }
        }

        list.Sort();
        value = (list, (list.Count == 0) ? 0.0 : list.Average(), dictionary);
        _cfStats[f] = value;
        return value;
    }

    public ConditionalResult? EvaluateConditional(CellAddress a)
    {
        if (_formats.Count == 0)
        {
            return null;
        }

        Color backColor = Color.Empty;
        Color foreColor = Color.Empty;
        Color barColor = Color.Empty;
        bool? bold = null;
        bool? italic = null;
        float barFraction = 0f;
        bool flag = false;
        object value = GetValue(a);
        foreach (ConditionalFormat format in _formats)
        {
            if (!format.Range.Contains(a))
            {
                continue;
            }

            bool flag2 = false;
            switch (format.Type)
            {
                case ConditionType.ColorScale2:
                case ConditionType.ColorScale3:
                    if (value is double num8)
                    {
                        (List<double>, double, Dictionary<string, int>) tuple3 = Stats(format);
                        if (tuple3.Item1.Count != 0)
                        {
                            double num9 = tuple3.Item1[0];
                            List<double> item2 = tuple3.Item1;
                            double num10 = item2[item2.Count - 1];
                            double num11 = ((num10 == num9) ? 0.5 : ((num8 - num9) / (num10 - num9)));
                            if (format.Type == ConditionType.ColorScale2)
                            {
                                backColor = Lerp(format.MinColor, format.MaxColor, num11);
                            }
                            else
                            {
                                backColor = ((num11 < 0.5)
                                    ? Lerp(format.MinColor, format.MidColor, num11 * 2.0)
                                    : Lerp(format.MidColor, format.MaxColor, (num11 - 0.5) * 2.0));
                            }

                            flag = true;
                            continue;
                        }
                    }

                    break;
                case ConditionType.DataBar:
                    if (value is double num)
                    {
                        (List<double>, double, Dictionary<string, int>) tuple = Stats(format);
                        if (tuple.Item1.Count != 0)
                        {
                            double num2 = Math.Min(0.0, tuple.Item1[0]);
                            List<double> item = tuple.Item1;
                            double num3 = item[item.Count - 1];
                            barFraction = ((num3 <= num2) ? 0f : ((float)Math.Clamp((num - num2) / (num3 - num2), 0.02, 1.0)));
                            barColor = format.BarColor;
                            flag = true;
                            continue;
                        }
                    }

                    break;
                case ConditionType.CellValue:
                    flag2 = CompareValue(value, format);
                    break;
                case ConditionType.TextContains:
                    flag2 = value != null && Evaluator.Text(value).Contains(format.Value1, StringComparison.CurrentCultureIgnoreCase);
                    break;
                case ConditionType.Top:
                case ConditionType.Bottom:
                    if (value is double num6)
                    {
                        (List<double>, double, Dictionary<string, int>) tuple2 = Stats(format);
                        int num7 = (format.Percent
                            ? Math.Max(1, (int)Math.Floor((double)(tuple2.Item1.Count * format.Rank) / 100.0))
                            : format.Rank);
                        if (tuple2.Item1.Count != 0)
                        {
                            flag2 = ((format.Type == ConditionType.Top)
                                ? (num6 >= tuple2.Item1[Math.Max(0, tuple2.Item1.Count - num7)])
                                : (num6 <= tuple2.Item1[Math.Min(tuple2.Item1.Count - 1, num7 - 1)]));
                        }
                    }

                    break;
                case ConditionType.AboveAverage:
                    flag2 = value is double num5 && num5 > Stats(format).Avg;
                    break;
                case ConditionType.BelowAverage:
                    flag2 = value is double num4 && num4 < Stats(format).Avg;
                    break;
                case ConditionType.Duplicate:
                    flag2 = value != null && Stats(format).Counts.GetValueOrDefault(Evaluator.Text(value)) > 1;
                    break;
                case ConditionType.Unique:
                    flag2 = value != null && Stats(format).Counts.GetValueOrDefault(Evaluator.Text(value)) == 1;
                    break;
                case ConditionType.Blanks:
                    flag2 = value == null || (value is string text && text.Length == 0);
                    break;
                case ConditionType.Errors:
                    flag2 = value is CellError;
                    break;
                case ConditionType.Formula:
                    {
                        string formula = FormulaParser.Offset(
                            format.Value1.TrimStart('='),
                            a.Row - format.Range.Top,
                            a.Col - format.Range.Left);
                        try
                        {
                            object obj = Evaluator.Bool(Workbook.Evaluate(formula, this));
                            flag2 = obj is bool && (bool)obj;
                        }
                        catch (FormatException)
                        {
                        }

                        break;
                    }
            }

            if (flag2)
            {
                flag = true;
                if (!format.BackColor.IsEmpty)
                {
                    backColor = format.BackColor;
                }

                if (!format.ForeColor.IsEmpty)
                {
                    foreColor = format.ForeColor;
                }

                if (format.Bold.HasValue)
                {
                    bold = format.Bold;
                }

                if (format.Italic.HasValue)
                {
                    italic = format.Italic;
                }

                if (format.StopIfTrue)
                {
                    break;
                }
            }
        }

        return flag
            ? new ConditionalResult?(new ConditionalResult(backColor, foreColor, bold, italic, barFraction, barColor))
            : ((ConditionalResult?)null);
    }

    private bool CompareValue(object? value, ConditionalFormat f)
    {
        if (value == null)
        {
            return false;
        }

        object b = Operand(f.Value1);
        object b2 = Operand(f.Value2);
        int num = Evaluator.Compare(value, b);
        int num2 = Evaluator.Compare(value, b2);
        ValidationOperator validationOperator = f.Operator;
        if (1 == 0)
        {
        }

        bool result = validationOperator switch
        {
            ValidationOperator.Between => num >= 0 && num2 <= 0,
            ValidationOperator.NotBetween => num < 0 || num2 > 0,
            ValidationOperator.Equal => num == 0,
            ValidationOperator.NotEqual => num != 0,
            ValidationOperator.Greater => num > 0,
            ValidationOperator.Less => num < 0,
            ValidationOperator.GreaterOrEqual => num >= 0,
            _ => num <= 0,
        };
        if (1 == 0)
        {
        }

        return result;
        object? Operand(string s)
        {
            if (s.StartsWith('='))
            {
                try
                {
                    return Workbook.Evaluate(s.Substring(1), this);
                }
                catch (FormatException)
                {
                    return null;
                }
            }

            double result2;
            return double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out result2) ? ((object)result2) : s;
        }
    }

    private static Color Lerp(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return Color.FromArgb(
            (int)((double)(int)a.R + (double)(b.R - a.R) * t),
            (int)((double)(int)a.G + (double)(b.G - a.G) * t),
            (int)((double)(int)a.B + (double)(b.B - a.B) * t));
    }

    public void SetAutoFilter(CellRange? table)
    {
        _filterRange = table;
        _filters.Clear();
        _filteredRows.Clear();
        _hiddenUnion = null;
        Workbook.OnChanged();
    }

    public void SetColumnFilter(int col, IEnumerable<string>? values)
    {
        if (_filterRange.HasValue)
        {
            if (values == null)
            {
                _filters.Remove(col);
            }
            else
            {
                _filters[col] = new HashSet<string>(values, StringComparer.CurrentCultureIgnoreCase);
            }

            ApplyFilter();
            Workbook.OnChanged();
        }
    }

    public int FilterBottom()
    {
        CellRange? filterRange = _filterRange;
        CellRange fr;
        if (filterRange.HasValue)
        {
            fr = filterRange.GetValueOrDefault();
            if (true)
            {
                int i;
                for (i = fr.Bottom; i < 1048575 && Filled(i + 1); i++)
                {
                }

                return i;
            }
        }

        return -1;
        bool Filled(int r)
        {
            for (int j = fr.Left; j <= fr.Right; j++)
            {
                if (GetValue(new CellAddress(r, j)) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public List<string> FilterValues(int col)
    {
        CellRange? filterRange = _filterRange;
        if (filterRange.HasValue)
        {
            CellRange valueOrDefault = filterRange.GetValueOrDefault();
            if (true)
            {
                int num = FilterBottom();
                HashSet<string> hashSet = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
                for (int i = valueOrDefault.Top + 1; i <= num; i++)
                {
                    hashSet.Add(GetText(new CellAddress(i, col)));
                }

                return (from s in hashSet
                        orderby s.Length == 0, double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out var result)
                            ? result
                            : double.MaxValue
                        select s).ThenBy((string s) => s, StringComparer.CurrentCultureIgnoreCase).ToList();
            }
        }

        return new List<string>();
    }

    internal void ApplyFilter()
    {
        _filteredRows.Clear();
        _hiddenUnion = null;
        CellRange? filterRange = _filterRange;
        if (!filterRange.HasValue)
        {
            return;
        }

        CellRange valueOrDefault = filterRange.GetValueOrDefault();
        if (_filters.Count == 0)
        {
            return;
        }

        int num = FilterBottom();
        for (int i = valueOrDefault.Top + 1; i <= num; i++)
        {
            foreach (var (col, hashSet2) in _filters)
            {
                if (!hashSet2.Contains(GetText(new CellAddress(i, col))))
                {
                    _filteredRows.Add(i);
                    break;
                }
            }
        }
    }

    private void ShiftFeatures(bool rows, int at, int delta)
    {
        HashSet<int> hashSet = (rows ? _hiddenRows : _hiddenCols);
        List<int> list = hashSet.Where((int k) => !Gone(k)).Select(Move).ToList();
        hashSet.Clear();
        foreach (int item in list)
        {
            hashSet.Add(item);
        }

        if (rows)
        {
            List<int> list2 = _filteredRows.Where((int k) => !Gone(k)).Select(Move).ToList();
            _filteredRows.Clear();
            foreach (int item2 in list2)
            {
                _filteredRows.Add(item2);
            }

            _hiddenUnion = null;
        }

        List<CellRange> collection = (from m in _merges.Select(ShiftRange)
                                      where m.HasValue && !m.GetValueOrDefault().IsSingle
                                      select m.Value).ToList();
        _merges.Clear();
        _merges.AddRange(collection);
        Dictionary<CellAddress, string> dictionary = _notes.Where((KeyValuePair<CellAddress, string> kv) => !Gone(rows
            ? kv.Key.Row
            : kv.Key.Col)).ToDictionary((KeyValuePair<CellAddress, string> kv) => rows ? kv.Key with
        {
            Row = Move(kv.Key.Row)
        } : kv.Key with
        {
            Col = Move(kv.Key.Col)
        }, (KeyValuePair<CellAddress, string> kv) => kv.Value);
        _notes.Clear();
        foreach (KeyValuePair<CellAddress, string> item3 in dictionary)
        {
            _notes[item3.Key] = item3.Value;
        }

        List<DataValidation> collection2 = (from v in _validations
                                            select (v: v, r: ShiftRange(v.Range)) into x
                                            where x.r.HasValue
                                            select x.v with
                                            {
                                                Range = x.r.Value
                                            }).ToList();
        _validations.Clear();
        _validations.AddRange(collection2);
        List<ConditionalFormat> collection3 = (from v in _formats
                                               select (v: v, r: ShiftRange(v.Range)) into x
                                               where x.r.HasValue
                                               select x.v with
                                               {
                                                   Range = x.r.Value
                                               }).ToList();
        _formats.Clear();
        _formats.AddRange(collection3);
        CellRange? filterRange = _filterRange;
        if (filterRange.HasValue)
        {
            CellRange valueOrDefault = filterRange.GetValueOrDefault();
            if (true)
            {
                _filterRange = ShiftRange(valueOrDefault);
            }
        }

        if (rows)
        {
            return;
        }

        Dictionary<int, HashSet<string>> dictionary2 = _filters
            .Where((KeyValuePair<int, HashSet<string>> kv) => !Gone(kv.Key))
            .ToDictionary((KeyValuePair<int, HashSet<string>> kv) => Move(kv.Key), (KeyValuePair<int, HashSet<string>> kv) => kv.Value);
        _filters.Clear();
        foreach (KeyValuePair<int, HashSet<string>> item4 in dictionary2)
        {
            _filters[item4.Key] = item4.Value;
        }

        bool Gone(int k)
        {
            return delta < 0 && k >= at && k < at - delta;
        }

        int Move(int k)
        {
            return (k >= at) ? (k + delta) : k;
        }

        CellRange? ShiftRange(CellRange r)
        {
            int num = (rows ? r.Top : r.Left);
            int num2 = (rows ? r.Bottom : r.Right);
            if (delta < 0)
            {
                int num3 = at;
                int num4 = at - delta - 1;
                if (num >= num3 && num2 <= num4)
                {
                    return null;
                }

                if (num > num4)
                {
                    num += delta;
                }
                else
                {
                    num = ((num >= num3) ? num3 : num);
                }

                if (num2 > num4)
                {
                    num2 += delta;
                }
                else
                {
                    num2 = ((num2 >= num3) ? (num3 - 1) : num2);
                }
            }
            else
            {
                if (num >= at)
                {
                    num += delta;
                }

                if (num2 >= at)
                {
                    num2 += delta;
                }
            }

            return rows ? r with
            {
                Top = num,
                Bottom = num2
            } : r with
            {
                Left = num,
                Right = num2
            };
        }
    }

    internal FeatureState SaveFeatures()
    {
        HashSet<int> hashSet = new HashSet<int>();
        foreach (int hiddenRow in _hiddenRows)
        {
            hashSet.Add(hiddenRow);
        }

        HashSet<int> hiddenRows = hashSet;
        HashSet<int> hashSet2 = new HashSet<int>();
        foreach (int hiddenCol in _hiddenCols)
        {
            hashSet2.Add(hiddenCol);
        }

        HashSet<int> hiddenCols = hashSet2;
        HashSet<int> hashSet3 = new HashSet<int>();
        foreach (int filteredRow in _filteredRows)
        {
            hashSet3.Add(filteredRow);
        }

        return new FeatureState(
            hiddenRows,
            hiddenCols,
            hashSet3,
            _merges.ToList(),
            new Dictionary<CellAddress, string>(_notes),
            _validations.ToList(),
            _formats.ToList(),
            _filterRange,
            _filters.ToDictionary(
                (KeyValuePair<int, HashSet<string>> kv) => kv.Key,
                (KeyValuePair<int, HashSet<string>> kv) => new HashSet<string>(kv.Value, StringComparer.CurrentCultureIgnoreCase)));
    }

    internal void LoadFeatures(FeatureState f)
    {
        _hiddenRows.Clear();
        _hiddenRows.UnionWith(f.HiddenRows);
        _hiddenCols.Clear();
        _hiddenCols.UnionWith(f.HiddenCols);
        _filteredRows.Clear();
        _filteredRows.UnionWith(f.FilteredRows);
        _hiddenUnion = null;
        _merges.Clear();
        _merges.AddRange(f.Merges);
        _notes.Clear();
        foreach (KeyValuePair<CellAddress, string> note in f.Notes)
        {
            _notes[note.Key] = note.Value;
        }

        _validations.Clear();
        _validations.AddRange(f.Validations);
        _formats.Clear();
        _formats.AddRange(f.Formats);
        _filterRange = f.Filter;
        _filters.Clear();
        foreach (KeyValuePair<int, HashSet<string>> filter in f.Filters)
        {
            _filters[filter.Key] = new HashSet<string>(filter.Value, StringComparer.CurrentCultureIgnoreCase);
        }
    }

    internal Worksheet(Workbook book, string name)
    {
        Workbook = book;
        _name = name;
    }

    public Cell? GetCell(CellAddress a)
    {
        return _cells.GetValueOrDefault(a);
    }

    public Cell? GetCell(string address)
    {
        return GetCell(CellAddress.Parse(address));
    }

    private Cell Ensure(CellAddress a)
    {
        if (!_cells.TryGetValue(a, out Cell value))
        {
            value = (_cells[a] = new Cell());
        }

        return value;
    }

    public object? GetValue(CellAddress a)
    {
        Cell value;
        return _cells.TryGetValue(a, out value) ? value.Value : null;
    }

    public object? GetValue(string address)
    {
        return GetValue(CellAddress.Parse(address));
    }

    public string GetInput(CellAddress a)
    {
        if (!_cells.TryGetValue(a, out Cell value))
        {
            return "";
        }

        if (value.Formula != null)
        {
            return "=" + value.Formula;
        }

        object value2 = value.Value;
        if (1 == 0)
        {
        }

        string result;
        if (value2 != null)
        {
            if (!(value2 is double num))
            {
                if (value2 is bool)
                {
                    result = (((bool)value2) ? "TRUE" : "FALSE");
                }
                else if (value2 is CellError cellError)
                {
                    result = cellError.Code;
                }
                else if (value2 is string text)
                {
                    result = ((text.Length > 0
                        && (text[0] == '=' || double.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out var _)))
                        ? ("'" + text)
                        : text);
                }
                else
                {
                    result = value.Value.ToString() ?? "";
                }
            }
            else if (IsDateFormat(value.Style.NumberFormat))
            {
                result = NumberFormatter.Format(num, value.Style.NumberFormat);
            }
            else
            {
                double num2 = num;
                if (value.Style.NumberFormat.Contains('%'))
                {
                    result = (num2 * 100.0).ToString("G15", CultureInfo.CurrentCulture) + "%";
                }
                else
                {
                    double num3 = num;
                    result = num3.ToString("G15", CultureInfo.CurrentCulture);
                }
            }
        }
        else
        {
            result = "";
        }

        if (1 == 0)
        {
        }

        return result;
    }

    public string GetText(CellAddress a)
    {
        Cell value;
        return _cells.TryGetValue(a, out value) ? NumberFormatter.Format(value.Value, value.Style.NumberFormat) : "";
    }

    public void SetValue(CellAddress a, object? value)
    {
        Cell cell = Ensure(a);
        cell._formula = null;
        cell.Tree = null;
        Cell cell2 = cell;
        if (1 == 0)
        {
        }

        object value2;
        if (value is int num)
        {
            value2 = (double)num;
        }
        else if (value is long num2)
        {
            value2 = (double)num2;
        }
        else if (value is float num3)
        {
            value2 = (double)num3;
        }
        else if (value is decimal num4)
        {
            value2 = (double)num4;
        }
        else
        {
            value2 = ((!(value is DateTime dateTime)) ? value : ((object)dateTime.ToOADate()));
        }

        if (1 == 0)
        {
        }

        cell2._value = value2;
        if (value is DateTime && cell.Style.NumberFormat == "General")
        {
            cell.Style = cell.Style with
            {
                NumberFormat = DateFormat
            };
        }

        Cleanup(a, cell);
        Workbook.MarkDirty(this, a, formulaChanged: true);
        Workbook.OnChanged();
    }

    public void SetValue(string address, object? value)
    {
        SetValue(CellAddress.Parse(address), value);
    }

    public void SetFormula(CellAddress a, string formula)
    {
        Cell cell = Ensure(a);
        formula = formula.TrimStart('=');
        cell._formula = formula;
        try
        {
            cell.Tree = FormulaParser.Parse(formula);
        }
        catch (FormatException)
        {
            cell.Tree = new ErrNode(CellError.Name);
        }

        Workbook.MarkDirty(this, a, formulaChanged: true);
        Workbook.OnChanged();
    }

    public void SetFormula(string address, string formula)
    {
        SetFormula(CellAddress.Parse(address), formula);
    }

    private static string ToExcelDate(string net)
    {
        return net.Replace("M", "m").Replace("tt", "AM/PM");
    }

    public void SetInput(CellAddress a, string text)
    {
        if (text == null)
        {
            text = "";
        }

        Cell cell = Ensure(a);
        if (text.Length > 1 && text[0] == '=')
        {
            SetFormula(a, text.Substring(1));
            return;
        }

        cell._formula = null;
        cell.Tree = null;
        CultureInfo currentCulture = CultureInfo.CurrentCulture;
        string text2 = text.Trim();
        if (cell.Style.NumberFormat == "@")
        {
            cell._value = ((text.Length == 0) ? null : text);
        }
        else if (text.Length == 0)
        {
            cell._value = null;
        }
        else if (text[0] == '\'')
        {
            cell._value = text.Substring(1);
        }
        else if (text2.Equals("TRUE", StringComparison.OrdinalIgnoreCase) || text2.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
        {
            cell._value = text2.Equals("TRUE", StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            CellError cellError = CellError.FromCode(text2);
            if (cellError != null)
            {
                cell._value = cellError;
            }
            else
            {
                if (text2.EndsWith('%'))
                {
                    string text3 = text2;
                    if (double.TryParse(text3.Substring(0, text3.Length - 1), NumberStyles.Number, currentCulture, out var result))
                    {
                        cell._value = result / 100.0;
                        if (!cell.Style.NumberFormat.Contains('%'))
                        {
                            cell.Style = cell.Style with
                            {
                                NumberFormat = (text2.Contains(currentCulture.NumberFormat.NumberDecimalSeparator) ? "0.00%" : "0%")
                            };
                        }

                        goto IL_03f7;
                    }
                }

                double result3;
                DateTime result4;
                DateTime result5;
                if (double.TryParse(text2, NumberStyles.Number | NumberStyles.AllowExponent, currentCulture, out var result2))
                {
                    cell._value = result2;
                }
                else if (double.TryParse(text2, NumberStyles.Currency, currentCulture, out result3)
                    && text2.Contains(currentCulture.NumberFormat.CurrencySymbol))
                {
                    cell._value = result3;
                    if (cell.Style.NumberFormat == "General")
                    {
                        cell.Style = cell.Style with
                        {
                            NumberFormat = CurrencyFormat
                        };
                    }
                }
                else if (LooksLikeTime(text2)
                    && DateTime.TryParse(text2, currentCulture, DateTimeStyles.NoCurrentDateDefault, out result4)
                    && result4.Date == DateTime.MinValue.Date)
                {
                    cell._value = result4.TimeOfDay.TotalDays;
                    if (cell.Style.NumberFormat == "General")
                    {
                        cell.Style = cell.Style with
                        {
                            NumberFormat = ((text2.Count((char ch) => ch == ':') == 2) ? "h:mm:ss" : "h:mm")
                        };
                    }
                }
                else if (text2.Any(char.IsDigit) && DateTime.TryParse(text2, currentCulture, DateTimeStyles.AllowWhiteSpaces, out result5))
                {
                    cell._value = result5.ToOADate();
                    if (cell.Style.NumberFormat == "General" || !IsDateFormat(cell.Style.NumberFormat))
                    {
                        cell.Style = cell.Style with
                        {
                            NumberFormat = ((result5.TimeOfDay == TimeSpan.Zero) ? DateFormat : (DateFormat + " h:mm"))
                        };
                    }
                }
                else
                {
                    cell._value = text;
                }
            }
        }

        goto IL_03f7;
    IL_03f7:
        Cleanup(a, cell);
        Workbook.MarkDirty(this, a, formulaChanged: true);
        Workbook.OnChanged();
    }

    public void SetInput(string address, string text)
    {
        SetInput(CellAddress.Parse(address), text);
    }

    private static bool LooksLikeTime(string t)
    {
        return t.Contains(':') && t.Length <= 11 && !t.Contains('/') && !t.Contains('-');
    }

    internal static bool IsDateFormat(string f)
    {
        if (f == "General" || f == "@")
        {
            return false;
        }

        StringBuilder stringBuilder = new StringBuilder();
        bool flag = false;
        foreach (char c in f)
        {
            if (c == '"')
            {
                flag = !flag;
            }
            else if (!flag)
            {
                stringBuilder.Append(char.ToLowerInvariant(c));
            }
        }

        string text = stringBuilder.ToString();
        return text.Contains('y')
            || text.Contains('d')
            || text.Contains('h')
            || (text.Contains('s') && !text.Contains('0'))
            || text.Contains("mmm");
    }

    private void Cleanup(CellAddress a, Cell c)
    {
        if (c.IsEmpty)
        {
            _cells.Remove(a);
        }
    }

    public void SetStyle(CellRange range, Func<CellStyle, CellStyle> change)
    {
        if (range.Count > 2000000)
        {
            return;
        }

        foreach (CellAddress item in range.Cells())
        {
            Cell cell = Ensure(item);
            cell.Style = change(cell.Style);
            Cleanup(item, cell);
        }

        Workbook.OnChanged();
    }

    public CellStyle GetStyle(CellAddress a)
    {
        Cell value;
        return _cells.TryGetValue(a, out value) ? value.Style : CellStyle.Default;
    }

    public void Clear(CellRange range, bool formats = false)
    {
        foreach (CellAddress item in _cells.Keys.Where(((CellRange)range).Contains).ToList())
        {
            Cell cell = _cells[item];
            cell._value = null;
            cell._formula = null;
            cell.Tree = null;
            if (formats)
            {
                cell.Style = CellStyle.Default;
            }

            Cleanup(item, cell);
            Workbook.MarkDirty(this, item, formulaChanged: true);
        }

        Workbook.OnChanged();
    }

    public int GetColumnWidth(int col)
    {
        return (!IsColumnHidden(col)) ? StoredColumnWidth(col) : 0;
    }

    public int StoredColumnWidth(int col)
    {
        int value;
        return _colWidths.TryGetValue(col, out value) ? value : DefaultColumnWidth;
    }

    public void SetColumnWidth(int col, int width)
    {
        if (width == DefaultColumnWidth)
        {
            _colWidths.Remove(col);
        }
        else
        {
            _colWidths[col] = Math.Clamp(width, 0, 2000);
        }

        Workbook.OnChanged();
    }

    public int GetRowHeight(int row)
    {
        return (!IsRowHidden(row)) ? StoredRowHeight(row) : 0;
    }

    public int StoredRowHeight(int row)
    {
        int value;
        return _rowHeights.TryGetValue(row, out value) ? value : DefaultRowHeight;
    }

    public void SetRowHeight(int row, int height)
    {
        if (height == DefaultRowHeight)
        {
            _rowHeights.Remove(row);
        }
        else
        {
            _rowHeights[row] = Math.Clamp(height, 0, 1000);
        }

        Workbook.OnChanged();
    }

    public long ColumnLeft(int col)
    {
        long num = (long)col * (long)DefaultColumnWidth;
        foreach (var (num4, num5) in _colWidths)
        {
            if (num4 >= col)
            {
                break;
            }

            if (!IsColumnHidden(num4))
            {
                num += num5 - DefaultColumnWidth;
            }
        }

        foreach (int hiddenCol in _hiddenCols)
        {
            if (hiddenCol < col)
            {
                num -= DefaultColumnWidth;
            }
        }

        return num;
    }

    public long RowTop(int row)
    {
        long num = (long)row * (long)DefaultRowHeight;
        foreach (var (num4, num5) in _rowHeights)
        {
            if (num4 >= row)
            {
                break;
            }

            if (!IsRowHidden(num4))
            {
                num += num5 - DefaultRowHeight;
            }
        }

        foreach (int item in HiddenRowSet())
        {
            if (item < row)
            {
                num -= DefaultRowHeight;
            }
        }

        return num;
    }

    public void InsertRows(int row, int count = 1)
    {
        Shift(rows: true, row, count);
    }

    public void DeleteRows(int row, int count = 1)
    {
        Shift(rows: true, row, -count);
    }

    public void InsertColumns(int col, int count = 1)
    {
        Shift(rows: false, col, count);
    }

    public void DeleteColumns(int col, int count = 1)
    {
        Shift(rows: false, col, -count);
    }

    private void Shift(bool rows, int at, int delta)
    {
        if (delta == 0)
        {
            return;
        }

        Dictionary<CellAddress, Cell> dictionary = new Dictionary<CellAddress, Cell>();
        foreach (KeyValuePair<CellAddress, Cell> cell in _cells)
        {
            cell.Deconstruct(out var key, out var value);
            CellAddress cellAddress = key;
            Cell value2 = value;
            int num = (rows ? cellAddress.Row : cellAddress.Col);
            if (delta < 0 && num >= at && num < at - delta)
            {
                continue;
            }

            int num2 = ((num >= at) ? (num + delta) : num);
            if (num2 >= 0 && !(rows ? (num2 >= 1048576) : (num2 >= 16384)))
            {
                CellAddress key2;
                if (!rows)
                {
                    key = cellAddress with
                    {
                        Col = num2
                    };
                    key2 = key;
                }
                else
                {
                    key = cellAddress with
                    {
                        Row = num2
                    };
                    key2 = key;
                }

                dictionary[key2] = value2;
            }
        }

        _cells.Clear();
        foreach (KeyValuePair<CellAddress, Cell> item in dictionary)
        {
            _cells[item.Key] = item.Value;
        }

        SortedDictionary<int, int> sortedDictionary = (rows ? _rowHeights : _colWidths);
        List<KeyValuePair<int, int>> list = sortedDictionary.ToList();
        sortedDictionary.Clear();
        foreach (var (num5, value3) in list)
        {
            if (delta >= 0 || num5 < at || num5 >= at - delta)
            {
                sortedDictionary[(num5 >= at) ? (num5 + delta) : num5] = value3;
            }
        }

        Workbook.AdjustReferences(this, rows, at, delta);
        ShiftFeatures(rows, at, delta);
        Workbook.MarkFull();
        Workbook.OnChanged();
    }

    public void Sort(CellRange range, int keyColumn, bool ascending = true, bool hasHeader = false)
    {
        int num = range.Top + (hasHeader ? 1 : 0);
        if (num > range.Bottom)
        {
            return;
        }

        List<(int, Dictionary<int, Cell>)> list = new List<(int, Dictionary<int, Cell>)>();
        for (int i = num; i <= range.Bottom; i++)
        {
            Dictionary<int, Cell> dictionary = new Dictionary<int, Cell>();
            for (int j = range.Left; j <= range.Right; j++)
            {
                if (_cells.Remove(new CellAddress(i, j), out Cell value))
                {
                    dictionary[j] = value;
                }
            }

            list.Add((i, dictionary));
        }

        List<(int, Dictionary<int, Cell>)> list2 = list
            .OrderBy(
                ((int Row, Dictionary<int, Cell> Cells) x) => ((int, Dictionary<int, Cell>))x,
                Comparer<(int, Dictionary<int, Cell>)>.Create(Compare))
            .ToList();
        for (int num2 = 0; num2 < list2.Count; num2++)
        {
            int num3 = num + num2;
            int num4 = num3 - list2[num2].Item1;
            foreach (var (col, cell2) in list2[num2].Item2)
            {
                if (cell2.Formula != null && num4 != 0)
                {
                    cell2._formula = FormulaParser.Offset(cell2.Formula, num4, 0);
                    cell2.Tree = Parse(cell2._formula);
                }

                _cells[new CellAddress(num3, col)] = cell2;
            }
        }

        Workbook.MarkFull();
        Workbook.OnChanged();
        int Compare((int Row, Dictionary<int, Cell> Cells) x, (int Row, Dictionary<int, Cell> Cells) y)
        {
            object obj = x.Cells.GetValueOrDefault(keyColumn)?.Value;
            object obj2 = y.Cells.GetValueOrDefault(keyColumn)?.Value;
            int num6 = Rank(obj);
            int num7 = Rank(obj2);
            if (num6 == 4 || num7 == 4)
            {
                return num6.CompareTo(num7);
            }

            int num8;
            if (num6 != num7)
            {
                num8 = num6.CompareTo(num7);
            }
            else
            {
                if (1 == 0)
                {
                }

                int num10;
                if (obj is double num9)
                {
                    num10 = num9.CompareTo((double)obj2);
                }
                else
                {
                    num10 = ((obj is string strA)
                        ? string.Compare(strA, (string)obj2, StringComparison.CurrentCultureIgnoreCase)
                        : ((obj is bool flag) ? flag.CompareTo((bool)obj2) : 0));
                }

                if (1 == 0)
                {
                }

                num8 = num10;
            }

            int num11 = num8;
            return ascending ? num11 : (-num11);
        }

        static int Rank(object? v)
        {
            if (1 == 0)
            {
            }

            int result = ((!(v is double)) ? ((v is string) ? 1 : ((v is bool) ? 2 : ((!(v is CellError)) ? 4 : 3))) : 0);
            if (1 == 0)
            {
            }

            return result;
        }
    }

    internal static Node Parse(string f)
    {
        try
        {
            return FormulaParser.Parse(f);
        }
        catch (FormatException)
        {
            return new ErrNode(CellError.Name);
        }
    }

    internal Dictionary<CellAddress, Cell> Snapshot(CellRange r)
    {
        return _cells
            .Where((KeyValuePair<CellAddress, Cell> kv) => r.Contains(kv.Key))
            .ToDictionary((KeyValuePair<CellAddress, Cell> kv) => kv.Key, (KeyValuePair<CellAddress, Cell> kv) => kv.Value.Clone());
    }

    internal void Restore(CellRange r, Dictionary<CellAddress, Cell> snap)
    {
        foreach (CellAddress item in _cells.Keys.Where(((CellRange)r).Contains).ToList())
        {
            _cells.Remove(item);
        }

        foreach (var (key, cell2) in snap)
        {
            _cells[key] = cell2.Clone();
        }

        Workbook.MarkFull();
        Workbook.OnChanged();
    }

    internal SheetState SaveState()
    {
        return new SheetState(
            _cells.ToDictionary((KeyValuePair<CellAddress, Cell> kv) => kv.Key, (KeyValuePair<CellAddress, Cell> kv) => kv.Value.Clone()),
            _colWidths.ToList(),
            _rowHeights.ToList(),
            _frozenRows,
            _frozenCols,
            SaveFeatures());
    }

    internal void LoadState(SheetState s)
    {
        _cells.Clear();
        foreach (var (key, cell2) in s.Cells)
        {
            _cells[key] = cell2.Clone();
        }

        _colWidths.Clear();
        int value;
        int key2;
        foreach (KeyValuePair<int, int> col in s.Cols)
        {
            col.Deconstruct(out value, out key2);
            int key3 = value;
            int value2 = key2;
            _colWidths[key3] = value2;
        }

        _rowHeights.Clear();
        foreach (KeyValuePair<int, int> row in s.Rows)
        {
            row.Deconstruct(out key2, out value);
            int key4 = key2;
            int value3 = value;
            _rowHeights[key4] = value3;
        }

        _frozenRows = s.FrozenRows;
        _frozenCols = s.FrozenCols;
        LoadFeatures(s.Features);
        Workbook.MarkFull();
    }

    public override string ToString()
    {
        return _name;
    }
}
