namespace XUI.Hosts;

/// <summary>
/// One line of a hosts file. Untouched lines round-trip byte-for-byte via
/// <see cref="Raw"/>; edited lines (<see cref="Dirty"/>) are re-rendered from
/// <see cref="Ip"/>/<see cref="Hosts"/>/<see cref="Comment"/>.
/// </summary>
public sealed class HostsLine
{
    public HostsLineKind Kind
 { get; set; }

    /// <summary>
    /// Original line text (without CRLF).
    /// </summary>
    public string Raw { get; set; } = "";

    public string Ip { get; set; } = "";

    public List<string> Hosts { get; set; } = [];

    public string Comment { get; set; } = "";

    /// <summary>
    /// True once edited programmatically (re-render instead of using Raw).
    /// </summary>
    public bool Dirty
 { get; set; }

    public bool IsEntry => Kind is HostsLineKind.Entry or HostsLineKind.DisabledEntry;

    public bool Enabled => Kind == HostsLineKind.Entry;

    public static HostsLine CreateEntry(string ip, IEnumerable<string> hosts, string comment = "", bool enabled = true)
    {
        var line = new HostsLine
        {
            Kind = enabled ? HostsLineKind.Entry : HostsLineKind.DisabledEntry,
            Ip = ip,
            Hosts = hosts.ToList(),
            Comment = comment,
            Dirty = true,
        };
        line.Raw = line.RenderEntry(enabled);
        return line;
    }

    public string Render()
    {
        if (!Dirty)
        {
            return Raw;
        }

        return RenderEntry(Enabled);
    }

    private string RenderEntry(bool enabled)
    {
        if (Hosts.Count == 0)
        {
            return Raw;
        }

        string text = $"{Ip} {string.Join(" ", Hosts)}";
        if (Comment.Length > 0)
        {
            text += $" # {Comment}";
        }

        return enabled ? text : "# " + text;
    }

    public HostsLine Clone() => new()
    {
        Kind = Kind,
        Raw = Raw,
        Ip = Ip,
        Hosts = [.. Hosts],
        Comment = Comment,
        Dirty = Dirty,
    };
}
