namespace XUI.Uninstall;

/// <summary>
/// What an uninstall left behind: registry entry and/or install folder remains.
/// </summary>
public sealed record LeftoverReport(
    string? InstallFolder,
    long RemainingFileCount,
    long RemainingBytes,
    bool RegistryKeyExists,
    string RegistryPath)
{
    public bool HasLeftovers => RegistryKeyExists || RemainingFileCount > 0;
}
