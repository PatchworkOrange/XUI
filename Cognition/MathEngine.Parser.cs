using System.Globalization;

namespace XUI.Cognition;

public static partial class MathEngine
{
    private sealed class Parser(string expr)
    {
        private int _pos;

        public double ParseAll()
        {
            double value = ParseExpression();
            SkipSpaces();
            if (_pos != expr.Length)
            {
                throw new FormatException("Trailing characters.");
            }

            return value;
        }

        private double ParseExpression()
        {
            double value = ParseTerm();
            while (true)
            {
                SkipSpaces();
                if (Consume('+'))
                {
                    value += ParseTerm();
                }
                else if (Consume('-'))
                {
                    value -= ParseTerm();
                }
                else
                {
                    return value;
                }
            }
        }

        private double ParseTerm()
        {
            double value = ParsePower();
            while (true)
            {
                SkipSpaces();
                if (Consume('*'))
                {
                    value *= ParsePower();
                }
                else if (Consume('/'))
                {
                    double divisor = ParsePower();
                    if (divisor == 0)
                    {
                        throw new DivideByZeroException();
                    }

                    value /= divisor;
                }
                else if (Consume('%'))
                {
                    double divisor = ParsePower();
                    if (divisor == 0)
                    {
                        throw new DivideByZeroException();
                    }

                    value %= divisor;
                }
                else
                {
                    return value;
                }
            }
        }

        private double ParsePower()
        {
            double value = ParseUnary();
            SkipSpaces();
            if (Consume('^'))
            {
                value = Math.Pow(value, ParsePower());
            }

            return value;
        }

        private double ParseUnary()
        {
            SkipSpaces();
            if (Consume('-'))
            {
                return -ParseUnary();
            }

            if (Consume('+'))
            {
                return ParseUnary();
            }

            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            SkipSpaces();
            if (Consume('('))
            {
                double inner = ParseExpression();
                SkipSpaces();
                if (!Consume(')'))
                {
                    throw new FormatException("Missing ')'.");
                }

                return inner;
            }

            if (_pos < expr.Length && (char.IsDigit(expr[_pos]) || expr[_pos] == '.'))
            {
                int start = _pos;
                while (_pos < expr.Length && (char.IsDigit(expr[_pos]) || expr[_pos] == '.'))
                {
                    _pos++;
                }

                return double.Parse(expr[start.._pos], CultureInfo.InvariantCulture);
            }

            if (_pos < expr.Length && char.IsLetter(expr[_pos]))
            {
                int start = _pos;
                while (_pos < expr.Length && char.IsLetter(expr[_pos]))
                {
                    _pos++;
                }

                string name = expr[start.._pos].ToLowerInvariant();
                return name switch
                {
                    "pi" => Math.PI,
                    "tau" => Math.Tau,
                    "e" => Math.E,
                    _ => ParseFunction(name),
                };
            }

            throw new FormatException("Number, '(' or function expected.");
        }

        private double ParseFunction(string name)
        {
            SkipSpaces();
            var known = new HashSet<string> {
                "sqrt",
                "abs",
                "pow",
                "min",
                "max",
                "sin",
                "cos",
                "tan",
                "asin",
                "acos",
                "atan",
                "log",
                "log10",
                "ln",
                "exp",
                "gcd",
                "lcm",
                "floor",
                "ceil",
                "round" };
            if (!known.Contains(name))
            {
                throw new FormatException($"Unknown name '{name}'.");
            }

            if (!Consume('('))
            {
                throw new FormatException($"Function '{name}' needs '('.");
            }

            var args = new List<double>();
            SkipSpaces();
            if (!Consume(')'))
            {
                while (true)
                {
                    args.Add(ParseExpression());
                    SkipSpaces();
                    if (Consume(','))
                    {
                        continue;
                    }

                    if (Consume(')'))
                    {
                        break;
                    }

                    throw new FormatException("Expected ',' or ')'.");
                }
            }

            return name switch
            {
                "sqrt" => Math.Sqrt(args[0]),
                "abs" => Math.Abs(args[0]),
                "pow" => Math.Pow(args[0], args[1]),
                "min" => args.Min(),
                "max" => args.Max(),
                "sin" => Math.Sin(args[0]),
                "cos" => Math.Cos(args[0]),
                "tan" => Math.Tan(args[0]),
                "asin" => Math.Asin(args[0]),
                "acos" => Math.Acos(args[0]),
                "atan" => Math.Atan(args[0]),
                "log" or "log10" => Math.Log10(args[0]),
                "ln" => Math.Log(args[0]),
                "exp" => Math.Exp(args[0]),
                "gcd" => Gcd(args),
                "lcm" => Lcm(args),
                "floor" => Math.Floor(args[0]),
                "ceil" => Math.Ceiling(args[0]),
                "round" => Math.Round(args[0]),
                _ => throw new FormatException($"Unsupported function '{name}'."),
            };
        }

        private static double Gcd(IReadOnlyList<double> args)
        {
            long result = 0;
            foreach (double a in args)
            {
                long x = (long)Math.Round(Math.Abs(a));
                long y = result;
                while (y != 0)
                {
                    long t = y;
                    y = x % y;
                    x = t;
                }

                result = x;
            }

            return result;
        }

        private static double Lcm(IReadOnlyList<double> args)
        {
            long result = 1;
            foreach (double a in args)
            {
                long x = (long)Math.Round(Math.Abs(a));
                if (x == 0 || result == 0)
                {
                    result = 0;
                    continue;
                }

                result = result / (long)Gcd([result, x]) * x;
            }

            return result;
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
    }
}
