using System.Diagnostics;
using System.Text.RegularExpressions;

namespace XUI.Uninstall;

/// <summary>
/// Parses registry uninstall strings into executable + arguments and builds a
/// launchable <see cref="ProcessStartInfo"/>: quoted paths, MSI /I → /X
/// conversion, and quiet-mode handling (QuietUninstallString preferred).
/// </summary>
public static partial class UninstallCommand
{
    public static (string Exe, string Args) Parse(string command)
    {
        string text = command.Trim();
        if (text.Length == 0)
        {
            return ("", "");
        }

        if (text.StartsWith('"'))
        {
            int close = text.IndexOf('"', 1);
            if (close > 1)
            {
                return (text[1..close], text[(close + 1)..].Trim());
            }
        }

        int exeEnd = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exeEnd > 0)
        {
            int end = exeEnd + 4;
            return (text[..end], text[end..].Trim());
        }

        int space = text.IndexOf(' ');
        return space > 0 ? (text[..space], text[(space + 1)..].Trim()) : (text, "");
    }

    /// <summary>
    /// Converts an MSI install-mode command (/I{GUID}) to uninstall mode (/X{GUID}).
    /// </summary>
    public static string TransformForUninstall(string exe, string args)
    {
        if (!Path.GetFileName(exe).Equals("msiexec.exe", StringComparison.OrdinalIgnoreCase)
            && !Path.GetFileName(exe).Equals("msiexec", StringComparison.OrdinalIgnoreCase))
        {
            return args;
        }

        return MsiInstallPattern().Replace(args, "/X$1");
    }

    public static ProcessStartInfo BuildStartInfo(InstalledProgram program, bool quiet)
    {
        string command = quiet && !string.IsNullOrWhiteSpace(program.QuietUninstallString)
            ? program.QuietUninstallString!
            : program.UninstallString ?? "";
        var (exe, args) = Parse(command);
        args = TransformForUninstall(exe, args);
        if (quiet && string.IsNullOrWhiteSpace(program.QuietUninstallString))
        {
            args = Path.GetFileName(exe).StartsWith("msiexec", StringComparison.OrdinalIgnoreCase)
                ? args + " /quiet /norestart"
                : args + " /quiet";
        }

        return new ProcessStartInfo(exe, args) { UseShellExecute = true };
    }

    [GeneratedRegex(@"(?i)/I(\{[^}]+\})")]
    private static partial Regex MsiInstallPattern();
}
