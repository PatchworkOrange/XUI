using System.Net;

namespace XUI.Net;

public sealed record SsdpResponse(
    string? Location,
    string? Server,
    string? St,
    string? Usn,
    IReadOnlyDictionary<string, string> Headers,
    IPAddress Source);
