using System.Text.RegularExpressions;

namespace XUI.Development;

/// <summary>
/// Parses common assembler/compiler diagnostic formats:
/// MSVC/ml64 "file(12,5): error A2008: message",
/// GCC/NASM "file.c:12:5: error: message" / "file.asm:12: error: message",
/// and FASM-style "file.asm(12) error: message".
/// </summary>
public static partial class BuildErrorParser
{
    [GeneratedRegex(@"^(?<file>.+?)\((?<line>\d+)(?:,(?<col>\d+))?\)\s*:\s*(?<sev>error|warning)\s+(?<code>[A-Za-z]+\d+)?\s*:?\s*(?<msg>.*)$")]
    private static partial Regex MsStyle();

    [GeneratedRegex(@"^(?<file>.+?):(?<line>\d+)(?::(?<col>\d+))?:\s*(?<sev>error|warning|fatal error)\b\s*(?<code>[A-Za-z]+\d+)?\s*:?\s*(?<msg>.*)$")]
    private static partial Regex ColonStyle();

    [GeneratedRegex(@"^(?<file>.+?)\((?<line>\d+)(?:,(?<col>\d+))?\)\s+(?<sev>error|warning)\b\s*:?\s*(?<msg>.*)$")]
    private static partial Regex FasmStyle();

    public static BuildError? Parse(string line, string? projectDir = null)
    {
        foreach (var regex in new[] { MsStyle(), ColonStyle(), FasmStyle() })
        {
            var m = regex.Match(line);
            if (!m.Success)
            {
                continue;
            }

            string file = m.Groups["file"].Value.Trim().Trim('"');
            if (projectDir != null && !Path.IsPathRooted(file))
            {
                file = Path.Combine(projectDir, file);
            }

            int lineNo = int.Parse(m.Groups["line"].Value);
            int? column = m.Groups["col"].Success ? int.Parse(m.Groups["col"].Value) : null;
            string severity = m.Groups["sev"].Value;
            if (severity.StartsWith("fatal", StringComparison.OrdinalIgnoreCase))
            {
                severity = "error";
            }

            string? code = regex == MsStyle() || regex == ColonStyle()
                ? (m.Groups["code"].Success ? m.Groups["code"].Value : null)
                : null;
            string message = m.Groups["msg"].Value.Trim();
            if (code != null && message.StartsWith(code, StringComparison.Ordinal))
            {
                message = message[code.Length..].TrimStart(':', ' ');
            }

            if (message.Length == 0)
            {
                message = line.Trim();
            }

            return new BuildError(file, lineNo, column, severity, code, message);
        }

        return null;
    }
}
