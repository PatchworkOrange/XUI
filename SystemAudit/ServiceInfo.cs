namespace XUI.SystemAudit;

/// <summary>
/// One Windows service as enumerated via CIM Win32_Service.
/// </summary>
public sealed record ServiceInfo(
    string Name,
    string DisplayName,
    string? PathName,
    string? StartMode,
    string? StartName);
