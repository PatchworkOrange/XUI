namespace XUI.Hosts;

/// <summary>
/// Outcome of saving a hosts file (direct write vs. elevated apply).
/// </summary>
public enum HostsSaveResult
{
    Saved,
    Elevated,
    Failed,
}
