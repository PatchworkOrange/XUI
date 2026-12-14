namespace XUI.AnonNet;

/// <summary>
/// One line of a Gopher menu (RFC 1436): type char + display + selector/host/port.
/// </summary>
public sealed record GopherEntry(
    char Type,
    string Display,
    string Selector,
    string Host,
    int Port);
