namespace XUI.Uninstall;

/// <summary>
/// One installed program from a Windows Uninstall registry key.
/// </summary>
public sealed class InstalledProgram
{
    public required string DisplayName
 { get; init; }

    public string? DisplayVersion
 { get; init; }

    public string? Publisher
 { get; init; }

    public string? InstallLocation
 { get; init; }

    public string? UninstallString
 { get; init; }

    public string? QuietUninstallString
 { get; init; }

    public long? EstimatedSizeKb
 { get; init; }

    public string? InstallDateRaw
 { get; init; }

    /// <summary>
    /// Registry identity for leftover/force-remove operations.
    /// </summary>
    public required string HiveName
 { get; init; } // HKEY_LOCAL_MACHINE | HKEY_CURRENT_USER

    public required string RegistryViewName
 { get; init; } // Registry64 | Registry32

    public required string KeyPath
 { get; init; } // path below the hive

    public string DisplaySize => EstimatedSizeKb is { } kb
        ? kb >= 1024 ? $"{kb / 1024.0:0.0} MB" : $"{kb:N0} KB"
        : "—";

    public string DisplayInstallDate =>
        InstallDateRaw is { Length: 8 } raw
        && DateTime.TryParseExact(raw, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var date)
            ? date.ToString("yyyy-MM-dd")
            : InstallDateRaw ?? "—";
}
