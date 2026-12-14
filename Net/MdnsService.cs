namespace XUI.Net;

public sealed record MdnsService(string Instance, string? Host, int Port, string[] Txt, string[] Addresses);
