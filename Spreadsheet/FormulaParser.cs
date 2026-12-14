using System.Globalization;
using System.Text;

namespace XUI.Spreadsheet;

internal static partial class FormulaParser
{
    public static Node Parse(string formula)
    {
        List<Tok> list = Tokenize(formula);
        int p = 0;
        Node result = Comparison(list, ref p);
        if (list[p].Kind != T.End)
        {
            throw new FormatException("Unexpected \"" + list[p].Text + "\".");
        }

        return result;
    }

    private static List<Tok> Tokenize(string s)
    {
        List<Tok> list = new List<Tok>();
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            int num;
            if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
            {
                num = i;
                for (; i < s.Length && (char.IsDigit(s[i]) || s[i] == '.'); i++)
                {
                }

                if (i < s.Length && (s[i] == 'e' || s[i] == 'E') && i + 1 < s.Length)
                {
                    if (!char.IsDigit(s[i + 1]))
                    {
                        char c2 = s[i + 1];
                        if ((c2 != '+' && c2 != '-') || i + 2 >= s.Length || !char.IsDigit(s[i + 2]))
                        {
                            goto IL_013b;
                        }
                    }

                    for (i += 2; i < s.Length && char.IsDigit(s[i]); i++)
                    {
                    }
                }

                goto IL_013b;
            }

            int num3;
            switch (c)
            {
                case '"':
                    {
                        StringBuilder stringBuilder = new StringBuilder();
                        i++;
                        while (i < s.Length)
                        {
                            if (s[i] == '"')
                            {
                                if (i + 1 >= s.Length || s[i + 1] != '"')
                                {
                                    i++;
                                    break;
                                }

                                stringBuilder.Append('"');
                                i += 2;
                            }
                            else
                            {
                                stringBuilder.Append(s[i++]);
                            }
                        }

                        list.Add(new Tok(T.Str, stringBuilder.ToString()));
                        continue;
                    }

                case '#':
                    {
                        int num5 = i;
                        for (i++; i < s.Length; i++)
                        {
                            if (!char.IsLetterOrDigit(s[i]))
                            {
                                char c2 = s[i];
                                if (c2 != '!' && c2 != '/' && c2 != '?')
                                {
                                    break;
                                }
                            }
                        }

                        num3 = num5;
                        list.Add(new Tok(T.Err, s.Substring(num3, i - num3)));
                        continue;
                    }

                case '\'':
                    {
                        int num2 = ++i;
                        for (; i < s.Length && (s[i] != '\'' || (i + 1 < s.Length && s[i + 1] == '\'')); i += ((s[i] != '\'') ? 1 : 2))
                        {
                        }

                        num3 = num2;
                        string text = s.Substring(num3, i - num3).Replace("''", "'");
                        i++;
                        if (i < s.Length && s[i] == '!')
                        {
                            i++;
                            int num4 = i;
                            for (; i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '$'); i++)
                            {
                            }

                            num3 = num4;
                            list.Add(new Tok(T.Ref, text + "!" + s.Substring(num3, i - num3)));
                            continue;
                        }

                        throw new FormatException("A quoted name must be a sheet followed by '!'.");
                    }
            }

            if (char.IsLetter(c) || c == '$' || c == '_')
            {
                int num6 = i;
                for (; i < s.Length; i++)
                {
                    if (!char.IsLetterOrDigit(s[i]))
                    {
                        char c2 = s[i];
                        if (c2 != '$' && c2 != '.' && c2 != '_')
                        {
                            break;
                        }
                    }
                }

                num3 = num6;
                string text2 = s.Substring(num3, i - num3);
                if (i < s.Length && s[i] == '!')
                {
                    i++;
                    int num7 = i;
                    for (; i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '$'); i++)
                    {
                    }

                    num3 = num7;
                    list.Add(new Tok(T.Ref, text2 + "!" + s.Substring(num3, i - num3)));
                }
                else if (i < s.Length && s[i] == '(')
                {
                    list.Add(new Tok(T.Name, text2.ToUpperInvariant()));
                }
                else if (text2.Equals("TRUE", StringComparison.OrdinalIgnoreCase)
                    || text2.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(new Tok(T.Bool, text2.ToUpperInvariant()));
                }
                else if (IsRefText(text2))
                {
                    list.Add(new Tok(T.Ref, text2));
                }
                else
                {
                    list.Add(new Tok(T.Name, text2.ToUpperInvariant()));
                }

                continue;
            }

            switch (c)
            {
                case '(':
                    list.Add(new Tok(T.LParen, "("));
                    i++;
                    break;
                case ')':
                    list.Add(new Tok(T.RParen, ")"));
                    i++;
                    break;
                case ',':
                case ';':
                    list.Add(new Tok(T.Comma, ","));
                    i++;
                    break;
                case ':':
                    list.Add(new Tok(T.Colon, ":"));
                    i++;
                    break;
                case '<':
                    if (i + 1 >= s.Length || (s[i + 1] != '=' && s[i + 1] != '>'))
                    {
                        goto case '%';
                    }

                    list.Add(new Tok(T.Op, s.Substring(i, 2)));
                    i += 2;
                    break;
                case '>':
                    if (i + 1 >= s.Length || s[i + 1] != '=')
                    {
                        goto case '%';
                    }

                    list.Add(new Tok(T.Op, ">="));
                    i += 2;
                    break;
                case '%':
                case '&':
                case '*':
                case '+':
                case '-':
                case '/':
                case '=':
                case '^':
                    list.Add(new Tok(T.Op, c.ToString()));
                    i++;
                    break;
                default:
                    throw new FormatException($"Unexpected character '{c}'.");
            }

            continue;
        IL_013b:
            num3 = num;
            list.Add(new Tok(T.Num, s.Substring(num3, i - num3)));
        }

        list.Add(new Tok(T.End, ""));
        return list;
    }

    private static bool IsRefText(string w)
    {
        string text = w.Replace("$", "");
        int i;
        for (i = 0; i < text.Length && char.IsLetter(text[i]); i++)
        {
        }

        if (i == 0 || i > 3)
        {
            return false;
        }

        if (i == text.Length)
        {
            return false;
        }

        return text.Substring(i).All(char.IsDigit);
    }

    private static Node Comparison(List<Tok> t, ref int p)
    {
        Node node = Concat(t, ref p);
        while (true)
        {
            bool flag = t[p].Kind == T.Op;
            bool flag2 = flag;
            if (flag2)
            {
                bool flag3;
                switch (t[p].Text)
                {
                    case "=":
                    case "<>":
                    case "<":
                    case ">":
                    case "<=":
                    case ">=":
                        flag3 = true;
                        break;
                    default:
                        flag3 = false;
                        break;
                }

                flag2 = flag3;
            }

            if (!flag2)
            {
                break;
            }

            string text = t[p++].Text;
            node = new BinaryNode(text, node, Concat(t, ref p));
        }

        return node;
    }

    private static Node Concat(List<Tok> t, ref int p)
    {
        Node node = Additive(t, ref p);
        while (t[p].Kind == T.Op && t[p].Text == "&")
        {
            p++;
            node = new BinaryNode("&", node, Additive(t, ref p));
        }

        return node;
    }

    private static Node Additive(List<Tok> t, ref int p)
    {
        Node node = Multiplicative(t, ref p);
        while (t[p].Kind == T.Op)
        {
            string text = t[p].Text;
            if (!(text == "+") && !(text == "-"))
            {
                break;
            }

            string text2 = t[p++].Text;
            node = new BinaryNode(text2, node, Multiplicative(t, ref p));
        }

        return node;
    }

    private static Node Multiplicative(List<Tok> t, ref int p)
    {
        Node node = Power(t, ref p);
        while (t[p].Kind == T.Op)
        {
            string text = t[p].Text;
            if (!(text == "*") && !(text == "/"))
            {
                break;
            }

            string text2 = t[p++].Text;
            node = new BinaryNode(text2, node, Power(t, ref p));
        }

        return node;
    }

    private static Node Power(List<Tok> t, ref int p)
    {
        Node node = Unary(t, ref p);
        while (t[p].Kind == T.Op && t[p].Text == "^")
        {
            p++;
            node = new BinaryNode("^", node, Unary(t, ref p));
        }

        return node;
    }

    private static Node Unary(List<Tok> t, ref int p)
    {
        if (t[p].Kind == T.Op)
        {
            string text = t[p].Text;
            if (text == "-" || text == "+")
            {
                char op = t[p++].Text[0];
                return new UnaryNode(op, Unary(t, ref p));
            }
        }

        Node node = Primary(t, ref p);
        while (t[p].Kind == T.Op && t[p].Text == "%")
        {
            p++;
            node = new PercentNode(node);
        }

        return node;
    }

    private static Node Primary(List<Tok> t, ref int p)
    {
        Tok tok = t[p++];
        switch (tok.Kind)
        {
            case T.Num:
                if (t[p].Kind == T.Colon && t[p + 1].Kind == T.Num)
                {
                    p++;
                    Tok tok2 = t[p++];
                    int row = int.Parse(tok.Text, CultureInfo.InvariantCulture) - 1;
                    int row2 = int.Parse(tok2.Text, CultureInfo.InvariantCulture) - 1;
                    return new RangeNode(
                        new RefNode(null, row, 0, AbsRow: false, AbsCol: true),
                        new RefNode(null, row2, 16383, AbsRow: false, AbsCol: true));
                }

                return new NumNode(double.Parse(tok.Text, CultureInfo.InvariantCulture));
            case T.Str:
                return new StrNode(tok.Text);
            case T.Bool:
                return new BoolNode(tok.Text == "TRUE");
            case T.Err:
                return new ErrNode(CellError.FromCode(tok.Text) ?? CellError.Name);
            case T.Ref:
                {
                    RefNode refNode = ParseRef(tok.Text, null);
                    if (t[p].Kind == T.Colon)
                    {
                        T kind = t[p + 1].Kind;
                        if (kind == T.Ref || kind == T.Name)
                        {
                            p++;
                            Tok tok3 = t[p++];
                            if (tok3.Kind != T.Ref)
                            {
                                throw new FormatException("Bad range.");
                            }

                            RefNode refNode2 = ParseRef(tok3.Text, refNode.Sheet);
                            return new RangeNode(refNode, refNode2 with
                            {
                                Sheet = refNode.Sheet
                            });
                        }
                    }

                    return refNode;
                }

            case T.Name:
                if (t[p].Kind == T.Colon && t[p + 1].Kind == T.Name && IsColumn(tok.Text) && IsColumn(t[p + 1].Text))
                {
                    p++;
                    Tok tok4 = t[p++];
                    return new RangeNode(
                        new RefNode(null, 0, CellAddress.ColumnIndex(tok.Text.Replace("$", "")), AbsRow: true, tok.Text.StartsWith('$')),
                        new RefNode(
                            null,
                            1048575,
                            CellAddress.ColumnIndex(tok4.Text.Replace("$", "")),
                            AbsRow: true,
                            tok4.Text.StartsWith('$')));
                }

                if (t[p].Kind == T.LParen)
                {
                    p++;
                    List<Node> list = new List<Node>();
                    if (t[p].Kind != T.RParen)
                    {
                        while (true)
                        {
                            T kind = t[p].Kind;
                            if (kind == T.RParen || kind == T.Comma)
                            {
                                list.Add(new StrNode("\0missing"));
                            }
                            else
                            {
                                list.Add(Comparison(t, ref p));
                            }

                            if (t[p].Kind == T.Comma)
                            {
                                p++;
                                continue;
                            }

                            break;
                        }
                    }

                    if (t[p++].Kind != T.RParen)
                    {
                        throw new FormatException("Missing ) after " + tok.Text + ".");
                    }

                    return new FuncNode(tok.Text, list);
                }

                return new NameNode(tok.Text);
            case T.LParen:
                {
                    Node inner = Comparison(t, ref p);
                    if (t[p++].Kind != T.RParen)
                    {
                        throw new FormatException("Missing ).");
                    }

                    return new ParenNode(inner);
                }

            default:
                throw new FormatException((tok.Kind == T.End) ? "The formula ends too soon." : ("Unexpected \"" + tok.Text + "\"."));
        }
    }

    private static bool IsColumn(string w)
    {
        int result;
        if (w.Replace("$", "").All(char.IsLetter))
        {
            int length = w.Replace("$", "").Length;
            result = ((length > 0 && length <= 3) ? 1 : 0);
        }
        else
        {
            result = 0;
        }

        return (byte)result != 0;
    }

    private static RefNode ParseRef(string text, string? sheet)
    {
        int num = text.LastIndexOf('!');
        if (num >= 0)
        {
            sheet = text.Substring(0, num);
            text = text.Substring(num + 1);
        }

        int i = 0;
        bool absCol = false;
        bool absRow = false;
        if (i < text.Length && text[i] == '$')
        {
            absCol = true;
            i++;
        }

        int num2 = i;
        for (; i < text.Length && char.IsLetter(text[i]); i++)
        {
        }

        string text2 = text;
        int num3 = num2;
        int num4 = CellAddress.ColumnIndex(text2.Substring(num3, i - num3));
        if (i < text.Length && text[i] == '$')
        {
            absRow = true;
            i++;
        }

        if (!int.TryParse(text.Substring(i), NumberStyles.None, CultureInfo.InvariantCulture, out var result) || num4 < 0)
        {
            throw new FormatException("\"" + text + "\" isn't a reference.");
        }

        return new RefNode(sheet, result - 1, num4, absRow, absCol);
    }

    public static string Write(Node n)
    {
        if (1 == 0)
        {
        }

        string result;
        if (!(n is NumNode { Value: var value }))
        {
            if (!(n is StrNode strNode))
            {
                if (!(n is BoolNode boolNode))
                {
                    if (!(n is ErrNode errNode))
                    {
                        if (!(n is RefNode r))
                        {
                            if (!(n is RangeNode rangeNode))
                            {
                                if (n is UnaryNode { Op: var reference } unaryNode)
                                {
                                    result = string.Concat(new ReadOnlySpan<char>(in reference), Write(unaryNode.Operand));
                                }
                                else if (n is PercentNode percentNode)
                                {
                                    result = Write(percentNode.Operand) + "%";
                                }
                                else if (n is BinaryNode binaryNode)
                                {
                                    result = Write(binaryNode.Left) + binaryNode.Op + Write(binaryNode.Right);
                                }
                                else if (n is ParenNode parenNode)
                                {
                                    result = "(" + Write(parenNode.Inner) + ")";
                                }
                                else if (n is NameNode nameNode)
                                {
                                    result = nameNode.Name;
                                }
                                else
                                {
                                    result = ((!(n is FuncNode { Name: var name } funcNode))
                                        ? ""
                                        : (name + "(" + string.Join(",", funcNode.Args.Select(Write)) + ")"));
                                }
                            }
                            else if (rangeNode.From.Col == 0 && rangeNode.To.Col == 16383)
                            {
                                result = ((rangeNode.From.Sheet != null)
                                    ? SheetPrefix(rangeNode.From.Sheet)
                                    : "") + (rangeNode.From.Row + 1) + ":" + (rangeNode.To.Row + 1);
                            }
                            else
                            {
                                RangeNode rangeNode2 = rangeNode;
                                if (rangeNode2.From.Row == 0 && rangeNode2.To.Row == 1048575)
                                {
                                    result = ((rangeNode2.From.Sheet != null)
                                        ? SheetPrefix(rangeNode2.From.Sheet)
                                        : "") + (rangeNode2.From.AbsCol
                                            ? "$"
                                            : "") + CellAddress.ColumnName(rangeNode2.From.Col) + ":" + (rangeNode2.To.AbsCol
                                                ? "$"
                                                : "") + CellAddress.ColumnName(rangeNode2.To.Col);
                                }
                                else
                                {
                                    RangeNode rangeNode3 = rangeNode;
                                    result = RefText(rangeNode3.From, withSheet: true) + ":" + RefText(rangeNode3.To, withSheet: false);
                                }
                            }
                        }
                        else
                        {
                            result = RefText(r, withSheet: true);
                        }
                    }
                    else
                    {
                        result = errNode.Error.Code;
                    }
                }
                else
                {
                    result = (boolNode.Value ? "TRUE" : "FALSE");
                }
            }
            else
            {
                result = ((strNode.Value == "\0missing") ? "" : ("\"" + strNode.Value.Replace("\"", "\"\"") + "\""));
            }
        }
        else
        {
            result = value.ToString("R", CultureInfo.InvariantCulture);
        }

        if (1 == 0)
        {
        }

        return result;
    }

    private static string SheetPrefix(string sheet)
    {
        return sheet.All((char ch) => char.IsLetterOrDigit(ch) || ch == '_') ? (sheet + "!") : ("'" + sheet.Replace("'", "''") + "'!");
    }

    private static string RefText(RefNode r, bool withSheet)
    {
        if (r.Row < 0 || r.Col < 0)
        {
            return "#REF!";
        }

        return ((withSheet && r.Sheet != null)
            ? SheetPrefix(r.Sheet)
            : "") + (r.AbsCol
                ? "$"
                : "") + CellAddress.ColumnName(r.Col) + (r.AbsRow ? "$" : "") + (r.Row + 1).ToString(CultureInfo.InvariantCulture);
    }

    public static Node Rewrite(Node n, Func<RefNode, RefNode?> map)
    {
        if (1 == 0)
        {
        }

        Node result;
        if (!(n is RefNode arg))
        {
            if (!(n is RangeNode rangeNode))
            {
                if (n is UnaryNode unaryNode)
                {
                    result = unaryNode with
                    {
                        Operand = Rewrite(unaryNode.Operand, map)
                    };
                }
                else if (n is PercentNode percentNode)
                {
                    result = percentNode with
                    {
                        Operand = Rewrite(percentNode.Operand, map)
                    };
                }
                else if (n is BinaryNode binaryNode)
                {
                    result = binaryNode with
                    {
                        Left = Rewrite(binaryNode.Left, map),
                        Right = Rewrite(binaryNode.Right, map)
                    };
                }
                else if (n is FuncNode funcNode)
                {
                    result = funcNode with
                    {
                        Args = funcNode.Args.Select((Node a) => Rewrite(a, map)).ToList()
                    };
                }
                else
                {
                    result = ((!(n is ParenNode parenNode)) ? n : parenNode with
                    {
                        Inner = Rewrite(parenNode.Inner, map)
                    });
                }
            }
            else
            {
                RefNode refNode = map(rangeNode.From);
                RefNode refNode2 = map(rangeNode.To);
                result = (((object)refNode != null && (object)refNode2 != null)
                    ? ((Node)new RangeNode(refNode, refNode2))
                    : ((Node)new ErrNode(CellError.Ref)));
            }
        }
        else
        {
            RefNode refNode3 = map(arg);
            result = (((object)refNode3 != null) ? ((Node)refNode3) : ((Node)new ErrNode(CellError.Ref)));
        }

        if (1 == 0)
        {
        }

        return result;
    }

    public static string Offset(string formula, int dRow, int dCol)
    {
        try
        {
            Node n = Rewrite(Parse(formula), (RefNode r) =>
            {
                int num = (r.AbsRow ? r.Row : (r.Row + dRow));
                int num2 = (r.AbsCol ? r.Col : (r.Col + dCol));
                return (num < 0 || num2 < 0 || num >= 1048576 || num2 >= 16384) ? null : r with
                {
                    Row = num,
                    Col = num2
                };
            });
            return Write(n);
        }
        catch (FormatException)
        {
            return formula;
        }
    }

    public static List<(int Start, int Length, string? Sheet, CellRange Range)> FindReferences(string formula)
    {
        List<(int, int, string, CellRange)> list = new List<(int, int, string, CellRange)>();
        int num = 0;
        while (num < formula.Length)
        {
            char c = formula[num];
            if (c == '"')
            {
                for (num++; num < formula.Length && formula[num] != '"'; num++)
                {
                }

                num++;
            }
            else if (char.IsLetter(c) || c == '$')
            {
                int num2 = num;
                while (true)
                {
                    bool flag = num < formula.Length;
                    bool flag2 = flag;
                    if (flag2)
                    {
                        bool flag3 = char.IsLetterOrDigit(formula[num]);
                        bool flag4 = flag3;
                        if (!flag4)
                        {
                            bool flag5;
                            switch (formula[num])
                            {
                                case '!':
                                case '$':
                                case ':':
                                case '_':
                                    flag5 = true;
                                    break;
                                default:
                                    flag5 = false;
                                    break;
                            }

                            flag4 = flag5;
                        }

                        flag2 = flag4;
                    }

                    if (!flag2)
                    {
                        break;
                    }

                    num++;
                }

                int num3 = num2;
                string text = formula.Substring(num3, num - num3);
                if ((num >= formula.Length || formula[num] != '(')
                    && (num2 <= 0 || (!char.IsLetterOrDigit(formula[num2 - 1]) && formula[num2 - 1] != '_')))
                {
                    string item = null;
                    string s = text;
                    int num4 = text.LastIndexOf('!');
                    if (num4 >= 0)
                    {
                        item = text.Substring(0, num4);
                        s = text.Substring(num4 + 1);
                    }

                    if (CellRange.TryParse(s, out var r))
                    {
                        list.Add((num2, text.Length, item, r));
                    }
                }
            }
            else
            {
                num++;
            }
        }

        return list;
    }
}
