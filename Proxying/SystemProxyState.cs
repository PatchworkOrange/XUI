namespace XUI.Proxying;

/// <summary>
/// Snapshot of the per-user Windows (WinINET) proxy settings.
/// </summary>
public sealed record SystemProxyState(bool Enabled, string? Server, string? Override);
