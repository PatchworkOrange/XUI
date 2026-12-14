namespace XUI.WebSecurity;

/// <summary>
/// One defensive security observation raised during a scan.
/// </summary>
public sealed record ScanFinding(string Severity, string Category, string Title, string Url, string Detail);
