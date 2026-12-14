using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Cognition;

/// <summary>
/// Deterministic logic cell: parses propositional expressions
/// (NOT / AND / OR / XOR / → with parentheses) and generates full truth tables.
/// </summary>
public static partial class LogicEngine
{
    public static bool TryTruthTable(string text, out string table)
    {
        table = "";
        string? expr = ExtractExpression(text);
        if (expr == null)
        {
            return false;
        }

        try
        {
            var parser = new Parser(expr);
            var root = parser.ParseAll();
            var vars = parser.Variables.OrderBy(v => v).ToList();
            if (vars.Count == 0 || vars.Count > 6)
            {
                return false;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Truth table for: {expr}");
            sb.AppendLine(string.Join("  ", vars) + "  |  result");
            int satisfying = 0;
            int rows = 1 << vars.Count;
            for (int mask = 0; mask < rows; mask++)
            {
                var values = new Dictionary<string, bool>();
                var cells = new List<string>();
                for (int i = 0; i < vars.Count; i++)
                {
                    bool v = (mask & (1 << (vars.Count - 1 - i))) != 0;
                    values[vars[i]] = v;
                    cells.Add(v ? "T" : "F");
                }

                bool result = Eval(root, values);
                if (result)
                {
                    satisfying++;
                }

                sb.AppendLine($"{string.Join("  ", cells)}  |  {(result ? "TRUE" : "false")}");
            }

            sb.AppendLine($"Satisfying assignments: {satisfying} of {rows}" +
                          (satisfying == rows ? " — a tautology, always true."
                          : satisfying == 0 ? " — a contradiction, never true."
                          : "."));
            table = sb.ToString().TrimEnd();
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            return false;
        }
    }

    private static string? ExtractExpression(string text)
    {
        // Prefer an explicit expression after ':' or the words "truth table for/of".
        string t = text.Trim().TrimEnd('?');
        int colon = t.IndexOf(':');
        string candidate = colon >= 0 ? t[(colon + 1)..].Trim() : t;
        var m = Regex.Match(candidate, @"(?i)truth table (?:for|of)\s+(.+)$");
        if (m.Success)
        {
            candidate = m.Groups[1].Value.Trim();
        }

        candidate = Regex.Replace(candidate, @"^(please\s+)?(truth table|evaluate|show)\s*", "", RegexOptions.IgnoreCase).Trim();

        // Must look propositional: variables plus at least one operator or "not".
        bool hasOp = Regex.IsMatch(candidate, @"(?i)\b(and|or|not|xor)\b|->|=>|&|\||~|∧|∨|¬");
        bool hasVar = Regex.IsMatch(candidate, @"\b[A-Za-z][A-Za-z0-9]*\b");
        return hasOp && hasVar ? candidate : null;
    }

    private static bool Eval(Node node, Dictionary<string, bool> values) => node.Kind switch
    {
        0 => values[node.Name!],
        1 => !Eval(node.Left!, values),
        2 => Eval(node.Left!, values) && Eval(node.Right!, values),
        3 => Eval(node.Left!, values) || Eval(node.Right!, values),
        4 => Eval(node.Left!, values) ^ Eval(node.Right!, values),
        5 => !Eval(node.Left!, values) || Eval(node.Right!, values),
        6 => node.Const,
        _ => false,
    };
}
