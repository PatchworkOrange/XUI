namespace XUI.SystemAudit;

/// <summary>
/// One registry autostart value.
/// </summary>
public sealed record AutorunEntry(string HiveLabel, string KeyPath, string Name, string Command);
