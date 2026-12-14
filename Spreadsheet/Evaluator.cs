using System.CodeDom.Compiler;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;

namespace XUI.Spreadsheet;

internal sealed partial class Evaluator(Workbook book, Worksheet sheet)
{
    private int _nameDepth;

    private static readonly Dictionary<string, Func<List<object?>, object?>> s_funcs = Build();

    public static IReadOnlyCollection<string> FunctionNames => (from n in s_funcs.Keys.Concat(new string[] {
        "IF",
        "IFERROR",
        "IFNA",
        "IFS",
        "CHOOSE",
        "ROW",
        "COLUMN",
        "ISBLANK" })
                                                                orderby n
                                                                select n).ToList();

    private Worksheet SheetOf(string? name)
    {
        return (name == null) ? sheet : (book.FindSheet(name) ?? throw new RefException());
    }

    public object? Eval(Node n)
    {
        try
        {
            return EvalCore(n);
        }
        catch (RefException)
        {
            return CellError.Ref;
        }
    }

    private object? EvalCore(Node n)
    {
        if (!(n is NumNode numNode))
        {
            if (!(n is StrNode strNode))
            {
                if (!(n is BoolNode boolNode))
                {
                    if (!(n is ErrNode errNode))
                    {
                        if (!(n is ParenNode parenNode))
                        {
                            if (!(n is RefNode refNode))
                            {
                                if (!(n is RangeNode rangeNode))
                                {
                                    if (!(n is UnaryNode unaryNode))
                                    {
                                        if (!(n is PercentNode percentNode))
                                        {
                                            if (!(n is BinaryNode binaryNode))
                                            {
                                                if (!(n is FuncNode f))
                                                {
                                                    if (n is NameNode nameNode)
                                                    {
                                                        DefinedName definedName = book.FindName(nameNode.Name);
                                                        if ((object)definedName == null || ++_nameDepth > 16)
                                                        {
                                                            return CellError.Name;
                                                        }

                                                        try
                                                        {
                                                            return EvalCore(FormulaParser.Parse(definedName.RefersTo));
                                                        }
                                                        catch (FormatException)
                                                        {
                                                            return CellError.Name;
                                                        }
                                                        finally
                                                        {
                                                            _nameDepth--;
                                                        }
                                                    }

                                                    return CellError.Value;
                                                }

                                                return Call(f);
                                            }

                                            return Binary(
                                                binaryNode.Op,
                                                Scalar(EvalCore(binaryNode.Left)),
                                                Scalar(EvalCore(binaryNode.Right)));
                                        }

                                        object obj = Num(Scalar(EvalCore(percentNode.Operand)));
                                        return (obj is double num) ? ((object)(num / 100.0)) : obj;
                                    }

                                    object obj2 = Scalar(EvalCore(unaryNode.Operand));
                                    if (obj2 is CellError)
                                    {
                                        return obj2;
                                    }

                                    object obj3 = Num(obj2);
                                    return (obj3 is double num2) ? ((object)((unaryNode.Op == '-') ? (0.0 - num2) : num2)) : obj3;
                                }

                                return new RangeValue(
                                    book,
                                    SheetOf(rangeNode.From.Sheet),
                                    new CellRange(
                                        new CellAddress(rangeNode.From.Row, rangeNode.From.Col),
                                        new CellAddress(rangeNode.To.Row, rangeNode.To.Col)));
                            }

                            return book.ValueOf(SheetOf(refNode.Sheet), refNode.Row, refNode.Col);
                        }

                        return EvalCore(parenNode.Inner);
                    }

                    return errNode.Error;
                }

                return boolNode.Value;
            }

            return (strNode.Value == "\0missing") ? null : strNode.Value;
        }

        return numNode.Value;
    }

    internal static object? Scalar(object? v)
    {
        object? result;
        if (v is RangeValue rangeValue)
        {
            result = ((rangeValue.Rows == 1 && rangeValue.Cols == 1) ? rangeValue.First() : rangeValue.First());
        }
        else
        {
            result = v;
        }

        return result;
    }

    internal static object Num(object? v)
    {
        if (1 == 0)
        {
        }

        object result;
        if (v != null)
        {
            if (!(v is double num))
            {
                if (v is bool)
                {
                    result = (((bool)v) ? 1.0 : 0.0);
                }
                else if (!(v is CellError cellError))
                {
                    if (!(v is string text))
                    {
                        goto IL_0140;
                    }

                    string text2 = text;
                    if (text2.Length == 0)
                    {
                        result = 0.0;
                    }
                    else
                    {
                        string s = text;
                        if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out var result2))
                        {
                            result = result2;
                        }
                        else
                        {
                            string s2 = text;
                            if (double.TryParse(s2, NumberStyles.Any, CultureInfo.InvariantCulture, out var result3))
                            {
                                result = result3;
                            }
                            else
                            {
                                string s3 = text;
                                if (!DateTime.TryParse(s3, CultureInfo.CurrentCulture, DateTimeStyles.None, out var result4))
                                {
                                    goto IL_0140;
                                }

                                result = result4.ToOADate();
                            }
                        }
                    }
                }
                else
                {
                    CellError cellError2 = cellError;
                    result = cellError2;
                }
            }
            else
            {
                double num2 = num;
                result = num2;
            }
        }
        else
        {
            result = 0.0;
        }

        goto IL_0149;
    IL_0140:
        result = CellError.Value;
        goto IL_0149;
    IL_0149:
        if (1 == 0)
        {
        }

        return result;
    }

    internal static string Text(object? v)
    {
        if (1 == 0)
        {
        }

        string result;
        if (v == null)
        {
            result = "";
        }
        else if (v is double d)
        {
            result = NumberFormatter.General(d);
        }
        else if (v is bool)
        {
            result = (((bool)v) ? "TRUE" : "FALSE");
        }
        else
        {
            result = ((!(v is CellError cellError)) ? (v.ToString() ?? "") : cellError.Code);
        }

        if (1 == 0)
        {
        }

        return result;
    }

    internal static object Bool(object? v)
    {
        if (1 == 0)
        {
        }

        object result;
        if (v != null)
        {
            if (!(v is bool flag))
            {
                if (!(v is double num))
                {
                    if (!(v is CellError cellError))
                    {
                        if (!(v is string text))
                        {
                            goto IL_00b8;
                        }

                        if (text.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
                        {
                            result = true;
                        }
                        else
                        {
                            string text2 = text;
                            if (!text2.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
                            {
                                goto IL_00b8;
                            }

                            result = false;
                        }
                    }
                    else
                    {
                        result = cellError;
                    }
                }
                else
                {
                    result = num != 0.0;
                }
            }
            else
            {
                result = flag;
            }
        }
        else
        {
            result = false;
        }

        goto IL_00c1;
    IL_00c1:
        if (1 == 0)
        {
        }

        return result;
    IL_00b8:
        result = CellError.Value;
        goto IL_00c1;
    }

    private static object? Binary(string op, object? a, object? b)
    {
        if (a is CellError result)
        {
            return result;
        }

        if (b is CellError result2)
        {
            return result2;
        }

        bool flag;
        switch (op)
        {
            case "&":
                return Text(a) + Text(b);
            case "=":
            case "<>":
            case "<":
            case ">":
            case "<=":
            case ">=":
                flag = true;
                break;
            default:
                flag = false;
                break;
        }

        if (flag)
        {
            int num = Compare(a, b);
            if (1 == 0)
            {
            }

            flag = op switch
            {
                "=" => num == 0,
                "<>" => num != 0,
                "<" => num < 0,
                ">" => num > 0,
                "<=" => num <= 0,
                _ => num >= 0,
            };
            if (1 == 0)
            {
            }

            return flag;
        }

        object obj = Num(a);
        object obj2 = Num(b);
        if (obj is CellError)
        {
            return obj;
        }

        if (obj2 is CellError)
        {
            return obj2;
        }

        double num2 = (double)obj;
        double num3 = (double)obj2;
        if (1 == 0)
        {
        }

        object result3;
        switch (op)
        {
            case "+":
                result3 = num2 + num3;
                break;
            case "-":
                result3 = num2 - num3;
                break;
            case "*":
                result3 = num2 * num3;
                break;
            case "/":
                result3 = ((num3 == 0.0) ? CellError.Div0 : ((object)(num2 / num3)));
                break;
            case "^":
                {
                    object obj3;
                    if (num2 != 0.0 || !(num3 < 0.0))
                    {
                        double num4 = Math.Pow(num2, num3);
                        obj3 = (double.IsNaN(num4) ? CellError.Num : ((object)num4));
                    }
                    else
                    {
                        obj3 = CellError.Div0;
                    }

                    result3 = obj3;
                    break;
                }

            default:
                result3 = CellError.Value;
                break;
        }

        if (1 == 0)
        {
        }

        return result3;
    }

    internal static int Compare(object? a, object? b)
    {
        if (a == null)
        {
            if (1 == 0)
            {
            }

            object obj;
            if (b is string)
            {
                obj = "";
            }
            else
            {
                obj = ((!(b is bool)) ? ((object)0.0) : ((object)false));
            }

            if (1 == 0)
            {
            }

            a = obj;
        }

        if (b == null)
        {
            if (1 == 0)
            {
            }

            object obj;
            if (a is string)
            {
                obj = "";
            }
            else
            {
                obj = ((!(a is bool)) ? ((object)0.0) : ((object)false));
            }

            if (1 == 0)
            {
            }

            b = obj;
        }

        int num = Rank(a);
        int num2 = Rank(b);
        if (num != num2)
        {
            return num.CompareTo(num2);
        }

        if (1 == 0)
        {
        }

        int result;
        if (a is double num3)
        {
            result = num3.CompareTo((double)b);
        }
        else
        {
            result = ((a is string strA)
                ? string.Compare(strA, (string)b, StringComparison.CurrentCultureIgnoreCase)
                : ((a is bool flag) ? flag.CompareTo((bool)b) : 0));
        }

        if (1 == 0)
        {
        }

        return result;
        static int Rank(object v)
        {
            if (1 == 0)
            {
            }

            int result2 = ((!(v is double)) ? ((v is string) ? 1 : ((!(v is bool)) ? 3 : 2)) : 0);
            if (1 == 0)
            {
            }

            return result2;
        }
    }

    private object? Call(FuncNode f)
    {
        string text = (f.Name.StartsWith("_XLFN.", StringComparison.Ordinal) ? f.Name.Substring(6) : f.Name);
        switch (text)
        {
            case "IF":
                {
                    if (f.Args.Count < 2)
                    {
                        return CellError.Value;
                    }

                    object obj = Bool(Scalar(EvalCore(f.Args[0])));
                    if (obj is CellError)
                    {
                        return obj;
                    }

                    object? result;
                    if ((bool)obj)
                    {
                        result = EvalArg(f, 1);
                    }
                    else
                    {
                        result = ((f.Args.Count > 2) ? EvalArg(f, 2) : ((object)false));
                    }

                    return result;
                }

            case "IFERROR":
                {
                    object obj3 = Scalar(EvalCore(f.Args[0]));
                    object? result3;
                    if (!(obj3 is CellError))
                    {
                        result3 = obj3;
                    }
                    else
                    {
                        result3 = ((f.Args.Count > 1) ? EvalArg(f, 1) : null);
                    }

                    return result3;
                }

            case "IFNA":
                {
                    object obj2 = Scalar(EvalCore(f.Args[0]));
                    object? result2;
                    if (obj2 != CellError.NA)
                    {
                        result2 = obj2;
                    }
                    else
                    {
                        result2 = ((f.Args.Count > 1) ? EvalArg(f, 1) : null);
                    }

                    return result2;
                }

            case "IFS":
                {
                    for (int i = 0; i + 1 < f.Args.Count; i += 2)
                    {
                        object obj5 = Bool(Scalar(EvalCore(f.Args[i])));
                        if (obj5 is CellError)
                        {
                            return obj5;
                        }

                        if ((bool)obj5)
                        {
                            return EvalArg(f, i + 1);
                        }
                    }

                    return CellError.NA;
                }

            case "CHOOSE":
                {
                    object obj4 = Num(Scalar(EvalCore(f.Args[0])));
                    if (obj4 is CellError)
                    {
                        return obj4;
                    }

                    int num = (int)(double)obj4;
                    return (num >= 1 && num < f.Args.Count) ? EvalArg(f, num) : CellError.Value;
                }

            case "ROW":
                {
                    object? result5;
                    if (f.Args.Count != 0)
                    {
                        if (f.Args[0] is RefNode refNode2)
                        {
                            result5 = (double)refNode2.Row + 1.0;
                        }
                        else
                        {
                            result5 = ((f.Args[0] is RangeNode rangeNode2)
                                ? ((object)((double)rangeNode2.From.Row + 1.0))
                                : CellError.Value);
                        }
                    }
                    else
                    {
                        result5 = CellError.Value;
                    }

                    return result5;
                }

            case "COLUMN":
                {
                    object? result4;
                    if (f.Args.Count != 0)
                    {
                        if (f.Args[0] is RefNode refNode)
                        {
                            result4 = (double)refNode.Col + 1.0;
                        }
                        else
                        {
                            result4 = ((f.Args[0] is RangeNode rangeNode) ? ((object)((double)rangeNode.From.Col + 1.0)) : CellError.Value);
                        }
                    }
                    else
                    {
                        result4 = CellError.Value;
                    }

                    return result4;
                }

            case "ISBLANK":
                return f.Args.Count == 1 && Scalar(EvalCore(f.Args[0])) == null;
            default:
                {
                    List<object> arg = f.Args.Select(EvalCore).ToList();
                    if (s_funcs.TryGetValue(text, out Func<List<object>, object> value))
                    {
                        try
                        {
                            return value(arg);
                        }
                        catch (ArgumentOutOfRangeException)
                        {
                            return CellError.Value;
                        }
                        catch (InvalidCastException)
                        {
                            return CellError.Value;
                        }
                        catch (IndexOutOfRangeException)
                        {
                            return CellError.Value;
                        }
                    }

                    return CellError.Name;
                }
        }
    }

    private object? EvalArg(FuncNode f, int i)
    {
        return Scalar(EvalCore(f.Args[i]));
    }

    private static IEnumerable<object> Numbers(IEnumerable<object?> args)
    {
        foreach (object a in args)
        {
            if (a is RangeValue r)
            {
                foreach (object v in r.Values())
                {
                    if (v is double || v is CellError)
                    {
                        yield return v;
                    }
                }
            }
            else if (a != null)
            {
                yield return Num(a);
            }
        }
    }

    private static object Agg(List<object?> args, Func<List<double>, object> f)
    {
        List<double> list = new List<double>();
        foreach (object item in Numbers(args))
        {
            if (item is CellError result)
            {
                return result;
            }

            list.Add((double)item);
        }

        return f(list);
    }

    private static object? D(object? v)
    {
        return Num(Scalar(v));
    }

    private static double Dd(object? v)
    {
        object obj = D(v);
        if (obj is double)
        {
            return (double)obj;
        }

        throw new InvalidCastException();
    }

    private static string S(object? v)
    {
        return Text(Scalar(v));
    }

    private static object? FirstError(params object?[] vs)
    {
        return vs.Select(Scalar).FirstOrDefault((object v) => v is CellError);
    }

    private static Dictionary<string, Func<List<object?>, object?>> Build()
    {
        Dictionary<string, Func<List<object>, object>> dictionary = new Dictionary<string, Func<List<object>, object>>(StringComparer.OrdinalIgnoreCase);
        dictionary["SUM"] = (List<object?> a) => Agg(a, (List<double> l) => l.Sum());
        dictionary["AVERAGE"] = (List<object?> a) => Agg(a, (List<double> l) => (l.Count == 0) ? CellError.Div0 : ((object)l.Average()));
        dictionary["MIN"] = (List<object?> a) => Agg(a, (List<double> l) => (l.Count == 0) ? 0.0 : l.Min());
        dictionary["MAX"] = (List<object?> a) => Agg(a, (List<double> l) => (l.Count == 0) ? 0.0 : l.Max());
        dictionary["PRODUCT"] = (List<object?> a) => Agg(
            a,
            (List<double> l) => (l.Count == 0) ? 0.0 : l.Aggregate(1.0, (double x, double y) => x * y));
        dictionary["MEDIAN"] = (List<object?> a) => Agg(a, (List<double> l) =>
        {
            if (l.Count == 0)
            {
                return CellError.Num;
            }

            l.Sort();
            return (l.Count % 2 == 1) ? l[l.Count / 2] : ((l[l.Count / 2 - 1] + l[l.Count / 2]) / 2.0);
        });
        Func<List<object>, object> value = (dictionary["STDEV.S"] = (List<object?> a) => Agg(
            a,
            (List<double> l) => (l.Count < 2)
                ? CellError.Div0
                : ((object)Math.Sqrt(l.Sum((double x) => Math.Pow(x - l.Average(), 2.0)) / (double)(l.Count - 1)))));
        dictionary["STDEV"] = value;
        value = (dictionary["STDEVP"] = (List<object?> a) => Agg(
            a,
            (List<double> l) => (l.Count < 1)
                ? CellError.Div0
                : ((object)Math.Sqrt(l.Sum((double x) => Math.Pow(x - l.Average(), 2.0)) / (double)l.Count))));
        dictionary["STDEV.P"] = value;
        value = (dictionary["VAR.S"] = (List<object?> a) => Agg(
            a,
            (List<double> l) => (l.Count < 2)
                ? CellError.Div0
                : ((object)(l.Sum((double x) => Math.Pow(x - l.Average(), 2.0)) / (double)(l.Count - 1)))));
        dictionary["VAR"] = value;
        dictionary["LARGE"] = (List<object?> a) =>
        {
            int k = (int)Dd(a[1]);
            int num = 1;
            List<object> list = new List<object>(num);
            CollectionsMarshal.SetCount(list, num);
            CollectionsMarshal.AsSpan(list)[0] = a[0];
            return Agg(
                list,
                (List<double> l) => (k < 1 || k > l.Count)
                    ? CellError.Num
                    : ((object)l.OrderByDescending((double x) => x).ElementAt(k - 1)));
        };
        dictionary["SMALL"] = (List<object?> a) =>
        {
            int k = (int)Dd(a[1]);
            int num = 1;
            List<object> list = new List<object>(num);
            CollectionsMarshal.SetCount(list, num);
            CollectionsMarshal.AsSpan(list)[0] = a[0];
            return Agg(
                list,
                (List<double> l) => (k < 1 || k > l.Count) ? CellError.Num : ((object)l.OrderBy((double x) => x).ElementAt(k - 1)));
        };
        dictionary["COUNT"] = (List<object?> a) => (double)a.Sum((object x) => (x is RangeValue rangeValue)
            ? rangeValue.Values().Count((object v) => v is double)
            : ((Num(x) is double) ? 1 : 0));
        dictionary["COUNTA"] = (List<object?> a) => (double)a.Sum((object x) => (x is RangeValue rangeValue)
            ? rangeValue.Values().Count((object v) => !(v is string text) || text.Length != 0)
            : ((x != null) ? 1 : 0));
        dictionary["COUNTBLANK"] = (List<object?> a) => (a[0] is RangeValue rangeValue)
            ? ((object)(double)rangeValue
                .All()
                .Count(((int R, int C, object V) x) => x.V == null || (x.V is string text && text.Length == 0)))
            : CellError.Value;
        dictionary["ABS"] = (List<object?> a) => (D(a[0]) is double value2) ? ((object)Math.Abs(value2)) : D(a[0]);
        dictionary["SIGN"] = (List<object?> a) => (D(a[0]) is double value2) ? ((object)(double)Math.Sign(value2)) : D(a[0]);
        dictionary["INT"] = (List<object?> a) => (D(a[0]) is double d) ? ((object)Math.Floor(d)) : D(a[0]);
        dictionary["ROUND"] = (List<object?> a) => FirstError(a[0], a[1]) ?? ((object)Round(
            Dd(a[0]),
            (int)Dd(a[1]),
            MidpointRounding.AwayFromZero));
        dictionary["ROUNDUP"] = (List<object?> a) => FirstError(a[0], a[1]) ?? ((object)RoundDir(Dd(a[0]), (int)Dd(a[1]), up: true));
        dictionary["ROUNDDOWN"] = (List<object?> a) => FirstError(a[0], a[1]) ?? ((object)RoundDir(Dd(a[0]), (int)Dd(a[1]), up: false));
        dictionary["TRUNC"] = (List<object?> a) => FirstError(a[0]) ?? ((object)RoundDir(
            Dd(a[0]),
            (a.Count > 1) ? ((int)Dd(a[1])) : 0,
            up: false));
        dictionary["MOD"] = (List<object?> a) => FirstError(a[0], a[1]) ?? ((Dd(a[1]) == 0.0)
            ? CellError.Div0
            : ((object)(Dd(a[0]) - Dd(a[1]) * Math.Floor(Dd(a[0]) / Dd(a[1])))));
        dictionary["POWER"] = (List<object?> a) => FirstError(a[0], a[1]) ?? ((object)Math.Pow(Dd(a[0]), Dd(a[1])));
        dictionary["SQRT"] = (List<object?> a) =>
        {
            object? result = ((!(D(a[0]) is double num)) ? D(a[0]) : ((num < 0.0) ? CellError.Num : ((object)Math.Sqrt(num))));
            return result;
        };
        dictionary["EXP"] = (List<object?> a) => (D(a[0]) is double d) ? ((object)Math.Exp(d)) : D(a[0]);
        dictionary["LN"] = (List<object?> a) =>
        {
            object? result = ((!(D(a[0]) is double num)) ? D(a[0]) : ((num <= 0.0) ? CellError.Num : ((object)Math.Log(num))));
            return result;
        };
        dictionary["LOG10"] = (List<object?> a) =>
        {
            object? result = ((!(D(a[0]) is double num)) ? D(a[0]) : ((num <= 0.0) ? CellError.Num : ((object)Math.Log10(num))));
            return result;
        };
        dictionary["LOG"] = (List<object?> a) =>
        {
            object? result = ((!(D(a[0]) is double num))
                ? D(a[0])
                : ((num <= 0.0) ? CellError.Num : ((object)Math.Log(num, (a.Count > 1) ? Dd(a[1]) : 10.0))));
            return result;
        };
        dictionary["PI"] = (List<object?> _) => Math.PI;
        dictionary["CEILING"] = (List<object?> a) => FirstError(a[0]) ?? Step(Dd(a[0]), (a.Count > 1) ? Dd(a[1]) : 1.0, Math.Ceiling);
        dictionary["FLOOR"] = (List<object?> a) => FirstError(a[0]) ?? Step(Dd(a[0]), (a.Count > 1) ? Dd(a[1]) : 1.0, Math.Floor);
        dictionary["SUMPRODUCT"] = (List<object?> a) =>
        {
            List<RangeValue> ranges = a.OfType<RangeValue>().ToList();
            if (ranges.Count != a.Count || ranges.Any((RangeValue r) => r.Rows != ranges[0].Rows || r.Cols != ranges[0].Cols))
            {
                return CellError.Value;
            }

            double num = 0.0;
            for (int num2 = 0; num2 < ranges[0].Rows; num2++)
            {
                for (int num3 = 0; num3 < ranges[0].Cols; num3++)
                {
                    double num4 = 1.0;
                    foreach (RangeValue item in ranges)
                    {
                        num4 *= ((item.Get(num2, num3) is double num5) ? num5 : 0.0);
                    }

                    num += num4;
                }
            }

            return num;
        };
        dictionary["SUMIF"] = (List<object?> a) =>
        {
            object crit = Scalar(a[1]);
            return (a[0] is RangeValue rangeValue)
                ? CondAgg(rangeValue, crit, (a.Count > 2) ? ((a[2] as RangeValue) ?? rangeValue) : rangeValue, (List<double> l) => l.Sum())
                : CellError.Value;
        };
        dictionary["COUNTIF"] = (List<object?> a) => (a[0] is RangeValue rangeValue)
            ? ((object)(double)rangeValue.All().Count(((int R, int C, object V) x) => Matches(x.V, Scalar(a[1]))))
            : CellError.Value;
        dictionary["AVERAGEIF"] = (List<object?> a) =>
        {
            object crit = Scalar(a[1]);
            return (a[0] is RangeValue rangeValue)
                ? CondAgg(
                    rangeValue,
                    crit,
                    (a.Count > 2) ? ((a[2] as RangeValue) ?? rangeValue) : rangeValue,
                    (List<double> l) => (l.Count == 0) ? CellError.Div0 : ((object)l.Average()))
                : CellError.Value;
        };
        dictionary["SUMIFS"] = (List<object?> a) => MultiCond(a, 1, a[0] as RangeValue, (List<double> l) => l.Sum());
        dictionary["AVERAGEIFS"] = (List<object?> a) => MultiCond(
            a,
            1,
            a[0] as RangeValue,
            (List<double> l) => (l.Count == 0) ? CellError.Div0 : ((object)l.Average()));
        dictionary["COUNTIFS"] = (List<object?> a) => MultiCond(a, 0, null, (List<double> l) => (double)l.Count);
        dictionary["AND"] = (List<object?> a) => Logic(a, (List<bool> l) => l.All((bool x) => x));
        dictionary["OR"] = (List<object?> a) => Logic(a, (List<bool> l) => l.Any((bool x) => x));
        dictionary["XOR"] = (List<object?> a) => Logic(a, (List<bool> l) => Enumerable.Count(l, (bool x) => x) % 2 == 1);
        dictionary["NOT"] = (List<object?> a) => (Bool(Scalar(a[0])) is bool flag) ? ((object)(!flag)) : CellError.Value;
        dictionary["TRUE"] = (List<object?> _) => true;
        dictionary["FALSE"] = (List<object?> _) => false;
        dictionary["NA"] = (List<object?> _) => CellError.NA;
        dictionary["ISNUMBER"] = (List<object?> a) => Scalar(a[0]) is double;
        dictionary["ISTEXT"] = (List<object?> a) => Scalar(a[0]) is string;
        dictionary["ISLOGICAL"] = (List<object?> a) => Scalar(a[0]) is bool;
        dictionary["ISERROR"] = (List<object?> a) => Scalar(a[0]) is CellError;
        dictionary["ISERR"] = (List<object?> a) => Scalar(a[0]) is CellError cellError && cellError != CellError.NA;
        dictionary["ISNA"] = (List<object?> a) => Scalar(a[0]) == CellError.NA;
        dictionary["ISEVEN"] = (List<object?> a) => (D(a[0]) is double value2)
            ? ((object)(Math.Floor(Math.Abs(value2)) % 2.0 == 0.0))
            : D(a[0]);
        dictionary["ISODD"] = (List<object?> a) => (D(a[0]) is double value2)
            ? ((object)(Math.Floor(Math.Abs(value2)) % 2.0 == 1.0))
            : D(a[0]);
        dictionary["LEN"] = (List<object?> a) => FirstError(a[0]) ?? ((object)(double)S(a[0]).Length);
        dictionary["LEFT"] = (List<object?> a) => FirstError(a[0]) ?? Left(S(a[0]), (a.Count <= 1) ? 1 : ((int)Dd(a[1])));
        dictionary["RIGHT"] = (List<object?> a) =>
        {
            string text = S(a[0]);
            int num = Math.Min(text.Length, (a.Count <= 1) ? 1 : ((int)Dd(a[1])));
            object obj = FirstError(a[0]);
            if (obj == null)
            {
                if (num >= 0)
                {
                    int num2 = num;
                    obj = text.Substring(text.Length - num2);
                }
                else
                {
                    obj = CellError.Value;
                }
            }

            return obj;
        };
        dictionary["MID"] = (List<object?> a) =>
        {
            string text = S(a[0]);
            int num = (int)Dd(a[1]) - 1;
            int num2 = (int)Dd(a[2]);
            return FirstError(a[0]) ?? ((num < 0 || num2 < 0)
                ? ((object)CellError.Value)
                : ((object)((num >= text.Length) ? "" : text.Substring(num, Math.Min(num2, text.Length - num)))));
        };
        dictionary["UPPER"] = (List<object?> a) => FirstError(a[0]) ?? S(a[0]).ToUpper(CultureInfo.CurrentCulture);
        dictionary["LOWER"] = (List<object?> a) => FirstError(a[0]) ?? S(a[0]).ToLower(CultureInfo.CurrentCulture);
        dictionary["PROPER"] = (List<object?> a) => FirstError(a[0]) ?? CultureInfo.CurrentCulture.TextInfo.ToTitleCase(S(a[0]).ToLower(CultureInfo.CurrentCulture));
        dictionary["TRIM"] = (List<object?> a) => FirstError(a[0]) ?? SpaceRuns().Replace(S(a[0]).Trim(), " ");
        value = (dictionary["CONCATENATE"] = (List<object?> a) => string.Concat(a.SelectMany((object x) =>
        {
            IEnumerable<string> result;
            if (!(x is RangeValue rangeValue))
            {
                IEnumerable<string> enumerable = new string[] { Text(x) };
                result = enumerable;
            }
            else
            {
                result = rangeValue.Values().Select(Text);
            }

            return result;
        })));
        dictionary["CONCAT"] = value;
        dictionary["TEXTJOIN"] = (List<object?> a) =>
        {
            string separator = S(a[0]);
            object obj = Bool(Scalar(a[1]));
            bool skip = obj is bool && (bool)obj;
            IEnumerable<string> values = from p in a.Skip(2).SelectMany((object x) =>
                {
                    IEnumerable<string> result;
                    if (!(x is RangeValue rangeValue))
                    {
                        IEnumerable<string> enumerable = new string[] { Text(x) };
                        result = enumerable;
                    }
                    else
                    {
                        result = from v in rangeValue.All()
                                 select Text(v.V);
                    }

                    return result;
                })
                                         where !skip || p.Length > 0
                                         select p;
            return string.Join(separator, values);
        };
        dictionary["REPT"] = (List<object?> a) => FirstError(a[0]) ?? string.Concat(Enumerable.Repeat(S(a[0]), Math.Max(0, (int)Dd(a[1]))));
        dictionary["SUBSTITUTE"] = (List<object?> a) =>
        {
            string text = S(a[0]);
            string text2 = S(a[1]);
            string text3 = S(a[2]);
            if (text2.Length == 0)
            {
                return text;
            }

            if (a.Count < 4)
            {
                return text.Replace(text2, text3);
            }

            int num = (int)Dd(a[3]);
            int num2 = -1;
            for (int i = 0; i < num; i++)
            {
                num2 = text.IndexOf(text2, num2 + 1, StringComparison.Ordinal);
                if (num2 < 0)
                {
                    return text;
                }
            }

            return text.Substring(0, num2) + text3 + text.Substring(num2 + text2.Length);
        };
        dictionary["FIND"] = (List<object?> a) =>
        {
            int num = S(a[1]).IndexOf(S(a[0]), Math.Max(0, ((a.Count <= 2) ? 1 : ((int)Dd(a[2]))) - 1), StringComparison.Ordinal);
            return (num < 0) ? CellError.Value : ((object)((double)num + 1.0));
        };
        dictionary["SEARCH"] = (List<object?> a) =>
        {
            int num = S(a[1]).IndexOf(
                S(a[0]),
                Math.Max(0, ((a.Count <= 2) ? 1 : ((int)Dd(a[2]))) - 1),
                StringComparison.CurrentCultureIgnoreCase);
            return (num < 0) ? CellError.Value : ((object)((double)num + 1.0));
        };
        dictionary["EXACT"] = (List<object?> a) => S(a[0]) == S(a[1]);
        dictionary["VALUE"] = (List<object?> a) => Num(Scalar(a[0]));
        dictionary["TEXT"] = (List<object?> a) =>
        {
            object? obj = FirstError(a[0]);
            if (obj == null)
            {
                object obj2 = Scalar(a[0]);
                obj = ((obj2 is double || obj2 is bool || obj2 == null) ? NumberFormatter.Format(D(a[0]), S(a[1])) : S(a[0]));
            }

            return obj;
        };
        dictionary["CHAR"] = (List<object?> a) => (D(a[0]) is double num) ? ((char)(int)num).ToString() : D(a[0]);
        dictionary["CODE"] = (List<object?> a) =>
        {
            string text = S(a[0]);
            return (text != null && text.Length > 0) ? ((object)(double)(int)text[0]) : CellError.Value;
        };
        dictionary["TODAY"] = (List<object?> _) => DateTime.Today.ToOADate();
        dictionary["NOW"] = (List<object?> _) => DateTime.Now.ToOADate();
        dictionary["DATE"] = (List<object?> a) => FirstError(a[0], a[1], a[2]) ?? DateSerial((int)Dd(a[0]), (int)Dd(a[1]), (int)Dd(a[2]));
        dictionary["TIME"] = (List<object?> a) => FirstError(
            a[0],
            a[1],
            a[2]) ?? ((object)((Dd(a[0]) * 3600.0 + Dd(a[1]) * 60.0 + Dd(a[2])) / 86400.0 % 1.0));
        dictionary["YEAR"] = (List<object?> a) => DatePart(a[0], (DateTime d) => d.Year);
        dictionary["MONTH"] = (List<object?> a) => DatePart(a[0], (DateTime d) => d.Month);
        dictionary["DAY"] = (List<object?> a) => DatePart(a[0], (DateTime d) => d.Day);
        dictionary["HOUR"] = (List<object?> a) => DatePart(a[0], (DateTime d) => d.Hour);
        dictionary["MINUTE"] = (List<object?> a) => DatePart(a[0], (DateTime d) => d.Minute);
        dictionary["SECOND"] = (List<object?> a) => DatePart(a[0], (DateTime d) => d.Second);
        dictionary["WEEKDAY"] = (List<object?> a) =>
        {
            object obj = DatePart(a[0], (DateTime d) => (int)(d.DayOfWeek + 1));
            int num = ((a.Count <= 1) ? 1 : ((int)Dd(a[1])));
            if (obj is double num2)
            {
                if (1 == 0)
                {
                }

                double num3 = num switch
                {
                    2 => (num2 + 5.0) % 7.0 + 1.0,
                    3 => (num2 + 5.0) % 7.0,
                    _ => num2,
                };
                if (1 == 0)
                {
                }

                return num3;
            }

            return obj;
        };
        dictionary["DAYS"] = (List<object?> a) => FirstError(a[0], a[1]) ?? ((object)(Math.Floor(Dd(a[0])) - Math.Floor(Dd(a[1]))));
        dictionary["EDATE"] = (List<object?> a) => FirstError(
            a[0],
            a[1]) ?? ((object)DateTime.FromOADate(Dd(a[0])).AddMonths((int)Dd(a[1])).Date.ToOADate());
        dictionary["EOMONTH"] = (List<object?> a) =>
        {
            object obj = FirstError(a[0], a[1]);
            if (obj != null)
            {
                return obj;
            }

            DateTime dateTime = DateTime.FromOADate(Dd(a[0])).AddMonths((int)Dd(a[1]));
            return new DateTime(dateTime.Year, dateTime.Month, DateTime.DaysInMonth(dateTime.Year, dateTime.Month)).ToOADate();
        };
        dictionary["NETWORKDAYS"] = (List<object?> a) =>
        {
            object obj = FirstError(a[0], a[1]);
            if (obj != null)
            {
                return obj;
            }

            DateTime dateTime = DateTime.FromOADate(Dd(a[0])).Date;
            DateTime dateTime2 = DateTime.FromOADate(Dd(a[1])).Date;
            int num = 1;
            if (dateTime2 < dateTime)
            {
                DateTime dateTime3 = dateTime2;
                dateTime2 = dateTime;
                dateTime = dateTime3;
                num = -1;
            }

            int num2 = 0;
            DateTime dateTime4 = dateTime;
            while (dateTime4 <= dateTime2)
            {
                DayOfWeek dayOfWeek = dateTime4.DayOfWeek;
                if (dayOfWeek != DayOfWeek.Saturday && dayOfWeek != DayOfWeek.Sunday)
                {
                    num2++;
                }

                dateTime4 = dateTime4.AddDays(1.0);
            }

            return (double)(num2 * num);
        };
        dictionary["VLOOKUP"] = (List<object?> a) => Lookup(a, vertical: true);
        dictionary["HLOOKUP"] = (List<object?> a) => Lookup(a, vertical: false);
        dictionary["INDEX"] = (List<object?> a) =>
        {
            if (!(a[0] is RangeValue rangeValue))
            {
                return CellError.Value;
            }

            int num = ((a.Count <= 1 || a[1] == null) ? 1 : ((int)Dd(a[1])));
            int num2 = ((a.Count <= 2 || a[2] == null) ? 1 : ((int)Dd(a[2])));
            if (rangeValue.Rows == 1 && a.Count == 2)
            {
                num2 = num;
                num = 1;
            }

            return (num < 1 || num2 < 1 || num > rangeValue.Rows || num2 > rangeValue.Cols)
                ? CellError.Ref
                : rangeValue.Get(num - 1, num2 - 1);
        };
        dictionary["MATCH"] = (List<object?> a) =>
        {
            if (!(a[1] is RangeValue rangeValue) || (rangeValue.Rows != 1 && rangeValue.Cols != 1))
            {
                return CellError.NA;
            }

            object obj = Scalar(a[0]);
            int num = ((a.Count <= 2) ? 1 : ((int)Dd(a[2])));
            int num2 = Math.Max(rangeValue.Rows, rangeValue.Cols);
            int num3 = -1;
            for (int i = 0; i < num2; i++)
            {
                object obj2 = ((rangeValue.Rows == 1) ? rangeValue.Get(0, i) : rangeValue.Get(i, 0));
                if (obj2 != null)
                {
                    int num4 = Compare(obj2, obj);
                    switch (num)
                    {
                        case 0:
                            if (!Matches(obj2, obj, exact: true))
                            {
                                continue;
                            }

                            return (double)i + 1.0;
                        case 1:
                            if (num4 <= 0)
                            {
                                num3 = i;
                                continue;
                            }

                            break;
                        default:
                            if (num4 >= 0)
                            {
                                num3 = i;
                                continue;
                            }

                            break;
                    }

                    break;
                }
            }

            return (num3 < 0) ? CellError.NA : ((object)((double)num3 + 1.0));
        };
        dictionary["XLOOKUP"] = (List<object?> a) =>
        {
            if (!(a[1] is RangeValue rangeValue) || !(a[2] is RangeValue rangeValue2))
            {
                return CellError.Value;
            }

            object crit = Scalar(a[0]);
            int num = Math.Max(rangeValue.Rows, rangeValue.Cols);
            for (int i = 0; i < num; i++)
            {
                object v = ((rangeValue.Rows == 1) ? rangeValue.Get(0, i) : rangeValue.Get(i, 0));
                if (Matches(v, crit, exact: true))
                {
                    return (rangeValue2.Rows == 1) ? rangeValue2.Get(0, i) : rangeValue2.Get(i, 0);
                }
            }

            return (a.Count > 3 && a[3] != null) ? Scalar(a[3]) : CellError.NA;
        };
        dictionary["ROWS"] = (List<object?> a) => (a[0] is RangeValue rangeValue) ? ((double)rangeValue.Rows) : 1.0;
        dictionary["COLUMNS"] = (List<object?> a) => (a[0] is RangeValue rangeValue) ? ((double)rangeValue.Cols) : 1.0;
        dictionary["RAND"] = (List<object?> _) => Random.Shared.NextDouble();
        dictionary["RANDBETWEEN"] = (List<object?> a) => FirstError(a[0], a[1]) ?? ((object)(double)Random.Shared.Next(
            (int)Math.Ceiling(Dd(a[0])),
            (int)Math.Floor(Dd(a[1])) + 1));
        return dictionary;
    }

    private static readonly Regex _spaceRuns = new Regex(" {2,}", RegexOptions.Compiled);

    private static Regex SpaceRuns() => _spaceRuns;

    private static object Left(string s, int n)
    {
        return (n < 0) ? ((object)CellError.Value) : ((object)s.Substring(0, Math.Min(n, s.Length)));
    }

    private static double Round(double v, int digits, MidpointRounding mode)
    {
        if (digits >= 0)
        {
            return Math.Round(v, Math.Min(digits, 15), mode);
        }

        double num = Math.Pow(10.0, -digits);
        return Math.Round(v / num, mode) * num;
    }

    private static double RoundDir(double v, int digits, bool up)
    {
        double num = Math.Pow(10.0, digits);
        double num2 = v * num;
        if (up)
        {
            num2 = ((num2 >= 0.0) ? Math.Ceiling(num2 - 1E-09) : Math.Floor(num2 + 1E-09));
        }
        else
        {
            num2 = Math.Truncate(num2 + ((num2 >= 0.0) ? 1E-09 : (-1E-09)));
        }

        return num2 / num;
    }

    private static object Step(double v, double step, Func<double, double> f)
    {
        return (step == 0.0) ? 0.0 : (f(v / step) * step);
    }

    private static object DateSerial(int y, int m, int d)
    {
        if (y < 1900)
        {
            y += 1900;
        }

        try
        {
            return new DateTime(y, 1, 1).AddMonths(m - 1).AddDays(d - 1).ToOADate();
        }
        catch (ArgumentOutOfRangeException)
        {
            return CellError.Num;
        }
    }

    private static object DatePart(object? v, Func<DateTime, int> part)
    {
        object obj = D(v);
        if (!(obj is double num) || 1 == 0)
        {
            return obj;
        }

        if (num < 0.0 || num > 2958465.0)
        {
            return CellError.Num;
        }

        return (double)part(DateTime.FromOADate(num));
    }

    private static object Logic(List<object?> args, Func<List<bool>, bool> f)
    {
        List<bool> list = new List<bool>();
        foreach (object arg in args)
        {
            if (arg is RangeValue rangeValue)
            {
                foreach (object item in rangeValue.Values())
                {
                    if (item is bool || item is double)
                    {
                        object obj = Bool(item);
                        list.Add(obj is bool && (bool)obj);
                    }
                }
            }
            else
            {
                object obj2 = Bool(arg);
                if (obj2 is CellError result)
                {
                    return result;
                }

                list.Add((bool)obj2);
            }
        }

        return (list.Count == 0) ? CellError.Value : ((object)f(list));
    }

    internal static bool Matches(object? v, object? crit, bool exact = false)
    {
        if (crit is double || crit is bool || (exact && !(crit is string)))
        {
            return v != null && Compare(v, crit) == 0;
        }

        string text = Text(crit);
        string text2 = "=";
        if (!exact)
        {
            string[] array = new string[6] { "<>", "<=", ">=", "=", "<", ">" };
            foreach (string text3 in array)
            {
                if (text.StartsWith(text3, StringComparison.Ordinal))
                {
                    text2 = text3;
                    text = text.Substring(text3.Length);
                    break;
                }
            }
        }

        object obj = (double.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out var result) ? ((object)result) : text);
        if (obj is string text4 && (text2 == "=" || text2 == "<>") && (text4.Contains('*') || text4.Contains('?')))
        {
            string pattern = "^" + Regex.Escape(text4).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            bool flag = v != null && Regex.IsMatch(Text(v), pattern, RegexOptions.IgnoreCase);
            return (text2 == "=") ? flag : (!flag);
        }

        if (obj is string { Length: 0 } && text2 == "=")
        {
            return v == null || (v is string text6 && text6.Length == 0);
        }

        if (v == null)
        {
            return text2 == "<>" && (!(obj is string text7) || text7.Length != 0);
        }

        if (obj is double && !(v is double))
        {
            return text2 == "<>";
        }

        int num = Compare(v, obj);
        if (1 == 0)
        {
        }

        bool result2 = text2 switch
        {
            "=" => num == 0,
            "<>" => num != 0,
            "<" => num < 0,
            ">" => num > 0,
            "<=" => num <= 0,
            _ => num >= 0,
        };
        if (1 == 0)
        {
        }

        return result2;
    }

    private static object CondAgg(RangeValue test, object? crit, RangeValue values, Func<List<double>, object> f)
    {
        List<double> list = new List<double>();
        foreach (var (r, c, v) in test.All())
        {
            if (Matches(v, crit) && values.Get(r, c) is double item)
            {
                list.Add(item);
            }
        }

        return f(list);
    }

    private static object MultiCond(List<object?> a, int first, RangeValue? values, Func<List<double>, object> f)
    {
        List<(RangeValue, object)> list = new List<(RangeValue, object)>();
        for (int i = first; i + 1 < a.Count; i += 2)
        {
            if (!(a[i] is RangeValue item))
            {
                return CellError.Value;
            }

            list.Add((item, Scalar(a[i + 1])));
        }

        if (list.Count == 0)
        {
            return CellError.Value;
        }

        RangeValue item2 = list[0].Item1;
        List<double> list2 = new List<double>();
        for (int r = 0; r < item2.Rows; r++)
        {
            int c;
            for (c = 0; c < item2.Cols; c++)
            {
                if (list.All(((RangeValue Range, object Crit) p) => Matches(p.Range.Get(r, c), p.Crit)))
                {
                    if (values == null)
                    {
                        list2.Add(1.0);
                    }
                    else if (values.Get(r, c) is double item3)
                    {
                        list2.Add(item3);
                    }
                }
            }
        }

        return f(list2);
    }

    private static object? Lookup(List<object?> a, bool vertical)
    {
        if (!(a[1] is RangeValue rangeValue))
        {
            return CellError.Value;
        }

        object obj = Scalar(a[0]);
        if (obj is CellError)
        {
            return obj;
        }

        int num = (int)Dd(a[2]);
        int num2;
        if (a.Count >= 4 && a[3] != null)
        {
            object obj2 = Bool(Scalar(a[3]));
            num2 = ((obj2 is bool && (bool)obj2) ? 1 : 0);
        }
        else
        {
            num2 = 1;
        }

        bool flag = (byte)num2 != 0;
        int num3 = (vertical ? rangeValue.Rows : rangeValue.Cols);
        int num4 = (vertical ? rangeValue.Cols : rangeValue.Rows);
        if (num < 1 || num > num4)
        {
            return CellError.Ref;
        }

        int num5 = -1;
        for (int i = 0; i < num3; i++)
        {
            object obj3 = (vertical ? rangeValue.Get(i, 0) : rangeValue.Get(0, i));
            if (flag)
            {
                if (obj3 != null)
                {
                    if (Compare(obj3, obj) > 0)
                    {
                        break;
                    }

                    num5 = i;
                }
            }
            else if (Matches(obj3, obj, !(obj is string)) || (obj is string crit && obj3 != null && Matches(obj3, crit)))
            {
                num5 = i;
                break;
            }
        }

        if (num5 < 0)
        {
            return CellError.NA;
        }

        return vertical ? rangeValue.Get(num5, num - 1) : rangeValue.Get(num - 1, num5);
    }
}
