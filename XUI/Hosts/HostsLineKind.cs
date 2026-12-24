namespace XUI.Hosts;

/// <summary>
/// Classification of one line in a hosts file.
/// </summary>
public enum HostsLineKind
{
    Blank,
    Comment,
    Entry,
    DisabledEntry,
}
