namespace XUI.Net;

public sealed record XDnsRecord(
    string Name,
    XDnsType Type,
    int Ttl,
    string Data,
    int Preference = 0,
    int Weight = 0,
    int Port = 0,
    string? Target = null);
