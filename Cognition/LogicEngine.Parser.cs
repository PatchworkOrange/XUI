using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Cognition;

public static partial class LogicEngine
{
    private sealed partial class Parser(string expr)
    {
        private int _pos;

        public HashSet<string> Variables { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Node ParseAll()
        {
            var node = ParseImplies();
            SkipSpaces();
            if (_pos != expr.Length)
            {
                throw new FormatException("Trailing characters in logic expression.");
            }

            return node;
        }

        private Node ParseImplies()
        {
            var left = ParseOr();
            SkipSpaces();
            if (Match("->") || Match("=>"))
            {
                return new Node(5, Left: left, Right: ParseImplies());
            }

            return left;
        }

        private Node ParseOr()
        {
            var left = ParseXor();
            while (true)
            {
                SkipSpaces();
                if (MatchWord("or") || Match("||") || Match("|") || Match("∨"))
                {
                    left = new Node(3, Left: left, Right: ParseXor());
                }
                else
                {
                    return left;
                }
            }
        }

        private Node ParseXor()
        {
            var left = ParseAnd();
            while (true)
            {
                SkipSpaces();
                if (MatchWord("xor"))
                {
                    left = new Node(4, Left: left, Right: ParseAnd());
                }
                else
                {
                    return left;
                }
            }
        }

        private Node ParseAnd()
        {
            var left = ParseUnary();
            while (true)
            {
                SkipSpaces();
                if (MatchWord("and") || Match("&&") || Match("&") || Match("∧"))
                {
                    left = new Node(2, Left: left, Right: ParseUnary());
                }
                else
                {
                    return left;
                }
            }
        }

        private Node ParseUnary()
        {
            SkipSpaces();
            if (MatchWord("not") || Match("~") || Match("¬"))
            {
                return new Node(1, Left: ParseUnary());
            }

            return ParsePrimary();
        }

        private Node ParsePrimary()
        {
            SkipSpaces();
            if (Consume('('))
            {
                var inner = ParseImplies();
                SkipSpaces();
                if (!Consume(')'))
                {
                    throw new FormatException("Missing ')'.");
                }

                return inner;
            }

            int start = _pos;
            while (_pos < expr.Length && (char.IsLetterOrDigit(expr[_pos]) || expr[_pos] == '_'))
            {
                _pos++;
            }

            if (start == _pos)
            {
                throw new FormatException("Variable expected.");
            }

            string word = expr[start.._pos];
            if (word.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return new Node(6, Const: true);
            }

            if (word.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                return new Node(6, Const: false);
            }

            Variables.Add(word);
            return new Node(0, Name: word);
        }

        private void SkipSpaces()
        {
            while (_pos < expr.Length && char.IsWhiteSpace(expr[_pos]))
            {
                _pos++;
            }
        }

        private bool Consume(char c)
        {
            if (_pos < expr.Length && expr[_pos] == c)
            {
                _pos++;
                return true;
            }

            return false;
        }

        private bool Match(string token)
        {
            SkipSpaces();
            if (expr.AsSpan(_pos).StartsWith(token, StringComparison.Ordinal))
            {
                _pos += token.Length;
                return true;
            }

            return false;
        }

        private bool MatchWord(string word)
        {
            SkipSpaces();
            if (_pos + word.Length <= expr.Length
                && string.Compare(expr, _pos, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) == 0
                && (_pos + word.Length == expr.Length || !char.IsLetterOrDigit(expr[_pos + word.Length])))
            {
                _pos += word.Length;
                return true;
            }

            return false;
        }
    }
}
