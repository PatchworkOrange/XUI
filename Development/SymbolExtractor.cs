using System.Text.RegularExpressions;

namespace XUI.Development;

/// <summary>
/// Extracts named symbols from assembler/C-like sources for the object browser
/// and code completion: procedures, labels, constants (EQU/=/ #define), macros
/// and simple C/C++ function definitions.
/// </summary>
public static partial class SymbolExtractor
{
    private static readonly HashSet<string> NotFunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "if", "for", "while", "switch", "sizeof", "return", "catch", "using", "typedef",
    };

    [GeneratedRegex(@"^\s*(?:public\s+|@)?(?<name>[A-Za-z_.$][\w.$]*)\s+(?:proc|function|func_procedure)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ProcPattern();

    [GeneratedRegex(@"^\s*(?<name>[A-Za-z_.$][\w.$]*)\s*:\s*(?:;.*)?$")]
    private static partial Regex LabelPattern();

    [GeneratedRegex(@"^\s*(?<name>[A-Za-z_.$][\w.$]*)\s+(?<kind>equ|=)(?:\s+|$)(?<detail>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex ConstPattern();

    [GeneratedRegex(@"^\s*(?<name>[A-Za-z_.$][\w.$]*)\s+macro\b", RegexOptions.IgnoreCase)]
    private static partial Regex MacroPattern();

    [GeneratedRegex(@"^\s*#define\s+(?<name>[A-Za-z_]\w*)(\([^)]*\))?\s*(?<detail>.*)$")]
    private static partial Regex DefinePattern();

    [GeneratedRegex(@"^\s*(?:[A-Za-z_][\w:<>]*\s+[*&]?\s*)+(?<name>[A-Za-z_]\w*)\s*\([^;]*\)\s*(?:\{|:)?\s*$")]
    private static partial Regex CFunctionPattern();

    public static List<SourceSymbol> Extract(string text)
    {
        var result = new List<SourceSymbol>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string[] lines = text.Replace("\r\n", "\n").Split('\n');

        void Add(string name, string kind, int line, string detail = "")
        {
            if (name.Length == 0)
            {
                return;
            }

            if (seen.Add(name + "|" + kind))
            {
                result.Add(new SourceSymbol(name, kind, line, detail));
            }
        }

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            int lineNo = i + 1;
            var mProc = ProcPattern().Match(line);
            if (mProc.Success)
            {
                Add(mProc.Groups["name"].Value, "Procedure", lineNo);
                continue;
            }

            var mMacro = MacroPattern().Match(line);
            if (mMacro.Success)
            {
                Add(mMacro.Groups["name"].Value, "Macro", lineNo);
                continue;
            }

            var mConst = ConstPattern().Match(line);
            if (mConst.Success)
            {
                Add(mConst.Groups["name"].Value, "Constant", lineNo,
                    mConst.Groups["detail"].Value.Trim());
                continue;
            }

            var mDefine = DefinePattern().Match(line);
            if (mDefine.Success)
            {
                Add(mDefine.Groups["name"].Value, "Constant", lineNo,
                    "#define " + mDefine.Groups["detail"].Value.Trim());
                continue;
            }

            var mLabel = LabelPattern().Match(line);
            if (mLabel.Success)
            {
                Add(mLabel.Groups["name"].Value, "Label", lineNo);
                continue;
            }

            var mFunc = CFunctionPattern().Match(line);
            if (mFunc.Success)
            {
                string name = mFunc.Groups["name"].Value;
                if (!NotFunctions.Contains(name))
                {
                    Add(name, "Function", lineNo);
                }
            }
        }

        result.Sort((a, b) => a.Line.CompareTo(b.Line));
        return result;
    }
}
