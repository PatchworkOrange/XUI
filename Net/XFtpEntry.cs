namespace XUI.Net;

public sealed record XFtpEntry(string Name, bool IsDirectory, long Size, string Raw, DateTime? Modified = null);
