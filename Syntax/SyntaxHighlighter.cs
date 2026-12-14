using System.Text.RegularExpressions;

namespace XUI.Syntax;

public sealed class SyntaxHighlighter
{
    private static readonly Regex NumberRx = new Regex(
        "\\G(?:0[xX][0-9a-fA-F_]+|0[bB][01_]+|0[oO][0-7_]+|(?:\\d[\\d_]*)?\\.?\\d[\\d_]*(?:[eE][+-]?\\d+)?)[a-zA-Z%]*",
        RegexOptions.Compiled);

    private static readonly Regex EntityRx = new Regex("\\G&(?:#\\d+|#x[0-9a-fA-F]+|\\w+);", RegexOptions.Compiled);

    private readonly LanguageDefinition _d;

    private readonly HashSet<string> _kw;

    private readonly HashSet<string> _ctl;

    private readonly HashSet<string> _types;

    private readonly HashSet<string> _lits;

    private readonly HashSet<string> _builtins;

    private readonly StringRule[] _strings;

    private readonly (Regex Rx, RegexRule Rule)[] _rules;

    private readonly StringComparison _cmp;

    public LanguageDefinition Language => _d;

    public SyntaxHighlighter(LanguageDefinition def)
    {
        _d = def;
        StringComparer comparer = (def.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        _cmp = (def.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
        _kw = new HashSet<string>(def.Keywords, comparer);
        _ctl = new HashSet<string>(def.ControlKeywords, comparer);
        _types = new HashSet<string>(def.Types, comparer);
        _lits = new HashSet<string>(def.Literals, comparer);
        _builtins = new HashSet<string>(def.Builtins, comparer);
        _strings = def.Strings.OrderByDescending((StringRule s) => s.Start.Length).ToArray();
        _rules = def.Rules
            .Select((RegexRule r) => (new Regex("\\G(?:" + r.Pattern + ")", (RegexOptions)(8 | (r.IgnoreCase ? 1 : 0))), r: r))
            .ToArray();
    }

    private bool At(string line, int i, string s)
    {
        return s.Length > 0 && i + s.Length <= line.Length && string.Compare(line, i, s, 0, s.Length, _cmp) == 0;
    }

    private bool IsIdentStart(char c)
    {
        return char.IsLetter(c) || c == '_' || _d.IdentifierChars.Contains(c);
    }

    private bool IsIdentPart(char c)
    {
        return char.IsLetterOrDigit(c) || c == '_' || _d.IdentifierChars.Contains(c);
    }

    public int Tokenize(string line, int state, List<Token> tokens)
    {
        int i = 0;
        int length = line.Length;
        if (state >= 1 && state < 100)
        {
            BlockRule blockRule = _d.BlockComments[state - 1];
            int num = line.IndexOf(blockRule.End, 0, _cmp);
            if (num < 0)
            {
                Add(0, length, blockRule.Kind);
                return state;
            }

            Add(0, num + blockRule.End.Length, blockRule.Kind);
            i = num + blockRule.End.Length;
        }
        else if (state >= 100 && state < 200)
        {
            StringRule stringRule = _strings[state - 100];
            int num2 = FindStringEnd(line, 0, stringRule);
            if (num2 < 0)
            {
                Add(0, length, stringRule.Kind);
                return state;
            }

            Add(0, num2, stringRule.Kind);
            i = num2;
        }
        else if (state == 300)
        {
            i = ScanTag(line, 0, tokens, out var closed);
            if (!closed)
            {
                return 300;
            }
        }

        bool flag = true;
        for (int j = 0; j < i; j++)
        {
            if (!char.IsWhiteSpace(line[j]))
            {
                flag = false;
                break;
            }
        }

        while (i < length)
        {
            char c = line[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            bool flag2 = flag;
            flag = false;
            bool flag3 = false;
            (Regex, RegexRule)[] rules = _rules;
            for (int k = 0; k < rules.Length; k++)
            {
                var (regex, regexRule) = rules[k];
                if (!regexRule.LineStart || flag2)
                {
                    Match match = regex.Match(line, i);
                    if (match.Success && match.Length > 0)
                    {
                        Add(i, match.Length, regexRule.Kind);
                        i += match.Length;
                        flag3 = true;
                        break;
                    }
                }
            }

            if (flag3)
            {
                continue;
            }

            for (int l = 0; l < _d.BlockComments.Length; l++)
            {
                BlockRule blockRule2 = _d.BlockComments[l];
                if (At(line, i, blockRule2.Start))
                {
                    int num3 = line.IndexOf(blockRule2.End, i + blockRule2.Start.Length, _cmp);
                    if (num3 < 0)
                    {
                        Add(i, length - i, blockRule2.Kind);
                        return l + 1;
                    }

                    Add(i, num3 + blockRule2.End.Length - i, blockRule2.Kind);
                    i = num3 + blockRule2.End.Length;
                    flag3 = true;
                    break;
                }
            }

            if (flag3)
            {
                continue;
            }

            string[] lineComments = _d.LineComments;
            int num4 = 0;
            while (num4 < lineComments.Length)
            {
                string text = lineComments[num4];
                int num5;
                if (At(line, i, text))
                {
                    if (text.Length >= 2 && i + text.Length < length)
                    {
                        if (line[i + text.Length] == text[text.Length - 1])
                        {
                            num5 = ((text == "//" || text == "--") ? 1 : 0);
                            goto IL_03c9;
                        }
                    }

                    num5 = 0;
                    goto IL_03c9;
                }

                num4++;
                continue;
            IL_03c9:
                bool flag4 = (byte)num5 != 0;
                Add(i, length - i, flag4 ? TokenKind.DocComment : TokenKind.Comment);
                return 0;
            }

            if (((_d.Preprocessor != null) & flag2) && At(line, i, _d.Preprocessor))
            {
                int num6 = length;
                string[] lineComments2 = _d.LineComments;
                foreach (string value in lineComments2)
                {
                    int num7 = line.IndexOf(value, i + 1, StringComparison.Ordinal);
                    if (num7 > 0 && num7 < num6)
                    {
                        num6 = num7;
                    }
                }

                Add(i, num6 - i, TokenKind.Preprocessor);
                if (num6 < length)
                {
                    Add(num6, length - num6, TokenKind.Comment);
                }

                return 0;
            }

            if (_d.Markup)
            {
                if (c == '<' && i + 1 < length)
                {
                    char c2;
                    if (!char.IsLetter(line[i + 1]))
                    {
                        c2 = line[i + 1];
                        if (c2 != '!' && c2 != '/' && c2 != '?')
                        {
                            goto IL_05f8;
                        }
                    }

                    int num8 = i++;
                    c2 = line[i];
                    if (c2 == '!' || c2 == '/' || c2 == '?')
                    {
                        i++;
                    }

                    while (true)
                    {
                        bool flag5 = i < length;
                        bool flag6 = flag5;
                        if (flag6)
                        {
                            bool flag7 = char.IsLetterOrDigit(line[i]);
                            bool flag8 = flag7;
                            if (!flag8)
                            {
                                bool flag9;
                                switch (line[i])
                                {
                                    case '-':
                                    case '.':
                                    case ':':
                                    case '_':
                                        flag9 = true;
                                        break;
                                    default:
                                        flag9 = false;
                                        break;
                                }

                                flag8 = flag9;
                            }

                            flag6 = flag8;
                        }

                        if (!flag6)
                        {
                            break;
                        }

                        i++;
                    }

                    Add(num8, i - num8, TokenKind.Tag);
                    i = ScanTag(line, i, tokens, out var closed2);
                    if (!closed2)
                    {
                        return 300;
                    }

                    continue;
                }

                goto IL_05f8;
            }

            for (int n = 0; n < _strings.Length; n++)
            {
                StringRule stringRule2 = _strings[n];
                int num9;
                for (num9 = i; num9 < length && num9 - i < 2; num9++)
                {
                    if (stringRule2.Prefixes.Length <= 0)
                    {
                        break;
                    }

                    if (!stringRule2.Prefixes.Contains(line[num9]))
                    {
                        break;
                    }

                    if (At(line, num9, stringRule2.Start))
                    {
                        break;
                    }
                }

                if (At(line, num9, stringRule2.Start))
                {
                    int num10 = FindStringEnd(line, num9 + stringRule2.Start.Length, stringRule2);
                    if (num10 < 0)
                    {
                        Add(i, length - i, stringRule2.Kind);
                        return stringRule2.Multiline ? (100 + n) : 0;
                    }

                    Add(i, num10 - i, stringRule2.Kind);
                    i = num10;
                    flag3 = true;
                    break;
                }
            }

            if (flag3)
            {
                continue;
            }

            if (char.IsDigit(c) || (c == '.' && i + 1 < length && char.IsDigit(line[i + 1])))
            {
                Match match2 = NumberRx.Match(line, i);
                if (match2.Success && match2.Length > 0)
                {
                    Add(i, match2.Length, TokenKind.Number);
                    i += match2.Length;
                    continue;
                }
            }

            if (_d.DecoratorPrefix != null
                && At(line, i, _d.DecoratorPrefix)
                && i + _d.DecoratorPrefix.Length < length
                && IsIdentStart(line[i + _d.DecoratorPrefix.Length]))
            {
                int num11 = i;
                for (i += _d.DecoratorPrefix.Length; i < length && (IsIdentPart(line[i]) || line[i] == '.'); i++)
                {
                }

                Add(num11, i - num11, TokenKind.Decorator);
            }
            else if (_d.VariablePrefix != null
                && At(line, i, _d.VariablePrefix)
                && i + _d.VariablePrefix.Length < length
                && IsIdentStart(line[i + _d.VariablePrefix.Length]))
            {
                int num12 = i;
                for (i += _d.VariablePrefix.Length; i < length && IsIdentPart(line[i]); i++)
                {
                }

                Add(num12, i - num12, TokenKind.Variable);
            }
            else if (IsIdentStart(c))
            {
                int num13 = i;
                for (; i < length && IsIdentPart(line[i]); i++)
                {
                }

                TokenKind tokenKind = Classify(line.AsSpan(num13, i - num13).ToString(), line, i);
                if (tokenKind != TokenKind.Text)
                {
                    Add(num13, i - num13, tokenKind);
                }
            }
            else
            {
                if (_d.Operators.Contains(c))
                {
                    Add(i, 1, TokenKind.Operator);
                }
                else if ("()[]{},;.".Contains(c))
                {
                    Add(i, 1, TokenKind.Punctuation);
                }

                i++;
            }

            continue;
        IL_05f8:
            if (c == '&')
            {
                Match match3 = EntityRx.Match(line, i);
                if (match3.Success)
                {
                    Add(i, match3.Length, TokenKind.Literal);
                    i += match3.Length;
                    continue;
                }
            }

            int num14;
            for (num14 = i + 1; num14 < length && line[num14] != '<' && line[num14] != '&'; num14++)
            {
            }

            i = num14;
        }

        return 0;
        void Add(int s, int len, TokenKind kind)
        {
            if (len > 0)
            {
                tokens.Add(new Token(s, len, kind));
            }
        }
    }

    private TokenKind Classify(string w, string line, int after)
    {
        if (_ctl.Contains(w))
        {
            return TokenKind.ControlKeyword;
        }

        if (_kw.Contains(w))
        {
            return TokenKind.Keyword;
        }

        if (_types.Contains(w))
        {
            return TokenKind.Type;
        }

        if (_lits.Contains(w))
        {
            return TokenKind.Literal;
        }

        if (_builtins.Contains(w))
        {
            return TokenKind.Builtin;
        }

        if (_d.HighlightFunctions)
        {
            int i;
            for (i = after; i < line.Length && line[i] == ' '; i++)
            {
            }

            if (i < line.Length && line[i] == '(')
            {
                return TokenKind.Function;
            }
        }

        if (_d.UppercaseIdentifiersAreTypes && w.Length > 1 && char.IsUpper(w[0]) && w.Any(char.IsLower))
        {
            return TokenKind.Type;
        }

        return TokenKind.Text;
    }

    private int FindStringEnd(string line, int from, StringRule s)
    {
        int num = from;
        int length = line.Length;
        while (num < length)
        {
            if (s.Escape.Length > 0 && line[num] == s.Escape[0] && s.Escape != s.End)
            {
                num += 2;
            }
            else if (At(line, num, s.End))
            {
                if (!s.DoubledEndEscapes || !At(line, num + s.End.Length, s.End))
                {
                    return num + s.End.Length;
                }

                num += s.End.Length * 2;
            }
            else
            {
                num++;
            }
        }

        return -1;
    }

    private static int ScanTag(string line, int i, List<Token> tokens, out bool closed)
    {
        int length = line.Length;
        while (i < length)
        {
            char c = line[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (c == '>' || ((c == '/' || c == '?') && i + 1 < length && line[i + 1] == '>'))
            {
                int num = ((c == '>') ? 1 : 2);
                tokens.Add(new Token(i, num, TokenKind.Tag));
                closed = true;
                return i + num;
            }

            if (c == '"' || c == '\'')
            {
                int num2 = line.IndexOf(c, i + 1);
                int num3 = ((num2 < 0) ? length : (num2 + 1));
                tokens.Add(new Token(i, num3 - i, TokenKind.AttributeValue));
                i = num3;
                continue;
            }

            if (c == '=')
            {
                tokens.Add(new Token(i, 1, TokenKind.Operator));
                i++;
                continue;
            }

            int num4 = i;
            while (true)
            {
                bool flag = i < length && !char.IsWhiteSpace(line[i]);
                bool flag2 = flag;
                if (flag2)
                {
                    bool flag3;
                    switch (line[i])
                    {
                        case '"':
                        case '\'':
                        case '=':
                        case '>':
                            flag3 = true;
                            break;
                        default:
                            flag3 = false;
                            break;
                    }

                    flag2 = !flag3;
                }

                if (!flag2 || (line[i] == '/' && i + 1 < length && line[i + 1] == '>'))
                {
                    break;
                }

                i++;
            }

            if (i == num4)
            {
                i++;
            }
            else
            {
                tokens.Add(new Token(num4, i - num4, TokenKind.Attribute));
            }
        }

        closed = false;
        return length;
    }
}
